import assert from 'node:assert/strict';
import {createRequire} from 'node:module';
const require=createRequire(import.meta.url),{chromium}=require(process.env.PLAYWRIGHT_MODULE||'playwright');
const base=process.env.TEST_BASE_URL||'http://127.0.0.1:5080';let checks=0;
const check=(name,value)=>{assert.ok(value,name);checks++;console.log('PASS '+name)};
const browser=await chromium.launch({headless:true,executablePath:process.env.CHROME_PATH});
try{
 const page=await browser.newPage({viewport:{width:1440,height:1000}}),errors=[];page.on('pageerror',e=>errors.push(e.message));
 const listing=await(await page.request.get(base+'/api/v1/content?kind=desktop')).json();check('eight desktop environments',listing.total===8);const minimum={mate:13,budgie:14};check('every listing exposes the reviewed gallery',listing.items.every(x=>x.screenshots.length>=(minimum[x.slug]||20)));
 await page.goto(base+'/desktops?lang=zh-CN');await page.waitForSelector('.content-cover img');check('all desktop cards have visual covers',await page.locator('.content-cover img').count()===8);check('cover badges show image counts',await page.locator('.content-cover span').count()===8);for(const image of await page.locator('.content-cover img').all()){await image.scrollIntoViewIfNeeded();await image.evaluate(x=>x.complete?null:new Promise(r=>{x.addEventListener('load',r,{once:true});x.addEventListener('error',r,{once:true})}));}check('all eight covers decode in browser',await page.locator('.content-cover img').evaluateAll(x=>x.every(n=>n.naturalWidth>0)));
 await page.screenshot({path:'v09-desktops.png',fullPage:true});
 await page.goto(base+'/desktops/gnome?lang=zh-CN');await page.waitForSelector('.gallery-main');check('GNOME gallery has 20 thumbnails',await page.locator('.gallery-thumbs button').count()===20);check('main visual loads',await page.locator('.gallery-main').evaluate(x=>x.complete&&x.naturalWidth>0));await page.locator('.gallery-next').click();check('carousel advances',await page.locator('.gallery-counter').textContent()==='2 / 20');
 await page.goto(base+'/join?lang=zh-CN');await page.waitForSelector('.community-panel');check('join page renders contribution route',await page.locator('.community-panel a[href^="/contribute"]').count()===1);check('unconfigured accounts are not fabricated',await page.locator('.community-panel').textContent().then(x=>x.includes('尚未配置')));
 await page.screenshot({path:'v09-join.png',fullPage:true});check('no browser page errors',errors.length===0);console.log(`LIVE V0.9 PASS: ${checks} checks.`);
}finally{await browser.close()}
