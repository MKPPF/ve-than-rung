const { ADAFRUIT_IO_USER: user, ADAFRUIT_IO_FEED: feed, ADAFRUIT_IO_KEY: key } = process.env;
if (!user || !feed || !key) {
    console.error('Điền ADAFRUIT_IO_USER, ADAFRUIT_IO_FEED và ADAFRUIT_IO_KEY trong .env');
    process.exit(1);
}

const feeds = 'https://io.adafruit.com/api/v2/' + encodeURIComponent(user) + '/feeds';
const headers = { 'X-AIO-Key': key, Accept: 'application/json', 'Content-Type': 'application/json' };
const options = { headers, redirect: 'error', signal: AbortSignal.timeout(10000) };

try {
    let response = await fetch(feeds + '/' + encodeURIComponent(feed), options);
    if (response.status === 404) {
        await response.body?.cancel();
        response = await fetch(feeds, {
            ...options,
            signal: AbortSignal.timeout(10000),
            method: 'POST',
            body: JSON.stringify({ feed: { name: feed, key: feed, visibility: 'private', history: false } }),
        });
    }
    if (!response.ok) throw new Error('Adafruit IO trả HTTP ' + response.status);
    const config = await response.json();
    if (config.key !== feed || config.visibility !== 'private' || config.history !== false) {
        throw new Error('Feed cần có đúng key, chế độ Private và Feed History OFF. Thiết lập hiện có của feed được giữ nguyên.');
    }
    console.log('Adafruit IO xác nhận feed riêng với Feed History OFF.');
} catch (error) {
    console.error(error.message);
    process.exitCode = 1;
}
