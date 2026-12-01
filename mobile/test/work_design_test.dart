import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:garowe_hr_mobile/main.dart';
import 'package:garowe_hr_mobile/api.dart';
import 'package:garowe_hr_mobile/management.dart';
import 'package:garowe_hr_mobile/work_widgets.dart';
import 'package:garowe_hr_mobile/ui_preferences.dart';

void main() {
  for (final width in [320.0, 390.0, 768.0]) {
    for (final dark in [false, true]) {
      testWidgets(
        'Work list $width dark=$dark stays readable and opens records',
        (tester) async {
          tester.view.physicalSize = Size(width, 1000);
          tester.view.devicePixelRatio = 1;
          addTearDown(tester.view.resetPhysicalSize);
          addTearDown(tester.view.resetDevicePixelRatio);
          var opened = 0;
          await tester.pumpWidget(
            MaterialApp(
              theme: dark ? civicDarkTheme(civicTheme()) : civicTheme(),
              home: Scaffold(
                body: WorkList(
                  items: [
                    {
                      'id': 1,
                      'title':
                          'A detailed team responsibility for city infrastructure and employee coordination',
                      'description':
                          'Instructions remain readable on a narrow screen.',
                      'status': 'InProgress',
                      'dueDate': '2026-12-02',
                      'teamId': 9,
                      'assigneeName': 'Employee with a long name',
                    },
                  ],
                  isMeeting: false,
                  onOpen: (_) => opened++,
                  reload: () {},
                ),
              ),
            ),
          );
          await tester.pumpAndSettle();
          expect(tester.takeException(), isNull);
          expect(find.byType(WorkRecordTile), findsOneWidget);
          await tester.tap(find.byType(WorkRecordTile));
          expect(opened, 1);
          await tester.enterText(find.byType(TextField), 'missing');
          await tester.pumpAndSettle();
          expect(find.text('No records match this selection.'), findsOneWidget);
          expect(tester.takeException(), isNull);
        },
      );
    }
  }
  testWidgets(
    'Team tasks keep member lists and responsibilities collapsed at 320px',
    (tester) async {
      tester.view.physicalSize = const Size(320, 1000);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.resetPhysicalSize);
      addTearDown(tester.view.resetDevicePixelRatio);
      await tester.pumpWidget(
        MaterialApp(
          theme: civicTheme(),
          home: TeamTasks(api: TeamDesignApi()),
        ),
      );
      await tester.pumpAndSettle();
      expect(find.text('Employee One'), findsNothing);
      await tester.tap(find.text('Service team task'));
      await tester.pumpAndSettle();
      expect(find.text('Subtasks & responsibilities'), findsOneWidget);
      expect(tester.takeException(), isNull);
    },
  );
}

class TeamDesignApi extends Api {
  TeamDesignApi() : super(Uri.parse('https://fixture.test'));
  @override
  Future<dynamic> get(String path) async {
    if (path.contains('/options')) {
      return {'canAssign': true, 'actorId': 'self', 'people': []};
    }
    return [
      {
        'id': 1,
        'title': 'Service team task',
        'brief': 'Coordinate responsibilities.',
        'done': 1,
        'total': 2,
        'canManage': true,
        'members': [
          {'name': 'Employee One'},
          {'name': 'Employee Two'},
        ],
        'subtasks': [
          {'responsibility': 'Prepare records', 'assignments': []},
        ],
      },
    ];
  }
}
