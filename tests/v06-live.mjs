import assert from 'node:assert/strict';
import {createRequire} from 'node:module';
const require=createRequire(import.meta.url);
const {chromium}=require(process.env.PLAYWRIGHT_MODULE||'playwright');
const base=process.env.TEST_BASE_URL||'http://127.0.0.1:5080';
let checks=0;
const check=(name,value)=>{assert.ok(value,name);checks++;console.log('PASS '+name)};
const browser=await chromium.launch({headless:true,executablePath:process.env.CHROME_PATH});
try{
  const page=await browser.newPage({viewport:{width:1440,height:1000}}),errors=[];
  page.on('pageerror',e=>errors.push(e.message));
  const apps=await(await page.request.get(base+'/api/v1/applications')).json();
  const cats=await(await page.request.get(base+'/api/v1/categories')).json();
  check('catalog contains 309 published applications',apps.total===309);
  check('taxonomy contains 15 populated categories',cats.length===15&&cats.some(x=>x.slug==='utilities'));
  for(const slug of ['office','development','games']){
    const list=await(await page.request.get(base+'/api/v1/applications?category='+slug)).json();
    check(slug+' category is strongly populated',list.total>=40);
  }
  const required={
    'navicat-premium':'native','wireshark':'native','4k-video-downloader-plus':'native','hermes-agent':'native',
    'docker-desktop':'native','wechat-devtools':'unavailable','vmware-workstation-pro':'native','virtualbox':'native',
    'cc-switch':'native','flomo':'official-web','steam':'native'
  };
  for(const [slug,support] of Object.entries(required)){
    const response=await page.request.get(base+'/api/v1/applications/'+slug),app=await response.json();
    const meta=await(await page.request.get(base+'/api/v1/applications/'+slug+'/metadata')).json();
    check(slug+' exists with expected support',response.ok()&&app.channels.length>0&&meta.supportLevel===support);
  }
  const ubuntu=await(await page.request.get(base+'/api/v1/content/distro/ubuntu')).json();
  check('Ubuntu has substantial guidance',ubuntu.body.length>=400&&ubuntu.links.length>=5);
  check('Ubuntu has three official images',ubuntu.screenshots.length===3&&ubuntu.screenshots.every(x=>x.startsWith('/media/distros/')));
  const ubuntuEn=await(await page.request.get(base+'/api/v1/content/distro/ubuntu?lang=en')).json();
  check('distro guidance is bilingual',ubuntuEn.body.includes('Before installing')&&ubuntuEn.summary!==ubuntu.summary);
  await page.goto(base+'/distros/ubuntu?lang=zh-CN');
  await page.waitForSelector('.media-gallery .gallery-main');
  await page.waitForFunction(()=>document.querySelector('.gallery-main')?.naturalWidth>0);
  const first=await page.locator('.gallery-main').getAttribute('src');
  await page.locator('.gallery-next').click();
  check('distro carousel advances',await page.locator('.gallery-main').getAttribute('src')!==first);
  check('distro carousel exposes thumbnails',await page.locator('.gallery-thumbs button').count()===3);
  let showcase;
  for(let p=1;p<=9&&!showcase;p++){
    const list=await(await page.request.get(base+'/api/v1/applications?page='+p)).json();
    showcase=list.items.find(x=>x.slug.startsWith('flathub-')&&x.screenshots.length>=2);
  }
  check('generated catalog has a multi-image application',!!showcase);
  await page.goto(base+'/?app='+encodeURIComponent(showcase.slug));
  await page.waitForSelector('.media-gallery .gallery-main');
  const appFirst=await page.locator('.gallery-main').getAttribute('src');
  await page.locator('.gallery-next').click();
  check('software carousel advances',await page.locator('.gallery-main').getAttribute('src')!==appFirst);
  check('software carousel has counter',/^2 \/ /.test(await page.locator('.gallery-counter').textContent()));
  await page.setViewportSize({width:390,height:844});
  await page.goto(base+'/distros/fedora');
  await page.waitForSelector('.media-gallery');
  check('mobile layout has no horizontal overflow',await page.evaluate(()=>document.documentElement.scrollWidth<=document.documentElement.clientWidth+1));
  check('no browser page errors',errors.length===0);
  console.log(`LIVE V0.6 PASS: ${checks} checks.`);
}finally{await browser.close()}
