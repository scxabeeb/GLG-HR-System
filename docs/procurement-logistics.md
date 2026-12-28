# Procurement & Logistics

Open `/Procurement` on the web, or Management workspace → Procurement & logistics in the native Android app.

## Initial setup

1. Admin assigns existing accounts **Procurement**, **Stores**, **Logistics**, **Finance**, **Management**, **General Secretary**, or **Mayor** as appropriate. Employee accounts retain personal access. Custom roles can inherit these capabilities. Sign in again after role changes.
2. Review module/submenu permissions and branch scopes in Users & permissions.
3. Procurement registers active suppliers. Stores/Logistics registers stock items and branch warehouses. Existing employee, department, branch and fleet registers supply recipient/transport choices.
4. Admin reviews Procurement policies: minimum valid quotations defaults to **3**, budget checks default to **required**, Mayor threshold defaults to **0** (every request goes to Mayor). A positive threshold is interpreted in the request's own currency; currencies are never converted or combined automatically.
5. Finance records authorized budget allocations by branch, fiscal year and currency, with the authorization reference. The fiscal year comes from the request's needed-by date.

## Purchase workflow

**Draft → Management review → Procurement sourcing → Finance budget review → General Secretary → Mayor → Approved → Purchase order → Partial / full receiving → Invoice settlement → Closed.**

The General Secretary can complete approval below a configured Mayor threshold. Default zero requires Mayor approval for every request. Deputy Mayor payroll delegation does not grant procurement approval; procurement authority must be explicitly configured through roles.

- Requesters add specifications, stock item/service, unit, quantity and estimated unit cost before submitting. Draft/returned headers and lines are editable. Ordinary requesters use their assigned office or explicitly granted branch scope.
- Management approves the need. Procurement collects supplier quotations, prices every line (including tax), records freight/validity/delivery terms, and recommends a supplier with an award justification. Fewer valid quotes require an explicit exception for Finance review.
- Finance checks the allocation against existing commitments for the branch/year/currency, including paid/closed purchases. Approved spending cannot be made available again merely by closing a request. Allocations cannot be reduced below commitments.
- Approvers cannot approve their own requests. Admin overrides require an audit note. Every transition is checked server-side; out-of-order approval, price changes after submission and duplicate orders are rejected.
- Returns require a reason and restart at the requester. Approved but unissued purchases can be reopened for renewed approval. Finance can cancel an unfulfilled order only after invoices are cancelled and no goods were accepted.
- Orders snapshot line descriptions, quantities, unit prices/tax, supplier name, total and freight. PDF/Excel/CSV order output is available.
- Stores/Logistics records inspection quantities and delivery-note references. Partial deliveries remain open; rejected goods never enter stock. Accepted quantities cannot exceed outstanding order quantities. Receipt retries are idempotent.
- Finance matches invoice amounts against both order value and accepted goods, considering other matched/authorized/paid invoices. General Secretary authorizes payment; Finance records the actual payment date/reference. This records settlement rather than initiating bank payments. Supplier invoice numbers are unique. Draft invoices can be amended; unpaid authorization can be returned with a reason.
- Closure requires full receiving, settled invoices covering the order value, and no outstanding invoices.

## Logistics

The append-only warehouse ledger supports receipts, employee/department issues, atomic warehouse transfers and authorized stock-count adjustments. Stock cannot go negative. Serializable transactions and operation keys protect concurrent/retried postings. Quantity and price fields support four decimal places; monetary totals round to two. Management can authorize adjustments with reasons. Item units and warehouse branches cannot change after relevant transactions exist.

Dispatches link requests, branches, existing fleet vehicles and drivers. Stages are Planned → Dispatched → Delivered, with cancellation reasons and recipient/proof references. A vehicle cannot have two active dispatches. Warehouse issue transactions and delivery tracking are separate records.

## Reports, documents and access

Reports cover requisitions/current office, invoices, supplier spend by currency, stock, low stock, full stock ledger, outstanding orders, budgets and deliveries. Filters and PDF/Excel/CSV output are available. Web lists have 20/50/100/200/All controls; native lists support scoped page filters and bounded previews.

CSV samples/imports are at the top of requisition, supplier, stock catalogue, warehouse, dispatch, budget and request quotation/invoice sections. Each requisition CSV row creates a draft request with one line. Imports validate required fields and roll back the complete file on a failed row.

Request documents accept verified PDF/JPEG/PNG content up to 5 MB. Viewing and downloads are scoped to the request. The current office, immutable activity log and in-app notifications connect requester and reviewers to the record. Procurement events do not send external WhatsApp/email messages automatically.

Branch scopes apply to requests and children, warehouses, stock, deliveries and budgets. Ordinary requesters only see their own requisitions; work roles see their authorized branches. Policy/account/role administration remains restricted. Native catalog, loads and actions enforce the same menu, role and workflow checks as web handlers.

## Verification

`DHG_PROCUREMENT_CHECK=1 DHG_PROCUREMENT_DESIGN=1 python3 scripts/check-native-admin.py` uses disposable local MySQL only. It verifies the complete workflow, budget rejection, premature/unauthorized actions, partial receiving, replay/concurrent stock safety, invoice matching/payment, document access, private requests/branch scope, CSV rollback, PDF output and phone/desktop light/dark layouts. Browser checks use a temporary Playwright installation and local Chrome.

`mobile/test/procurement_mobile_test.dart` verifies native request navigation, current-office display and receipt submission with a hidden operation key at 320px. Existing employee/payroll/task/meeting regression suites remain applicable.
