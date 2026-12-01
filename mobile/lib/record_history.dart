import 'package:flutter/material.dart';
import 'api.dart';
import 'main.dart'
    show date, money, TaskScreen, MeetingScreen, PayslipScreen, statusLabel;
import 'management.dart';
import 'workflow_tracking.dart';
import 'ui_preferences.dart';
import 'work_widgets.dart';

class RecordHistory extends StatefulWidget {
  const RecordHistory({super.key, required this.api, required this.section});
  final Api api;
  final String section;
  @override
  State<RecordHistory> createState() => _RecordHistoryState();
}

class _RecordHistoryState extends State<RecordHistory> {
  final search = TextEditingController();
  String status = '';
  DateTimeRange? range;
  int page = 1, size = 20;
  late Future<dynamic> future;
  String get title => switch (widget.section) {
    'tasks' => 'My tasks',
    'meetings' => 'My meetings',
    'attendance' => 'My attendance',
    _ => 'My published payslips',
  };
  List<String> get statuses => switch (widget.section) {
    'tasks' => ['Open', 'InProgress', 'Done', 'Cancelled'],
    'meetings' => ['Upcoming', 'In progress', 'Ended', 'Cancelled'],
    'attendance' => [
      'Present',
      'Absent',
      'Incomplete punch',
      'Short hours',
      'Late',
      'On leave (partial)',
      'Holiday',
      'Weekend',
      'On leave',
    ],
    _ => ['Locked', 'Paid'],
  };
  @override
  void initState() {
    super.initState();
    future = load();
  }

  @override
  void dispose() {
    search.dispose();
    super.dispose();
  }

  Future<dynamic> load() => widget.api.get(
    Uri(
      path: '/api/mobile/v2/history/${widget.section}',
      queryParameters: {
        'page': '$page',
        'pageSize': '$size',
        if (search.text.trim().isNotEmpty) 'search': search.text.trim(),
        if (status.isNotEmpty) 'status': status,
        if (range != null)
          'from': range!.start.toIso8601String().split('T').first,
        if (range != null) 'to': range!.end.toIso8601String().split('T').first,
      },
    ).toString(),
  );
  void reload({bool reset = false}) {
    setState(() {
      if (reset) page = 1;
      future = load();
    });
  }

  Future<void> dates() async {
    final selected = await showDateRangePicker(
      context: context,
      firstDate: DateTime(1900),
      lastDate: DateTime(2100),
      initialDateRange: range,
    );
    if (selected != null && mounted) {
      range = selected;
      reload(reset: true);
    }
  }

  Future<void> open(Map<String, dynamic> item) async {
    final Widget? screen = switch (widget.section) {
      'tasks' => TaskScreen(api: widget.api, task: item),
      'meetings' => MeetingScreen(api: widget.api, id: item['id']),
      'payroll' => PayslipScreen(api: widget.api, id: item['id']),
      _ => null,
    };
    if (screen != null) {
      await Navigator.push(context, MaterialPageRoute(builder: (_) => screen));
      if (mounted) reload();
    }
  }

