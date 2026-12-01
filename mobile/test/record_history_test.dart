import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:garowe_hr_mobile/api.dart';
import 'package:garowe_hr_mobile/main.dart';
import 'package:garowe_hr_mobile/record_history.dart';
import 'package:garowe_hr_mobile/ui_preferences.dart';

class HistoryApi extends Api {
  HistoryApi() : super(Uri.parse('https://fixture.test'));
  Uri? last;
  @override
  Future<dynamic> get(String path) async {
    if (path.contains('/manage/options')) {
      return {
        'people': [],
        'canAssign': false,
        'canOrganize': false,
        'actorId': 'me',
      };
    }
    last = Uri.parse(path);
    final section = last!.pathSegments.last;
    final page = int.parse(last!.queryParameters['page'] ?? '1');
    final item = switch (section) {
      'tasks' => {
        'id': page,
        'title': 'Task page $page',
        'status': 'Open',
        'description': 'Information',
        'assigneeName': 'Employee',
        'dueDate': '2026-12-01',
      },
      'meetings' => {
        'id': page,
        'title': 'Meeting page $page',
        'agenda': 'Agenda',
        'startsUtc': '2026-12-01T06:00:00Z',
        'endsUtc': '2026-12-01T07:00:00Z',
        'attending': 1,
        'invited': 2,
      },
      'attendance' => {
        'id': page,
        'date': '2026-12-01',
        'status': 'Present',
        'workedHours': 8,
        'missingMinutes': 0,
        'lateMinutes': 0,
        'firstIn': '2026-12-01T06:30:00',
        'lastOut': '2026-12-01T14:30:00',
      },
      _ => {
        'id': page,
        'from': '2026-12-01',
        'to': '2026-12-31',
        'status': 'Paid',
        'currency': 'USD',
        'net': 400,
      },
    };
    return {
      'items': [item],
      'total': 41,
      'page': page,
      'totalPages': 3,
      'pageSize': 20,
    };
  }
}

void main() {
  for (final section in ['tasks', 'meetings', 'attendance', 'payroll']) {
    testWidgets('$section history filters and paging fit 320px dark mode', (
      tester,
    ) async {
      tester.view.physicalSize = const Size(320, 800);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.resetPhysicalSize);
      addTearDown(tester.view.resetDevicePixelRatio);
      final api = HistoryApi();
      await tester.pumpWidget(
        MaterialApp(
          theme: civicDarkTheme(civicTheme()),
          home: Scaffold(
            body: RecordHistory(api: api, section: section),
          ),
        ),
      );
      await tester.pumpAndSettle();
      await tester.ensureVisible(find.byTooltip('Next page'));
      await tester.tap(find.byTooltip('Next page'));
      await tester.pumpAndSettle();
      expect(api.last!.queryParameters['page'], '2');
      await tester.ensureVisible(find.text('Filters'));
      await tester.tap(find.text('Filters'));
      await tester.pumpAndSettle();
      await tester.enterText(find.byType(TextField), 'Specific record');
      await tester.ensureVisible(find.text('Apply filters'));
      await tester.tap(find.text('Apply filters'));
      await tester.pumpAndSettle();
      expect(api.last!.queryParameters['search'], 'Specific record');
      expect(api.last!.queryParameters['page'], '1');
      await tester.ensureVisible(find.text('Clear filters'));
      await tester.tap(find.text('Clear filters'));
      await tester.pumpAndSettle();
      expect(api.last!.queryParameters.containsKey('search'), isFalse);
      expect(tester.takeException(), isNull);
    });
  }
}
