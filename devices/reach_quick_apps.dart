import 'dart:async';
import 'dart:convert';

import 'package:desktop_multi_window/desktop_multi_window.dart';
import 'package:flutter/material.dart';
import 'package:window_manager/window_manager.dart';
import '../../common.dart';
import '../../models/platform_model.dart';
import '../../utils/multi_window_manager.dart';

class ReachQuickApps extends StatefulWidget {
  final String peer, scope;
  final bool Function() stillOwned;
  const ReachQuickApps(
      {required super.key,
      required this.peer,
      required this.scope,
      required this.stillOwned});

  @override
  State<ReachQuickApps> createState() => _ReachQuickAppsState();
}

class _ReachQuickAppsState extends State<ReachQuickApps> {
  Map<String, String> pins = {};
  String? notice;
  bool busy = false;
  String get pref => 'reach-apps-${widget.scope}';

  @override
  void initState() {
    super.initState();
    try {
      final raw = bind.mainGetPeerOptionSync(id: widget.peer, key: pref);
      if (raw.isNotEmpty) pins = Map<String, String>.from(jsonDecode(raw));
    } catch (_) {}
  }

  Future<void> save(Map<String, String> items) async {
    if (!mounted || !widget.stillOwned()) return;
    await bind.mainSetPeerOption(
        id: widget.peer, key: pref, value: jsonEncode(items));
    if (mounted) setState(() => pins = items);
  }

  Future<void> use(String? app) async {
    if (busy || !widget.stillOwned()) return;
    setState(() {
      busy = true;
      notice = 'Waiting for the remote desktop';
    });
    try {
      final session = await rustDeskWinManager.newRemoteDesktop(widget.peer);
      final until = DateTime.now().add(const Duration(seconds: 90));
      var formed = false;
      while (mounted && widget.stillOwned() && DateTime.now().isBefore(until)) {
        dynamic reply;
        try {
          reply = await DesktopMultiWindow.invokeMethod(
                  session.windowId, 'reachAppCatalog', widget.peer)
              .timeout(const Duration(seconds: 3));
          formed = true;
        } catch (_) {
          if (formed) break;
        }
        if (reply is String) {
          final data = jsonDecode(reply);
          if (data is! Map) {
            notice =
                'Pair this computer and share apps on the remote PC first.';
            return;
          }
          final apps = Map<String, String>.from(data);
          if (app != null) {
            if (!apps.containsKey(app)) {
              notice = 'This app is no longer shared.';
              return;
            }
            if (!mounted || !widget.stillOwned()) return;
            final sent = await DesktopMultiWindow.invokeMethod(session.windowId,
                'reachOpenApp', jsonEncode({'peer': widget.peer, 'app': app}));
            notice = sent == true ? null : 'This app is no longer shared.';
          } else if (apps.isEmpty) {
            notice = 'Share apps in Security on the remote PC first.';
          } else {
            await windowManager.focus();
            if (!mounted || !widget.stillOwned()) return;
            final chosen = await showDialog<String>(
                context: context,
                builder: (ctx) => SimpleDialog(
                        title: Text(translate('Add an app')),
                        children: [
                          for (final entry in apps.entries)
                            SimpleDialogOption(
                                onPressed: () => Navigator.pop(ctx, entry.key),
                                child: Text(entry.value)),
                        ]));
            if (chosen != null && mounted && widget.stillOwned()) {
              await save({...pins, chosen: apps[chosen]!});
            }
            notice = null;
          }
          return;
        }
        await Future.delayed(const Duration(milliseconds: 600));
      }
      notice = 'The remote desktop was not ready.';
    } catch (_) {
      notice = 'The remote desktop was not ready.';
    } finally {
      if (mounted) setState(() => busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
      const SizedBox(height: 20),
      Text(translate('Quick launch'),
          style: Theme.of(context).textTheme.titleLarge),
      const SizedBox(height: 10),
      Wrap(spacing: 8, runSpacing: 6, children: [
        for (final app in pins.entries)
          InputChip(
              label: Text(app.value),
              avatar: const Icon(Icons.apps, size: 16),
              onPressed: busy ? null : () => use(app.key),
              onDeleted: busy ? null : () => save({...pins}..remove(app.key))),
        ActionChip(
            avatar: const Icon(Icons.add, size: 16),
            label: Text(translate('Add an app')),
            onPressed: busy ? null : () => use(null)),
      ]),
      if (notice != null)
        Padding(
            padding: const EdgeInsets.only(top: 8),
            child: Text(translate(notice!))),
    ]);
  }
}
