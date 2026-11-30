import assert from 'node:assert/strict';
import { chromium } from 'playwright';

const base = process.env.BASE_URL || 'http://127.0.0.1:5196';
async function api(path) {
    const response = await fetch(base + path);
    assert.equal(response.status, 200, path);
    return response.json();
}

const [english, chinese, search] = await Promise.all([
    api('/api/v1/applications?lang=en'),
    api('/api/v1/applications?lang=zh-CN'),
    api('/api/v1/applications?lang=en&q=WeChat')
]);
assert.equal(english.items[0].slug, 'firefox');
assert.deepEqual(chinese.items.slice(0, 2).map(app => app.slug), ['wechat', 'qq']);
assert(!english.items.some(app => ['wechat', 'qq'].includes(app.slug)));
assert.equal(search.items[0].slug, 'wechat');

const releases = {
    'obs-studio': '33.0.3',
    gimp: '3.2.8',
    audacity: '4.0.2',
    keepassxc: '2.8.0',
    krita: '5.3.4.1',
    'hyper-linux': '0.2.2',
    'ai-control-center': '0.5.4'
};
for (const [slug, version] of Object.entries(releases)) {
    const app = await api('/api/v1/applications/' + slug + '?lang=en');
    assert.equal(app.channels.filter(channel => channel.version === version).length, 1, slug);
}

const routes = [
    ['/', '.home-news'],
    ['/?app=wechat', '.support-badge'],
    ['/?app=hyper-linux', '.support-badge'],
    ['/?app=missing-profile', '.error'],
    ['/news', '.news-item'],
    ['/distros', '.content-card'],
    ['/desktops', '.content-card'],
    ['/guides', '.content-card'],
    ['/pages/about', '#page-extra .panel'],
    ['/contact', '#feedback'],
    ['/join', '.community-panel'],
    ['/updates', '.update-hero'],
    ['/saved', 'h1'],
    ['/community', 'h1'],
    ['/contribute', 'h1']
];

const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || undefined });
try {
    const page = await browser.newPage({ locale: 'en-US', viewport: { width: 390, height: 844 } });
    for (const [route, selector] of routes) {
        const url = new URL(route, base);
        url.searchParams.set('lang', 'en');
        await page.goto(url.href, { waitUntil: 'domcontentloaded' });
        await page.locator(selector).first().waitFor();
        const chineseLines = (await page.locator('body').innerText()).split('\n').filter(line => /\p{Script=Han}/u.test(line));
        assert.deepEqual(chineseLines, [], route);
    }
    await page.goto(base + '/?app=wechat&lang=en', { waitUntil: 'domcontentloaded' });
    await page.getByRole('link', { name: 'Switch to Simplified Chinese' }).click();
    await page.locator('.support-badge').waitFor();
    assert.equal(new URL(page.url()).searchParams.get('app'), 'wechat');
    assert.equal(await page.locator('html').getAttribute('lang'), 'zh-CN');
    assert(await page.locator('.globe-icon').isVisible());
} finally {
    await browser.close();
}

console.log(`Verified ${routes.length} English routes, locale ranking, the globe control, and ${Object.keys(releases).length} release channels.`);
