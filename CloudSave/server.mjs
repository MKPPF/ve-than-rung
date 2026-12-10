import { createHash, randomUUID, timingSafeEqual } from 'node:crypto';
import { mkdir, readFile, rename, rm, writeFile } from 'node:fs/promises';
import { createServer } from 'node:http';
import { join } from 'node:path';
import { pathToFileURL } from 'node:url';

const saveLimit = 128 * 1024;
const feedLimit = 512 * 1024;
const revisionPattern = /^"[a-f\d-]{36}"$/;
const snapshotFields = ['maxHealth', 'currentHealth', 'currentMana', 'baseDamage', 'armor', 'cooldownRate', 'gold'];

class HttpError extends Error {
    constructor(status, code) {
        super(code);
        this.status = status;
    }
}

function send(response, status, data, headers = {}) {
    response.writeHead(status, { 'Cache-Control': 'no-store', 'Content-Type': 'application/json; charset=utf-8', ...headers });
    response.end(JSON.stringify(data));
}

function parseSnapshot(json) {
    if (typeof json !== 'string' || Buffer.byteLength(json) > saveLimit) {
        throw new HttpError(413, 'save_too_large');
    }
    let snapshot;
    try {
        snapshot = JSON.parse(json);
    } catch {
        throw new HttpError(400, 'invalid_save');
    }
    if (!snapshot || typeof snapshot.currentMap !== 'string' || !snapshot.currentMap.trim() ||
        !snapshotFields.every(field => Number.isFinite(snapshot[field]) && snapshot[field] >= 0) ||
        snapshot.maxHealth <= 0 || snapshot.cooldownRate <= 0) {
        throw new HttpError(400, 'invalid_save');
    }
}

function decodeRecord(value) {
    const record = JSON.parse(value);
    if (!record || record.version !== 1 || !revisionPattern.test(record.revision) ||
        !Number.isFinite(Date.parse(record.savedAtUtc)) || typeof record.snapshot !== 'string') {
        throw new Error('Invalid stored record');
    }
    parseSnapshot(record.snapshot);
    return record;
}

export function fileStore(directory) {
    const currentFile = join(directory, 'save.json');
    return {
        async read() {
            let value;
            try {
                value = await readFile(currentFile, 'utf8');
            } catch (error) {
                if (error.code === 'ENOENT') return null;
                throw error;
            }
            return decodeRecord(value);
        },
        async write(record) {
            await mkdir(directory, { recursive: true });
            const stagedFile = join(directory, record.revision.slice(1, -1) + '.tmp');
            try {
                await writeFile(stagedFile, JSON.stringify(record), { flag: 'wx', flush: true });
                await rename(stagedFile, currentFile);
            } finally {
                await rm(stagedFile, { force: true });
            }
        },
    };
}

export function adafruitStore({ user, feed, key, fetchData = fetch }) {
    const feedUrl = 'https://io.adafruit.com/api/v2/' +
        encodeURIComponent(user) + '/feeds/' + encodeURIComponent(feed);
    const endpoint = feedUrl + '/data';
    async function request(url, method, body) {
        return fetchData(url, {
            method,
            headers: {
                'X-AIO-Key': key,
                Accept: 'application/json',
                'Content-Type': 'application/json',
            },
            redirect: 'error',
            signal: AbortSignal.timeout(8000),
            body,
        });
    }

    return {
        async read() {
            const settings = await request(feedUrl, 'GET');
            if (!settings.ok) {
                await settings.body?.cancel();
                throw new Error('Adafruit feed is unavailable');
            }
            const feedSettings = await settings.json();
            if (feedSettings?.visibility !== 'private' || feedSettings.history !== false) {
                throw new Error('Adafruit feed must be private with history off');
            }
            const response = await request(endpoint + '?limit=1', 'GET');
            if (!response.ok) {
                await response.body?.cancel();
                throw new Error('Adafruit feed read failed');
            }
            const points = await response.json();
            if (!Array.isArray(points)) throw new Error('Invalid response from Adafruit IO');
            return points.length === 0 ? null : decodeRecord(points[0].value);
        },
        async write(record) {
            const value = JSON.stringify(record);
            if (Buffer.byteLength(value) > feedLimit) throw new HttpError(413, 'save_too_large');
            const response = await request(endpoint, 'POST', JSON.stringify({ value }));
            await response.body?.cancel();
            if (!response.ok) throw new Error('Adafruit feed write failed');
        },
    };
}

