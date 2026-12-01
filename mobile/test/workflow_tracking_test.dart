import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:garowe_hr_mobile/api.dart';
import 'package:garowe_hr_mobile/main.dart';
import 'package:garowe_hr_mobile/management.dart';
import 'package:garowe_hr_mobile/workflow_tracking.dart';

class TrackingApi extends Api {
  TrackingApi() : super(Uri.parse('https://fixture.test'));
  String? lastPath;
  Map<String, dynamic>? body;
  @override
  Future<dynamic> get(String path) async {
    if (path.endsWith('/payroll-delegates')) {
      return [
        {'id': 'deputy', 'name': 'Deputy Mayor', 'active': false},
      ];
    }
    if (path.endsWith('/payroll-review/2')) {
      return {
        'id': 2,
        'from': '2026-12-01',
        'to': '2026-12-31',
        'status': 'SecretaryApproved',
        'stage': 'Awaiting Mayor approval',
        'actions': ['Approve'],
        'lines': [
          {
            'fullName': 'Employee One',
            'employeeNumber': 'EMP0001',
            'currency': 'USD',
            'gross': 400,
            'attendanceApplied': 20,
            'unpaidLeave': 0,
            'net': 380,
          },
        ],
      };
    }
    if (path.endsWith('/workflow')) {
      return {
        'linked': true,
        'leave': [
          {
            'id': 1,
            'from': '2026-12-01',
            'to': '2026-12-04',
            'status': 'Pending',
            'stage': 'With HR — awaiting submission',
            'step': 0,
            'currentOffice': 'HR',
          },
        ],
        'payroll': [
          {
            'id': 2,
            'from': '2026-12-01',
            'to': '2026-12-31',
            'status': 'SecretaryApproved',
            'stage': 'Awaiting Mayor approval',
            'step': 3,
            'currentOffice': 'Mayor / authorized Deputy Mayor',
          },
        ],
      };
    }
    return [
      {
        'id': 2,
        'from': '2026-12-01',
        'to': '2026-12-31',
        'status': 'SecretaryApproved',
        'stage': 'Awaiting Mayor approval',
        'actions': ['Approve'],
      },
    ];
  }

  @override
  Future<dynamic> post(String path, Map<String, dynamic> values) async {
    lastPath = path;
    body = values;
    return {};
  }
}

void main() {
  testWidgets('Personal stage tracking fits a 320px screen', (tester) async {
    tester.view.physicalSize = const Size(320, 1000);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.resetPhysicalSize);
    addTearDown(tester.view.resetDevicePixelRatio);
    await tester.pumpWidget(
      MaterialApp(
        theme: civicTheme(),
        home: WorkflowTrackingScreen(api: TrackingApi()),
      ),
    );
    await tester.pumpAndSettle();
    expect(find.text('Currently with'), findsNWidgets(2));
    expect(find.text('Mayor / authorized Deputy Mayor'), findsOneWidget);
    expect(find.text('With HR — awaiting submission'), findsOneWidget);
    expect(find.text('Awaiting Mayor approval'), findsOneWidget);
    expect(tester.takeException(), isNull);
  });
  testWidgets(
    'Native approval queue confirms and submits the selected action',
    (tester) async {
      final api = TrackingApi();
      await tester.pumpWidget(
        MaterialApp(
          theme: civicTheme(),
          home: PayrollReviewScreen(api: api),
        ),
      );
      await tester.pumpAndSettle();
      await tester.tap(find.text('Final approval'));
      await tester.pumpAndSettle();
      await tester.tap(find.text('Confirm'));
      await tester.pumpAndSettle();
      expect(api.lastPath, '/api/mobile/v2/payroll-review/2');
      expect(api.body?['action'], 'Approve');
      expect(tester.takeException(), isNull);
    },
  );
  testWidgets('Task comments post content and refresh history', (tester) async {
    final api = TrackingApi();
    var saved = false;
    await tester.pumpWidget(
      MaterialApp(
        theme: civicTheme(),
        home: Scaffold(
          body: TaskCommentBox(api: api, id: 7, onSaved: () => saved = true),
        ),
      ),
    );
    await tester.enterText(find.byType(TextField), 'Documents received.');
    await tester.tap(find.text('Post comment'));
    await tester.pumpAndSettle();
    expect(api.lastPath, '/api/mobile/v2/manage/tasks/7/comments');
    expect(api.body?['text'], 'Documents received.');
    expect(saved, isTrue);
    expect(tester.takeException(), isNull);
  });
  testWidgets('Native payroll review shows amounts before approval', (
    tester,
  ) async {
    await tester.pumpWidget(
      MaterialApp(
        theme: civicTheme(),
        home: PayrollRunReviewScreen(api: TrackingApi(), id: 2),
      ),
    );
    await tester.pumpAndSettle();
    expect(find.text('Net: USD 380.00'), findsOneWidget);
    expect(find.text('Final approval'), findsOneWidget);
    expect(tester.takeException(), isNull);
  });
  testWidgets('Mayor can confirm deputy approval access from native screen', (
    tester,
  ) async {
    final api = TrackingApi();
    await tester.pumpWidget(
      MaterialApp(
        theme: civicTheme(),
        home: PayrollDelegatesScreen(api: api),
      ),
    );
    await tester.pumpAndSettle();
    await tester.tap(find.byTooltip('Grant approval access'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Confirm'));
    await tester.pumpAndSettle();
    expect(api.lastPath, '/api/mobile/v2/payroll-delegates/deputy');
    expect(api.body?['active'], isTrue);
    expect(tester.takeException(), isNull);
  });
}
