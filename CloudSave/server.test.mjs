import assert from 'node:assert/strict';
import { once } from 'node:events';
import { mkdtemp, rm } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import test from 'node:test';
import { adafruitStore, fileStore, saveServer } from './server.mjs';

const token = '1'.repeat(64);
const auth = { Authorization: 'Bearer ' + token };
const snapshot = gold => JSON.stringify({ currentMap: 'Lobby', maxHealth: 100, currentHealth: 90,
    currentMana: 50, gold, baseDamage: 12, armor: 0, cooldownRate: 1 });

async function serve(testContext, store) {
    const server = saveServer(token, store, 'test');
    server.listen(0, '127.0.0.1');
    await once(server, 'listening');
    testContext.after(() => new Promise(resolve => server.close(resolve)));
    return 'http://127.0.0.1:' + server.address().port + '/v1/save';
}

function put(url, body, precondition = {}) {
    return fetch(url, {
        method: 'PUT', body,
        headers: { ...auth, ...precondition, 'Content-Type': 'application/json' },
    });
}

test('requires token and explicit revision and validates the snapshot', async t => {
    const directory = await mkdtemp(join(tmpdir(), 've-than-save-'));
    t.after(() => rm(directory, { recursive: true, force: true }));
    const url = await serve(t, fileStore(directory));
    assert.equal((await fetch(url)).status, 401);
    assert.equal((await fetch(url, { headers: auth })).status, 404);
    assert.equal((await put(url, snapshot(10))).status, 428);
    assert.equal((await put(url, '{"gold":1}', { 'If-None-Match': '*' })).status, 400);
    assert.equal((await put(url, 'x'.repeat(128 * 1024 + 1), { 'If-None-Match': '*' })).status, 413);
});

test('rejects the second concurrent write at the same revision and persists the winner', async t => {
    const directory = await mkdtemp(join(tmpdir(), 've-than-save-'));
    t.after(() => rm(directory, { recursive: true, force: true }));
    const url = await serve(t, fileStore(directory));
    const created = await put(url, snapshot(10), { 'If-None-Match': '*' });
    assert.equal(created.status, 201);
    const revision = created.headers.get('ETag');
    const writes = await Promise.all([put(url, snapshot(20), { 'If-Match': revision }),
        put(url, snapshot(30), { 'If-Match': revision })]);
    assert.deepEqual(writes.map(response => response.status).sort(), [200, 412]);
    const winner = await writes.find(response => response.ok).json();
    assert.deepEqual({ ...await fileStore(directory).read(), storage: 'test' }, winner);
    const downloaded = await fetch(url, { headers: auth });
    assert.equal(downloaded.headers.get('ETag'), winner.revision);
    assert.deepEqual(await downloaded.json(), winner);
});

test('uses Adafruit IO data values for the round trip and blocks public feeds', async t => {
    let visibility = 'private';
    let value;
    const adapter = adafruitStore({ user: 'demo-user', feed: 'forest-save', key: 'test-key', fetchData: async (url, options) => {
        assert.equal(options.headers['X-AIO-Key'], 'test-key');
        assert.equal(options.redirect, 'error');
        const endpoint = 'https://io.adafruit.com/api/v2/demo-user/feeds/forest-save';
        if (url === endpoint) return Response.json({ visibility, history: false });
        if (options.method === 'POST') {
            assert.equal(url, endpoint + '/data');
            value = JSON.parse(options.body).value;
            return Response.json({ value }, { status: 201 });
        }
        assert.equal(url, endpoint + '/data?limit=1');
        return Response.json(value ? [{ value }] : []);
    } });
    const url = await serve(t, adapter);
    const created = await put(url, snapshot(80), { 'If-None-Match': '*' });
    assert.equal(created.status, 201);
    const downloaded = await fetch(url, { headers: auth });
    assert.deepEqual(await downloaded.json(), await created.json());
    visibility = 'public';
    assert.equal((await fetch(url, { headers: auth })).status, 502);
});