  @override
  Widget build(BuildContext context) => FutureBuilder<dynamic>(
    future: future,
    builder: (context, snapshot) {
      final data = snapshot.data is Map ? snapshot.data as Map : {};
      final items = List<Map<String, dynamic>>.from(
        data['items'] as List? ?? [],
      );
      final total = (data['total'] as num?)?.toInt() ?? 0,
          current = (data['page'] as num?)?.toInt() ?? page,
          pages = (data['totalPages'] as num?)?.toInt() ?? 1;
      return Column(
        children: [
          if (widget.section == 'tasks' || widget.section == 'meetings')
            ManagementActions(
              api: widget.api,
              module: widget.section,
              refresh: () => reload(),
            ),
          Expanded(
            child: RefreshIndicator(
              onRefresh: () async {
                reload();
                await future;
              },
              child: ListView(
                padding: const EdgeInsets.all(16),
                children: [
                  UiText(title, style: Theme.of(context).textTheme.titleLarge),
                  if (widget.section == 'payroll')
                    Wrap(
                      spacing: 8,
                      children: [
                        OutlinedButton.icon(
                          icon: const Icon(Icons.route_outlined),
                          label: const UiText('My leave & payroll status'),
                          onPressed: () => Navigator.push(
                            context,
                            MaterialPageRoute(
                              builder: (_) =>
                                  WorkflowTrackingScreen(api: widget.api),
                            ),
                          ),
                        ),
                        if (widget.api.canReviewPayroll || widget.api.isAdmin)
                          OutlinedButton.icon(
                            icon: const Icon(Icons.fact_check_outlined),
                            label: const UiText('Payroll approvals'),
                            onPressed: () => Navigator.push(
                              context,
                              MaterialPageRoute(
                                builder: (_) =>
                                    PayrollReviewScreen(api: widget.api),
                              ),
                            ),
                          ),
                      ],
                    ),
                  Card(
                    child: ExpansionTile(
                      title: const UiText('Filters'),
                      subtitle: UiText.raw(
                        '${status.isEmpty ? 'All statuses' : statusLabel(status)}${range == null ? '' : ' · ${date(range!.start.toIso8601String())} – ${date(range!.end.toIso8601String())}'}',
                      ),
                      childrenPadding: const EdgeInsets.all(12),
                      children: [
                        TextField(
                          controller: search,
                          maxLength: 120,
                          decoration: localizeDecoration(
                            context,
                            const InputDecoration(
                              labelText: 'Search',
                              prefixIcon: Icon(Icons.search),
                            ),
                          ),
                          onSubmitted: (_) => reload(reset: true),
                        ),
                        DropdownButtonFormField<String>(
                          key: ValueKey(status),
                          initialValue: status,
                          isExpanded: true,
                          decoration: localizeDecoration(
                            context,
                            const InputDecoration(labelText: 'Status'),
                          ),
                          items: [
                            const DropdownMenuItem(
                              value: '',
                              child: UiText('All statuses'),
                            ),
                            for (final value in statuses)
                              DropdownMenuItem(
                                value: value,
                                child: UiText(statusLabel(value)),
                              ),
                          ],
                          onChanged: (value) {
                            status = value ?? '';
                            reload(reset: true);
                          },
                        ),
                        const SizedBox(height: 8),
                        Wrap(
                          spacing: 8,
                          runSpacing: 8,
                          children: [
                            OutlinedButton.icon(
                              onPressed: dates,
                              icon: const Icon(Icons.date_range),
                              label: const UiText('Date range'),
                            ),
                            FilledButton(
                              onPressed: () => reload(reset: true),
                              child: const UiText('Apply filters'),
                            ),
                            TextButton(
                              onPressed: () {
                                search.clear();
                                status = '';
                                range = null;
                                reload(reset: true);
                              },
                              child: const UiText('Clear filters'),
                            ),
                          ],
                        ),
                        UiText(
                          widget.section == 'tasks'
                              ? 'Dates filter task due dates. Undated tasks appear when no dates are selected.'
                              : widget.section == 'meetings'
                              ? 'Dates use meeting start time in East Africa Time.'
                              : widget.section == 'payroll'
                              ? 'Dates include payroll periods overlapping the selected range.'
                              : 'Dates use East Africa Time.',
                        ),
                      ],
                    ),
                  ),
                  Wrap(
                    spacing: 12,
                    crossAxisAlignment: WrapCrossAlignment.center,
                    children: [
                      UiText.raw('$total records'),
                      SizedBox(
                        width: 150,
                        child: DropdownButtonFormField<int>(
                          initialValue: size,
                          decoration: localizeDecoration(
                            context,
                            const InputDecoration(labelText: 'Rows per page'),
                          ),
                          items: [
                            for (final n in [20, 50, 100, 200])
                              DropdownMenuItem(value: n, child: Text('$n')),
                          ],
                          onChanged: (n) {
                            size = n ?? 20;
                            reload(reset: true);
                          },
                        ),
                      ),
                    ],
                  ),
                  const SizedBox(height: 12),
                  if (snapshot.connectionState != ConnectionState.done)
                    const Center(child: CircularProgressIndicator())
                  else if (snapshot.hasError)
                    Column(
                      children: [
                        UiText.raw('${snapshot.error}'),
                        TextButton(
                          onPressed: () => reload(),
                          child: const UiText('Retry'),
                        ),
                      ],
                    )
                  else if (items.isEmpty)
                    const Padding(
                      padding: EdgeInsets.all(24),
                      child: UiText('No records match this selection.'),
                    )
                  else
                    ...items.map((item) => record(context, item)),
                  if (snapshot.connectionState == ConnectionState.done &&
                      !snapshot.hasError)
                    Wrap(
                      alignment: WrapAlignment.center,
                      crossAxisAlignment: WrapCrossAlignment.center,
                      spacing: 8,
                      children: [
                        IconButton(
                          tooltip: 'First page',
                          onPressed: current > 1
                              ? () {
                                  page = 1;
                                  reload();
                                }
                              : null,
                          icon: const Icon(Icons.first_page),
                        ),
                        IconButton(
                          tooltip: 'Previous page',
                          onPressed: current > 1
                              ? () {
                                  page = current - 1;
                                  reload();
                                }
                              : null,
                          icon: const Icon(Icons.chevron_left),
                        ),
                        UiText.raw('Page $current of $pages'),
                        IconButton(
                          tooltip: 'Next page',
                          onPressed: current < pages
                              ? () {
                                  page = current + 1;
                                  reload();
                                }
                              : null,
                          icon: const Icon(Icons.chevron_right),
                        ),
                        IconButton(
                          tooltip: 'Last page',
                          onPressed: current < pages
                              ? () {
                                  page = pages;
                                  reload();
                                }
                              : null,
                          icon: const Icon(Icons.last_page),
                        ),
                      ],
                    ),
                ],
              ),
            ),
          ),
        ],
      );
    },
  );
  Widget record(BuildContext context, Map<String, dynamic> item) {
    if (widget.section == 'tasks' || widget.section == 'meetings') {
      return Padding(
        padding: const EdgeInsets.only(bottom: 8),
        child: WorkRecordTile(
          title: (item['responsibility'] ?? item['title']).toString(),
          status: widget.section == 'tasks'
              ? statusLabel(item['status'])
              : item['cancelled'] == true
              ? 'Cancelled'
              : item['endedUtc'] != null ||
                    DateTime.parse(
                      item['endsUtc'],
                    ).isBefore(DateTime.now().toUtc())
              ? 'Ended'
              : DateTime.parse(
                  item['startsUtc'],
                ).isAfter(DateTime.now().toUtc())
              ? 'Upcoming'
              : 'In progress',
          when: widget.section == 'tasks'
              ? item['dueDate'] == null
                    ? 'No due date'
                    : date(item['dueDate'])
              : date(item['startsUtc'], time: true),
          meta: widget.section == 'tasks'
              ? (item['assigneeName'] ?? '').toString()
              : '${item['attending']} / ${item['invited']} checked in',
          description: (item['description'] ?? item['agenda'] ?? '').toString(),
          isMeeting: widget.section == 'meetings',
          team: item['teamId'] != null,
          onTap: () => open(item),
        ),
      );
    }
    if (widget.section == 'payroll') {
      return Card(
        child: ListTile(
          leading: const Icon(Icons.receipt_long_outlined),
          title: UiText.raw('${date(item['from'])} – ${date(item['to'])}'),
          subtitle: UiText.raw(
            '${item['currency']} ${money(item['net'])} · ${item['status']}',
          ),
          trailing: const Icon(Icons.chevron_right),
          onTap: () => open(item),
        ),
      );
    }
    return Card(
      child: ExpansionTile(
        leading: const Icon(Icons.event_available_outlined),
        title: UiText.raw('${date(item['date'])} · ${item['status']}'),
        subtitle: UiText.raw(
          '${item['workedHours']} hours · ${item['missingMinutes']} min missing',
        ),
        childrenPadding: const EdgeInsets.all(12),
        children: [
          UiText.raw(
            'Time in ${item['firstIn'] == null ? '—' : date(item['firstIn'], time: true)} · Time out ${item['lastOut'] == null ? '—' : date(item['lastOut'], time: true)} · EAT',
          ),
          UiText.raw(
            '${item['lateMinutes']} min late · ${item['statusMessage'] ?? ''}',
          ),
        ],
      ),
    );
  }
}
