import assert from 'node:assert/strict';
import {chromium} from 'playwright';
const base=process.env.TEST_BASE_URL||'http://127.0.0.1:5083';
const browser=await chromium.launch({headless:true,executablePath:process.env.CHROME_PATH});
let checks=0;
function check(value,name){assert.ok(value,name);checks++;console.log('PASS '+name)}
try{
 const context=await browser.newContext();const page=await context.newPage(),errors=[];page.on('pageerror',e=>errors.push(e.message));
 await page.goto(base+'/?app=blender&lang=zh-CN');await page.locator('.save-item').waitFor();
 await page.locator('.save-item').click();check(await page.locator('.save-item').getAttribute('aria-pressed')==='true','save software');
 await page.reload();await page.locator('.save-item').waitFor();check(await page.locator('.save-item').getAttribute('aria-pressed')==='true','saved item survives reload');
 await page.goto(base+'/desktops/gnome?lang=zh-CN');await page.locator('.save-item').waitFor();await page.locator('.save-item').click();
 await page.goto(base+'/saved?lang=zh-CN');await page.locator('#saved-items .panel').first().waitFor();check(await page.locator('#saved-items .panel').count()===2,'toolbox combines software and desktop');
 await page.evaluate(()=>{Object.defineProperty(navigator,'share',{configurable:true,value:async data=>{window.sharedData=data}})});
 await page.locator('#toolbox-share').click();await page.waitForFunction(()=>window.sharedData);
 const sharedUrl=await page.evaluate(()=>window.sharedData.url);check(new URL(sharedUrl).searchParams.get('items').split(',').length===2,'share action generates a two-item list');check(new URL(sharedUrl).pathname==='/saved','shared URL opens the toolbox');
 const second=await browser.newContext();const recipient=await second.newPage();
 await recipient.goto(base+'/saved?lang=en&items=app%3Ablender%2Cdesktop%3Agnome%2Cbad%3Ajavascript');await recipient.locator('#saved-items .panel').first().waitFor();check(await recipient.locator('#saved-items .panel').count()===2,'shared list ignores invalid types');
 await recipient.locator('#toolbox-import').click();await recipient.goto(base+'/saved?lang=en');await recipient.locator('#saved-items .panel').first().waitFor();check(await recipient.locator('#saved-items .panel').count()===2,'recipient can save shared list');await second.close();
 await page.goto(base+'/community?lang=en');await page.locator('#community-submit').waitFor();check(await page.locator('h1').textContent()==='Find your Linux people','community English localization');
 // Test untrusted topic rendering without publishing test content to the live DB.
 const id='019a4200-0000-7000-8000-000000000099';
 await page.route('**/api/v1/community/'+id+'*',route=>route.fulfill({json:{post:{id,title:'<img src=x onerror=alert(1)>',authorName:'<script>x</script>',body:'<script>alert(1)</script>',category:'question',createdAt:new Date().toISOString()},replies:[],total:0,page:1}}));
 await page.goto(base+'/community/'+id+'?lang=en');await page.locator('#community-submit').waitFor();check(await page.locator('.community-body').first().textContent()==='<script>alert(1)</script>','community text escapes HTML');check(await page.locator('.community-post script,.community-post img').count()===0,'untrusted markup does not become DOM');
 await page.setViewportSize({width:390,height:844});await page.goto(base+'/saved?lang=zh-CN');await page.locator('#saved-items .panel').first().waitFor();check(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),'mobile toolbox fits viewport');
 check(errors.length===0,'no browser runtime errors');
 await page.screenshot({path:'engagement-mobile.png',fullPage:true});
 console.log(`ENGAGEMENT PASS: ${checks} checks.`);
}finally{await browser.close()}
