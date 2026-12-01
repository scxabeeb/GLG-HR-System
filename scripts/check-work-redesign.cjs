const {chromium}=require(process.env.PLAYWRIGHT_MODULE||'playwright');
const fs=require('fs');
(async()=>{
 const base=process.env.E2E_BASE;
 if(!base||new URL(base).hostname!=='127.0.0.1')throw Error('Disposable local app only');
 const out='/private/tmp/garowe-work-redesign';fs.mkdirSync(out,{recursive:true});
 const browser=await chromium.launch({headless:true,executablePath:'/Applications/Google Chrome.app/Contents/MacOS/Google Chrome'});
 try{
 const page=await browser.newPage({viewport:{width:1440,height:1000}});
 const errors=[];page.on('pageerror',e=>errors.push(e.message));
 await page.goto(base+'/Identity/Account/Login');await page.locator('#Username').fill(process.env.E2E_USER);await page.locator('#Password').fill(process.env.E2E_PASSWORD);await page.locator('.auth-submit').click();await page.waitForURL('**/Admin/Dashboard');
 for(const theme of ['light','dark'])for(const width of [1440,390,320]){
  await page.setViewportSize({width,height:1000});
  await page.addInitScript(theme=>{localStorage.setItem('garowe.theme',theme)},theme);
  for(const module of ['Tasks','Meetings']){
   const response=await page.goto(base+'/Operations/'+module);if(response.status()!==200)throw Error(module+' failed');
   await page.waitForLoadState('networkidle');
   if(!await page.locator('body.work-module').count())throw Error('Workspace design missing');
   if(await page.locator('.work-stat').count()!==3)throw Error('Summary links missing');
   if(await page.evaluate(()=>document.documentElement.scrollWidth>innerWidth+1))throw Error(module+' overflows at '+width+' '+theme);
   await page.screenshot({path:`${out}/${module.toLowerCase()}-${width}-${theme}.png`,fullPage:true});
  }
 }
 await page.setViewportSize({width:390,height:1000});
 await page.goto(base+'/Hr/Register');if(await page.locator('input[name=Email]').getAttribute('required')!==null)throw Error('Email still required');if(await page.locator('input[name=Phone]').inputValue()!=='+252')throw Error('Phone prefix missing');
 await page.goto(base+'/Me/Tracking');if(!await page.getByRole('heading',{name:'My requests & approvals'}).count())throw Error('Tracking page missing');
 if(errors.length)throw Error(errors.join('\n'));
 console.log('PASS task/meeting responsive light/dark layouts, summary navigation, optional email, mobile prefix and personal tracking page. Screenshots: '+out);
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exit(1)});
