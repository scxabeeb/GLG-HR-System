# Employee work roles

An employee account retains its personal tasks, meetings, attendance, leave and payslips when assigned an additional role. Sign in again after the administrator changes roles.

| Role | Work access on web and native mobile |
| --- | --- |
| HR | Employees, registration, onboarding, branches/departments, attendance/corrections/devices/rules, leave/balances/policies, salary, payroll preparation, HR reports and assets |
| Finance | Salary, payroll review/submission/payment, financial reports |
| Management | Attendance/corrections, leave, assets, fleet and reports |
| General Secretary | Management access and General Secretary approval stage |
| Mayor | Management access, final payroll approval and Deputy Mayor delegation |
| Deputy Mayor | Management access; final payroll approval only with an active Mayor delegation |
| Admin | Full administrative access |
| Employee only | Personal work; no administrative registration workspace |

Custom roles use their configured base capabilities. User/role menu denials and branch scopes remain enforced. New menu permissions cover organization structure, attendance devices/rules and leave policies. Only Admin manages accounts, roles and system secrets/settings. Approval-stage rules remain enforced independently of menu visibility.

The mobile workspace catalog filters by page authorization and menu permissions; both load and action endpoints recheck access before binding or invoking handlers. It shares the web page handlers for validation and persistence. Financial-only users cannot select employee reports.

Verification: `DHG_ROLE_CHECK=1 python3 scripts/check-native-admin.py` uses disposable local data to verify employee role assignments, web cookie sessions, native registration, protected admin endpoints and menu denial.