async function readSnapshot(request) {
    if ((request.headers['content-type'] || '').split(';', 1)[0].trim().toLowerCase() !== 'application/json') {
        throw new HttpError(415, 'expected_json');
    }
    if (Number(request.headers['content-length']) > saveLimit) throw new HttpError(413, 'save_too_large');
    const chunks = [];
    let size = 0;
    for await (const chunk of request.iterator({ destroyOnReturn: false })) {
        size += chunk.length;
        if (size > saveLimit) throw new HttpError(413, 'save_too_large');
        chunks.push(chunk);
    }
    const snapshot = Buffer.concat(chunks).toString('utf8');
    parseSnapshot(snapshot);
    return snapshot;
}

export function saveServer(token, store, storageName) {
    if (!/^[a-f\d]{64}$/i.test(token)) throw new Error('CLOUD_SAVE_TOKEN must be 64 hex characters');
    const digest = value => createHash('sha256').update(value).digest();
    const expectedAuth = digest('Bearer ' + token);
    let writes = Promise.resolve();

    async function handle(request, response) {
        if (request.url === '/healthz' && request.method === 'GET') {
            send(response, 200, { status: 'ok', storage: storageName });
            return;
        }
        if (request.url !== '/v1/save') throw new HttpError(404, 'not_found');
        if (!timingSafeEqual(digest(request.headers.authorization || ''), expectedAuth)) {
            throw new HttpError(401, 'authentication_required');
        }
        if (request.method === 'GET') {
            const record = await store.read();
            if (!record) throw new HttpError(404, 'save_not_found');
            send(response, 200, { ...record, storage: storageName }, { ETag: record.revision });
            return;
        }
        if (request.method !== 'PUT') {
            send(response, 405, { error: 'method_not_allowed' }, { Allow: 'GET, PUT' });
            return;
        }

        const match = request.headers['if-match'];
        const create = request.headers['if-none-match'] === '*';
        if ((create && match) || (!create && !revisionPattern.test(match))) {
            throw new HttpError(428, 'revision_required');
        }
        const snapshot = await readSnapshot(request);
        const save = writes.then(async () => {
            const current = await store.read();
            if (create ? current !== null : current?.revision !== match) {
                throw new HttpError(412, 'save_changed');
            }
            if (current?.snapshot === snapshot) return current;

            const record = { version: 1, revision: '"' + randomUUID() + '"', savedAtUtc: new Date().toISOString(), snapshot };
            await store.write(record);
            return record;
        });
        writes = save.catch(() => {});
        const record = await save;
        send(response, create ? 201 : 200, { ...record, storage: storageName }, { ETag: record.revision });
    }

    const server = createServer({ requestTimeout: 15000, headersTimeout: 10000 }, (request, response) => {
        handle(request, response).catch(error => {
            request.resume();
            if (response.destroyed || response.headersSent) return;
            if (error instanceof HttpError) {
                send(response, error.status, { error: error.message });
                return;
            }
            // Do not log an upstream response, request body, or credentials.
            console.error('Cloud save storage operation failed');
            send(response, 502, { error: 'storage_unavailable' });
        });
    });
    return server;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
    const storage = process.env.CLOUD_STORAGE || 'file';
    if (!['file', 'adafruit'].includes(storage)) throw new Error('CLOUD_STORAGE must be file or adafruit');
    const { ADAFRUIT_IO_USER: user, ADAFRUIT_IO_FEED: feed, ADAFRUIT_IO_KEY: key } = process.env;
    if (storage === 'adafruit' && (!user || !feed || !key)) {
        throw new Error('Set ADAFRUIT_IO_USER, ADAFRUIT_IO_FEED, and ADAFRUIT_IO_KEY for Adafruit IO');
    }
    const store = storage === 'adafruit'
        ? adafruitStore({ user, feed, key })
        : fileStore(process.env.SAVE_DIRECTORY || './data');
    saveServer(process.env.CLOUD_SAVE_TOKEN, store, storage).listen(Number(process.env.PORT || 8080), '0.0.0.0',
        () => console.info('Cloud save service ready (' + storage + ')'));
}
