# Personal lists and history

Web users can filter their attendance calendar by month and status, published payslips by year and payroll status, tasks by search/type/status/priority/due dates, and meetings by search/status/start dates. List controls show 20 records by default, with 50/100/200/All available. Team tasks remain grouped rather than splitting responsibilities into unrelated rows. Filter URLs support refresh and browser navigation.

Native mobile lists share a paginated `/api/mobile/v2/history/{section}` endpoint for attendance, payroll, tasks and meetings. It supports `search`, `status`, `from`, `to`, `page` and `pageSize` (20/50/100/200). The response contains `items`, `total`, `page`, `pageSize`, `totalPages`. Out-of-range pages clamp to the last page. Filters reset to page one. No previous 100/500-record history cap is applied.

Personal history never expands to organization-wide records for administrators: tasks are owned/assigned, meetings are organized/invited, and attendance/payslips use the signed-in employee ID. Only published payslips are returned. Menu denials remain enforced. Role-based administration and reports remain available separately.

Task dates use due dates and exclude undated tasks when dates are selected. Meeting dates use EAT start dates, attendance uses EAT calendar dates, and payroll dates match overlapping periods. UTC meeting timestamps carry their UTC marker for correct mobile display.

Verification uses disposable data via `DHG_HISTORY_CHECK=1 DHG_HISTORY_DESIGN=1 python3 scripts/check-native-admin.py`, plus native widget tests for all four lists at 320px. The browser check requires Playwright and local Google Chrome.
