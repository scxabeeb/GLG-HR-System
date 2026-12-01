# Browser QA using disposable fixture credentials and synthetic records only.
adminid=sql("SELECT Id FROM AspNetUsers WHERE Email='admin@example.test'")
request('manage/tasks',{'id':0,'title':'Coordinate city service improvements','description':'Confirm the work plan, assign responsibilities and share progress with the team.','assigneeIds':[adminid],'priority':2,'dueDate':'2026-12-05'})
request('manage/meetings',{'id':0,'title':'Weekly municipal coordination','agenda':'Review service delivery, department updates and upcoming priorities.','starts':'2026-12-03T08:00:00+03:00','ends':'2026-12-03T09:00:00+03:00','mode':'BuiltIn','guests':[adminid]})
review_env=os.environ.copy();review_env.update({'E2E_BASE':'http://127.0.0.1:5198','E2E_USER':'admin@example.test','E2E_PASSWORD':password+'changed','PLAYWRIGHT_MODULE':'/private/tmp/garowe-ui-review/node_modules/playwright'})
subprocess.run(['node',str(root/'scripts/check-work-redesign.cjs')],env=review_env,check=True)
