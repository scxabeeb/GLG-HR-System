# Staff messages

Open Workspace → Staff messages (`/Operations/Messages`). Send to all active employee accounts, a department's current assignments, an individual employee, or a checked custom group. Search by name or employee ID. Messages are limited to 160 characters and always appear in the employee inbox.

Any active user with a directly assigned role other than Employee may send, including custom roles. Employee-only and roleless accounts cannot open the composer or send directly. The Messages / Send staff messages permissions can further deny access per role or user. Permission checks run again at send time.

WhatsApp is optional and uses the existing approved staff template, system sender and worker. Only recipients whose registered mobile number matches their current opt-in are queued; others receive inbox only. A queued/accepted WhatsApp message is not confirmed phone delivery. This feature does not add phone-network SMS.

Each compose form has a batch ID. Repeated submissions of that batch do not create duplicate inbox/WhatsApp entries. All recipients and the batch save in one database transaction. Senders see their own last 50 batches; administrators can see all batches. Audits record sender, audience and counts.

Validation: `DHG_MESSAGES_CHECK=1 python3 scripts/check-native-admin.py` uses an isolated temporary MySQL database and never sends real external messages.
