const {chromium}=require('/private/tmp/garowe-ui-review/node_modules/playwright');
(async()=>{
 const base='http://127.0.0.1:5198';
 const browser=await chromium.launch({headless:true,executablePath:'/Applications/Google Chrome.app/Contents/MacOS/Google Chrome'});
 try{
 const page=await browser.newPage({viewport:{width:390,height:1000}});
 await page.goto(base+'/Identity/Account/Login');await page.locator('#Username').fill('EMP0001');await page.locator('#Password').fill('history-fixture-123');await page.locator('.auth-submit').click();await page.waitForURL(url=>!url.pathname.includes('/Login'));
 await page.goto(base+'/Me/Profile?Month=2024-01&AttendanceStatus=Present&PayYear=2024&PayStatus=Paid');
 if(await page.locator('.calendar-day').count()!==16)throw Error('Attendance status/date filter failed');
 if(await page.locator('[data-registration-list="personal-payslips"] > p').count()!==12)throw Error('Payroll year/status filter failed');
 await page.goto(base+'/Operations/Tasks?Search=History%20task%20600&DueFrom=2024-01-01&DueTo=2026-01-01');
 if(!await page.locator('[data-registration-list="individual-tasks"]').innerText().then(t=>t.includes('History task 600')))throw Error('Task search/date filters failed');
 await page.goto(base+'/Operations/Meetings?Search=History%20meeting%2015&StartsFrom=2024-01-16&StartsTo=2024-01-16&Status=Ended');
 if(await page.locator('.meeting-entry').count()!==1)throw Error('Meeting search/status/EAT range failed');
 await page.goto(base+'/Operations/Meetings');
 if(await page.locator('.meeting-entry:not(.registration-page-hidden)').count()!==20)throw Error('Meeting default pagination failed');
 await page.locator('.list-pagination button[aria-label="Next page"]').click();
 if(await page.locator('.meeting-entry:not(.registration-page-hidden)').count()!==15)throw Error('Meeting next-page failed');
 for(const theme of ['light','dark'])for(const path of ['/Me/Profile?Month=2024-01','/Operations/Tasks?Search=History%20task%20600','/Operations/Meetings?Search=History%20meeting%2015']){
  await page.addInitScript(theme=>localStorage.setItem('garowe.theme',theme),theme);
  await page.setViewportSize({width:320,height:1000});await page.goto(base+path);await page.waitForLoadState('networkidle');
  if(await page.evaluate(()=>document.documentElement.scrollWidth>innerWidth+1))throw Error('Personal list overflow '+path+' '+theme+' '+await page.evaluate(()=>[...document.querySelectorAll('main *')].filter(e=>e.getBoundingClientRect().right>innerWidth+1).slice(0,6).map(e=>e.tagName+'.'+e.className)));
 }
 console.log('PASS web personal attendance/payroll filters, task and meeting search/date/status, list pagination and narrow light/dark layouts.');
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exit(1)});
