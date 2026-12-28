import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:garowe_hr_mobile/api.dart';
import 'package:garowe_hr_mobile/main.dart';
import 'package:garowe_hr_mobile/admin_workspace.dart';
import 'package:garowe_hr_mobile/ui_preferences.dart';

class ProcurementApi extends Api {
  ProcurementApi() : super(Uri.parse('https://fixture.test'));
  Map<String, dynamic>? saved;
  String? path;
  static const operation = 'efc8d391-d369-4f76-acfb-0ac4bd13f7b0';
  @override
  Future<dynamic> post(String route, Map<String, dynamic> body) async {
    if (route.endsWith('/OnPostReceiveAsync')) {
      saved = body;
      path = route;
      return {'message': 'Receipt recorded'};
    }
    final details = route.contains('/proc-details/');
    return {
      'fields': <dynamic>[],
      'filters': <dynamic>[],
      'actions': details
          ? [
              {
                'key': 'OnPostReceiveAsync',
                'label': 'Receive and inspect goods',
                'readOnly': false,
                'fields': [
                  {
                    'name': 'requestId',
                    'type': 'number',
                    'label': 'Request',
                    'value': 7,
                  },
                  {
                    'name': 'warehouseId',
                    'type': 'number',
                    'label': 'Warehouse',
                    'value': 1,
                  },
                  {
                    'name': 'orderLineId',
                    'type': 'number',
                    'label': 'Order line',
                    'value': 11,
                  },
                  {
                    'name': 'accepted',
                    'type': 'number',
                    'label': 'Accepted quantity',
                    'value': 2,
                  },
                  {
                    'name': 'rejected',
                    'type': 'number',
                    'label': 'Rejected quantity',
                    'value': 0,
                  },
                  {
                    'name': 'receivedDate',
                    'type': 'date',
                    'label': 'Received date',
                    'value': '2026-12-28',
                  },
                  {
                    'name': 'deliveryNote',
                    'type': 'text',
                    'label': 'Delivery note',
                    'value': 'DN-001',
                  },
                  {
                    'name': 'operationKey',
                    'type': 'text',
                    'label': 'Operation key',
                    'value': operation,
                  },
                ],
              },
            ]
          : <dynamic>[],
      'records': details
          ? {
              'RequestRecord': {
                'Id': 7,
                'Number': 'PR000007',
                'Title': 'Office materials',
                'CurrentOffice': 'Stores / Logistics — receiving',
                'Status': 'PartReceived',
                'Currency': 'USD',
                'Amount': 200,
                'Justification': 'Office supplies',
              },
            }
          : {
              'Items': [
                {
                  'Id': 7,
                  'Title': 'Office materials',
                  'CurrentOffice': 'Stores / Logistics — receiving',
                  'Status': 'PartReceived',
                  'Currency': 'USD',
                  'Amount': 200,
                },
              ],
            },
      'lookups': {
        'procurementRequests': [
          {'value': '7', 'label': 'PR000007 · Office materials'},
        ],
        'warehouses': [
          {'value': '1', 'label': 'Main store'},
        ],
        'orderLines': [
          {'value': '11', 'label': 'Printer paper'},
        ],
      },
    };
  }
}

void main() {
  testWidgets(
    'Native procurement request opens details and posts an idempotent receipt at 320px',
    (tester) async {
      tester.view.physicalSize = const Size(320, 850);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.resetPhysicalSize);
      addTearDown(tester.view.resetDevicePixelRatio);
      final api = ProcurementApi();
      await tester.pumpWidget(
        MaterialApp(
          theme: civicDarkTheme(civicTheme()),
          home: AdminModule(
            api: api,
            module: const {
              'key': 'proc-requests',
              'title': 'Purchase requisitions',
            },
          ),
        ),
      );
      await tester.pumpAndSettle();
      await tester.tap(find.text('Office materials'));
      await tester.pumpAndSettle();
      expect(find.text('Currently with'), findsOneWidget);
      expect(find.text('Stores / Logistics — receiving'), findsOneWidget);
      await tester.tap(find.text('Management'));
      await tester.pumpAndSettle();
      await tester.tap(find.text('Receive and inspect goods'));
      await tester.pumpAndSettle();
      expect(find.text('Operation key'), findsNothing);
      final save = find.byWidgetPredicate((w) => w is FilledButton).last;
      await tester.ensureVisible(save);
      await tester.tap(save);
      await tester.pumpAndSettle();
      await tester.tap(find.text('Confirm'));
      await tester.pumpAndSettle();
      expect(
        api.path,
        '/api/mobile/v2/admin/proc-details/action/OnPostReceiveAsync',
      );
      expect(api.saved!['values']['operationKey'], ProcurementApi.operation);
      expect(tester.takeException(), isNull);
    },
  );
}
