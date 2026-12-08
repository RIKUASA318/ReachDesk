import 'package:flutter/material.dart';
import 'package:flutter_hbb/common/widgets/reach_session.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  testWidgets('approval retains the requested peer and fingerprint with reduced motion',
      (tester) async {
    await tester.pumpWidget(const MaterialApp(home: MediaQuery(
      data: MediaQueryData(disableAnimations: true),
      child: Scaffold(body: ReachConnectionProgress(
        brand: 'Reach', title: 'Waiting for approval', peer: '123 456',
        detail: 'Verify device fingerprint ABCD-EFGH',
      )),
    )));
    expect(find.text('Waiting for approval'), findsOneWidget);
    expect(find.text('123 456'), findsOneWidget);
    expect(find.textContaining('ABCD-EFGH'), findsOneWidget);
    expect(find.byType(LinearProgressIndicator), findsNothing);
  });

  testWidgets('an active session identifies the controller and exposes permitted actions',
      (tester) async {
    var clicks = 0;
    await tester.pumpWidget(MaterialApp(theme: ThemeData.dark(), home: Scaffold(
      body: SizedBox(width: 300, child: Column(children: [
        const ReachSessionIdentity(state: 'Assistance in progress',
            name: 'Laptop', peer: '123 456', mode: 'Remote desktop session',
            elapsed: Text('00:12')),
        ReachPermissionTile(icon: Icons.keyboard, label: 'Keyboard', hint: 'Input',
            enabled: true, onTap: () => clicks++),
        const ReachPermissionTile(icon: Icons.mic, label: 'Audio', hint: 'Audio',
            enabled: false, onTap: null),
      ])),
    )));
    expect(find.text('Laptop'), findsOneWidget);
    expect(find.text('123 456'), findsOneWidget);
    expect(find.text('00:12'), findsOneWidget);
    await tester.tap(find.text('Keyboard'));
    await tester.tap(find.text('Audio'));
    expect(clicks, 1);
    expect(tester.takeException(), isNull);
  });
}
