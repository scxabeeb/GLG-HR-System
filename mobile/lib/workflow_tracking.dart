import 'package:flutter/material.dart';
import 'api.dart';
import 'main.dart' show DataView, contentList, date, message, money;
import 'ui_preferences.dart';
import 'work_widgets.dart';

class WorkflowTrackingScreen extends StatelessWidget {
  const WorkflowTrackingScreen({super.key, required this.api});
  final Api api;
  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(title: const UiText('Requests & approvals')),
    body: DataView(
      load: () => api.get('/api/mobile/v2/workflow'),
      builder: (data, reload) {
        final summary = data is Map ? data : {};
        final leave = summary['leave'] as List? ?? [];
        final payroll = summary['payroll'] as List? ?? [];
        return contentList([
          UiText(
            summary['organization'] == true
                ? 'Leave and payroll progress across your authorized branches. No employee profile is required.'
                : 'Follow your leave and payroll through each approval stage. Unpublished salary amounts remain private.',
          ),
          const WorkSectionHeading(
            'Leave requests',
            icon: Icons.beach_access_outlined,
          ),
          const UiText('Employee → HR → General Secretary'),
          if (leave.isEmpty) const UiText('No leave requests yet.'),
          for (final item in leave) _trackingCard(context, item, 2),
          const WorkSectionHeading(
            'Payroll progress',
            icon: Icons.account_balance_outlined,
          ),
          const UiText(
            'HR → Admin / Finance → General Secretary → Mayor → Payment',
          ),
          if (payroll.isEmpty)
            const UiText('No payroll periods available yet.'),
          for (final item in payroll) _trackingCard(context, item, 5),
        ], refresh: () async => reload());
      },
    ),
  );
  Widget _trackingCard(BuildContext context, dynamic item, int stages) => Card(
    child: Padding(
      padding: const EdgeInsets.all(16),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          UiText.raw(
            '${date(item['from'])} – ${date(item['to'])}',
            style: Theme.of(context).textTheme.titleSmall,
          ),
          const SizedBox(height: 8),
          if ((item['currentOffice'] ?? '').toString().isNotEmpty)
            Wrap(
              spacing: 8,
              crossAxisAlignment: WrapCrossAlignment.center,
              children: [
                const Icon(Icons.business_outlined, size: 18),
                const UiText('Currently with'),
                UiText.raw(
                  item['currentOffice'],
                  style: const TextStyle(fontWeight: FontWeight.w700),
                ),
              ],
            ),
          const SizedBox(height: 6),
          UiText.raw(item['stage'] ?? item['status']),
          const SizedBox(height: 12),
          LinearProgressIndicator(
            value: ((item['step'] as num?)?.toDouble() ?? 0) / stages,
            borderRadius: BorderRadius.circular(5),
            minHeight: 5,
          ),
          if ((item['note'] ?? '').toString().isNotEmpty)
            Padding(
              padding: const EdgeInsets.only(top: 8),
              child: UiText.raw(item['note']),
            ),
        ],
      ),
    ),
  );
}

class PayrollReviewScreen extends StatelessWidget {
  const PayrollReviewScreen({super.key, required this.api});
  final Api api;
  Future<void> decide(
    BuildContext context,
    int id,
    String action,
    VoidCallback reload,
  ) async {
    final reason = TextEditingController();
    final accepted = await showDialog<bool>(
      context: context,
      builder: (dialog) => AlertDialog(
        title: UiText('$action payroll?'),
        content: action == 'Reject'
            ? TextField(
                controller: reason,
                maxLength: 500,
                decoration: const InputDecoration(labelText: 'Return reason'),
              )
            : const UiText(
                'This moves payroll to the next approval stage. The server rechecks your permission and calculation data.',
              ),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(dialog, false),
            child: const UiText('Cancel'),
          ),
          FilledButton(
            onPressed: () => Navigator.pop(dialog, true),
            child: const UiText('Confirm'),
          ),
        ],
      ),
    );
    final text = reason.text.trim();
    reason.dispose();
    if (accepted != true || !context.mounted) return;
    if (action == 'Reject' && text.isEmpty) {
      message(context, 'Enter a return reason.');
      return;
    }
    try {
      await api.post('/api/mobile/v2/payroll-review/$id', {
        'action': action,
        'reason': text,
      });
      reload();
    } catch (error) {
      if (context.mounted) message(context, error);
    }
  }

  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(title: const UiText('Payroll approvals')),
    body: DataView(
      load: () => api.get('/api/mobile/v2/payroll-review'),
      builder: (data, reload) => contentList([
        if (api.canDelegatePayroll)
          OutlinedButton.icon(
            icon: const Icon(Icons.admin_panel_settings_outlined),
            label: const UiText('Deputy approval access'),
            onPressed: () => Navigator.push(
              context,
              MaterialPageRoute(
                builder: (_) => PayrollDelegatesScreen(api: api),
              ),
            ),
          ),
        const UiText(
          'HR → Admin / Finance → General Secretary → Mayor → Payment',
        ),
        if ((data as List).isEmpty)
          const UiText('No payroll periods available yet.'),
        for (final run in data)
          Card(
            child: Padding(
              padding: const EdgeInsets.all(16),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  UiText.raw(
                    '${date(run['from'])} – ${date(run['to'])}',
                    style: Theme.of(context).textTheme.titleSmall,
                  ),
                  const SizedBox(height: 8),
                  UiText.raw(run['stage']),
                  const SizedBox(height: 10),
                  OutlinedButton.icon(
                    icon: const Icon(Icons.receipt_long_outlined),
                    label: const UiText('Review payroll details'),
                    onPressed: () => Navigator.push(
                      context,
                      MaterialPageRoute(
                        builder: (_) =>
                            PayrollRunReviewScreen(api: api, id: run['id']),
                      ),
                    ).then((_) => reload()),
                  ),
                  Wrap(
                    spacing: 8,
                    runSpacing: 6,
                    children: [
                      for (final action in run['actions'] as List)
                        OutlinedButton(
                          onPressed: () =>
                              decide(context, run['id'], action, reload),
                          child: UiText(
                            action == 'Approve'
                                ? (run['status'] == 'Submitted'
                                      ? 'Forward to Mayor'
                                      : 'Final approval')
                                : action == 'Submit'
                                ? 'Submit to General Secretary'
                                : 'Return for correction',
                          ),
                        ),
                    ],
                  ),
                ],
              ),
            ),
          ),
      ], refresh: () async => reload()),
    ),
  );
}

