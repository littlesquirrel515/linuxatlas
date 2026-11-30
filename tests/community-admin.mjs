import assert from 'node:assert/strict';
import {chromium} from 'playwright';
const browser=await chromium.launch({headless:true,executablePath:process.env.CHROME_PATH});
try{
 const page=await browser.newPage();const errors=[];page.on('pageerror',e=>errors.push(e.message));
 await page.goto((process.env.TEST_BASE_URL||'http://127.0.0.1:5083')+'/admin');
 await page.getByLabel('用户名').fill(process.env.COMMUNITY_TEST_USER);
 await page.getByLabel('密码',{exact:true}).fill(process.env.COMMUNITY_TEST_PASSWORD);
 await page.getByRole('button',{name:'登录后台'}).click();
 await page.getByRole('button',{name:'社区话题审核',exact:true}).waitFor();
 await page.getByRole('button',{name:'社区话题审核',exact:true}).click();
 await page.getByText(process.env.COMMUNITY_TEST_TITLE,{exact:true}).waitFor();
 assert.equal(await page.getByRole('heading',{name:'社区话题与回复'}).count(),1);
 assert.equal(errors.length,0);
 console.log('COMMUNITY ADMIN PASS: review menu, pending topic and no page errors.');
}finally{await browser.close()}
