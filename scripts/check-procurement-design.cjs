const {chromium}=require('/private/tmp/garowe-ui-review/node_modules/playwright');
const fs=require('fs');
(async()=>{
 const base=process.env.E2E_BASE;if(base!=='http://127.0.0.1:5198')throw Error('Disposable fixture only');
 const browser=await chromium.launch({headless:true,executablePath:'/Applications/Google Chrome.app/Contents/MacOS/Google Chrome'});
 const out='/private/tmp/garowe-procurement-preview';fs.mkdirSync(out,{recursive:true});
 try{
  const page=await browser.newPage();const errors=[];page.on('pageerror',e=>errors.push(e.message));
  await page.goto(base+'/Identity/Account/Login');await page.locator('#Username').fill('admin@example.test');await page.locator('#Password').fill(process.env.E2E_PASSWORD);await page.locator('.auth-submit').click();await page.waitForURL('**/Admin/Dashboard');
  const routes=['/Procurement','/Procurement/Details?id='+process.env.E2E_REQUEST,'/Procurement/Suppliers','/Procurement/Stock','/Procurement/Dispatch','/Procurement/Reports?Report=Invoices','/Procurement/Settings'];
  for(const theme of ['light','dark'])for(const width of [1440,390,320]){
   await page.addInitScript(theme=>localStorage.setItem('garowe.theme',theme),theme);await page.setViewportSize({width,height:1000});
   for(let i=0;i<routes.length;i++){
    const response=await page.goto(base+routes[i]);if(response.status()!==200)throw Error(routes[i]+' HTTP '+response.status());await page.waitForLoadState('networkidle');
    if(await page.evaluate(()=>document.documentElement.scrollWidth>innerWidth+1))throw Error('Overflow '+routes[i]+' '+width+' '+theme+' '+await page.evaluate(()=>[...document.querySelectorAll('main *')].filter(e=>e.getBoundingClientRect().right>innerWidth+1).slice(0,5).map(e=>e.tagName+'.'+e.className)));
    if((theme==='light'&&width===1440)||(theme==='dark'&&width===390))await page.screenshot({path:`${out}/page-${i}-${width}-${theme}.png`,fullPage:false});
   }
  }
  await page.goto(base+'/Procurement/Details?id='+process.env.E2E_REQUEST);if(!await page.getByRole('heading',{name:'Completed',exact:true}).count())throw Error('Current office completion missing');
  if(errors.length)throw Error(errors.join('\n'));console.log('PASS all seven procurement web workspaces at desktop/390/320 in light/dark mode. Screenshots: '+out);
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exit(1)});