class PayrollDelegatesScreen extends StatelessWidget {
  const PayrollDelegatesScreen({super.key, required this.api});
  final Api api;
  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(title: const UiText('Deputy approval access')),
    body: DataView(
      load: () => api.get('/api/mobile/v2/payroll-delegates'),
      builder: (data, reload) => contentList([
        const UiText(
          'Grant or revoke Deputy Mayor final payroll approval after General Secretary review.',
        ),
        if ((data as List).isEmpty)
          const UiText('No active Deputy Mayor accounts.'),
        for (final deputy in data)
          Card(
            child: ListTile(
              title: UiText.raw(deputy['name']),
              subtitle: UiText(
                deputy['active'] == true ? 'Approval enabled' : 'View only',
              ),
              trailing: IconButton(
                icon: Icon(
                  deputy['active'] == true
                      ? Icons.lock_open_outlined
                      : Icons.lock_outline,
                ),
                tooltip: deputy['active'] == true
                    ? 'Revoke approval access'
                    : 'Grant approval access',
                onPressed: () async {
                  final grant = deputy['active'] != true;
                  final accepted = await showDialog<bool>(
                    context: context,
                    builder: (dialog) => AlertDialog(
                      title: UiText(
                        grant
                            ? 'Grant approval access?'
                            : 'Revoke approval access?',
                      ),
                      content: UiText.raw(deputy['name']),
                      actions: [
                        TextButton(
                          onPressed: () => Navigator.pop(dialog, false),
                          child: const UiText('Cancel'),
                        ),
                        FilledButton(
                          onPressed: () => Navigator.pop(dialog, true),
                          child: const UiText('Confirm'),
                        ),
                      ],
                    ),
                  );
                  if (accepted != true) return;
                  try {
                    await api.post(
                      '/api/mobile/v2/payroll-delegates/${deputy['id']}',
                      {'active': grant},
                    );
                    reload();
                  } catch (error) {
                    if (context.mounted) message(context, error);
                  }
                },
              ),
            ),
          ),
      ], refresh: () async => reload()),
    ),
  );
}

class PayrollRunReviewScreen extends StatelessWidget {
  const PayrollRunReviewScreen({
    super.key,
    required this.api,
    required this.id,
  });
  final Api api;
  final int id;
  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(title: const UiText('Payroll review details')),
    body: DataView(
      load: () => api.get('/api/mobile/v2/payroll-review/$id'),
      builder: (data, reload) => contentList([
        UiText.raw(
          '${date(data['from'])} – ${date(data['to'])}',
          style: Theme.of(context).textTheme.titleLarge,
        ),
        UiText.raw(data['stage']),
        const WorkSectionHeading(
          'Employee calculation details',
          icon: Icons.receipt_long_outlined,
        ),
        if ((data['lines'] as List).isEmpty)
          const UiText('Payroll has not been calculated yet.'),
        for (final line in data['lines'] as List)
          Card(
            child: Padding(
              padding: const EdgeInsets.all(14),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  UiText.raw(
                    '${line['fullName']} · ${line['employeeNumber']}',
                    style: Theme.of(context).textTheme.titleSmall,
                  ),
                  const SizedBox(height: 8),
                  UiText.raw(
                    'Gross: ${line['currency']} ${money(line['gross'])}',
                  ),
                  UiText.raw(
                    'Attendance deduction: ${money(line['attendanceApplied'])} · Unpaid leave: ${money(line['unpaidLeave'])}',
                  ),
                  const Divider(),
                  UiText.raw(
                    'Net: ${line['currency']} ${money(line['net'])}',
                    style: Theme.of(context).textTheme.titleSmall,
                  ),
                ],
              ),
            ),
          ),
        Wrap(
          spacing: 8,
          runSpacing: 6,
          children: [
            for (final action in data['actions'] as List)
              OutlinedButton(
                onPressed: () => PayrollReviewScreen(
                  api: api,
                ).decide(context, id, action, reload),
                child: UiText(
                  action == 'Approve'
                      ? (data['status'] == 'Submitted'
                            ? 'Forward to Mayor'
                            : 'Final approval')
                      : action == 'Submit'
                      ? 'Submit to General Secretary'
                      : 'Return for correction',
                ),
              ),
          ],
        ),
      ], refresh: () async => reload()),
    ),
  );
}
