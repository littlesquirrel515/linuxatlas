import assert from 'node:assert/strict';
import { createRequire } from 'node:module';

const require = createRequire(import.meta.url);
const { chromium } = require(process.env.PLAYWRIGHT_MODULE || 'playwright');
const base = process.env.TEST_BASE_URL || 'http://127.0.0.1:5080';
const slugs = [
  'wps-office', 'wechat', 'qq', 'dingtalk', 'feishu', 'tencent-meeting',
  'netease-cloud-music', 'baidu-netdisk', 'youdao-dictionary', 'youdao-note', 'sogou-input'
];

const browser = await chromium.launch({ headless: true, executablePath: process.env.CHROME_PATH });
try {
  const page = await browser.newPage({ viewport: { width: 1440, height: 1000 } });
  await page.goto(`${base}/?lang=zh-CN`);
  const results = [];
  for (const slug of slugs) {
    const appResponse = await page.request.get(`${base}/api/v1/applications/${slug}`);
    assert.ok(appResponse.ok(), `${slug} is available`);
    const app = await appResponse.json();
    assert.match(app.iconUrl, /-official\.(png|svg)$/i, `${slug} uses a local official asset`);
    const rendered = await page.evaluate(async (src) => {
      const image = new Image();
      image.src = src;
      await image.decode();
      const canvas = document.createElement('canvas');
      canvas.width = 96;
      canvas.height = 96;
      const context = canvas.getContext('2d');
      context.drawImage(image, 0, 0, 96, 96);
      const pixels = context.getImageData(0, 0, 96, 96).data;
      let chromaticPixels = 0;
      for (let index = 0; index < pixels.length; index += 4) {
        const [red, green, blue, alpha] = pixels.slice(index, index + 4);
        if (alpha > 16 && Math.max(red, green, blue) - Math.min(red, green, blue) > 18) chromaticPixels++;
      }
      return { width: image.naturalWidth, height: image.naturalHeight, chromaticPixels };
    }, app.iconUrl);
    assert.ok(rendered.width > 0 && rendered.height > 0, `${slug} icon loads`);
    assert.ok(rendered.chromaticPixels > 20, `${slug} icon contains visible color`);
    results.push({ slug, iconUrl: app.iconUrl, ...rendered });
  }
  await page.screenshot({ path: 'tests/v071-home-icons.png', fullPage: false });
  console.log(JSON.stringify(results, null, 2));
  console.log(`LIVE V0.7.1 PASS: ${slugs.length * 3} icon checks.`);
} finally {
  await browser.close();
}
