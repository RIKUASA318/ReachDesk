import 'dart:async';
import 'dart:convert';
import 'dart:ui' show FontFeature;

import 'package:flutter/material.dart';

const _teal = Color(0xff087d74);
const _mint = Color(0xff6edac5);

Color _accent(BuildContext context) =>
    Theme.of(context).brightness == Brightness.dark ? _mint : _teal;

class ReachConnectionProgress extends StatelessWidget {
  const ReachConnectionProgress({
    super.key,
    required this.brand,
    required this.title,
    required this.peer,
    this.detail,
  });

  final String brand;
  final String title;
  final String peer;
  final String? detail;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final accent = _accent(context);
    return SizedBox(
      width: 328,
      child: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(children: [
            Image.asset('assets/icon.png', height: 23, width: 23),
            const SizedBox(width: 8),
            Text(brand, style: theme.textTheme.labelLarge),
          ]),
          const SizedBox(height: 18),
          Semantics(
            liveRegion: true,
            header: true,
            child: Text(title, style: theme.textTheme.titleLarge),
          ),
          if (peer.isNotEmpty) ...[
            const SizedBox(height: 8),
            Row(children: [
              Icon(Icons.desktop_windows_outlined, size: 16, color: accent),
              const SizedBox(width: 7),
              Expanded(child: SelectableText(peer)),
            ]),
          ],
          if (detail != null && detail!.isNotEmpty) ...[
            const SizedBox(height: 10),
            SelectableText(detail!, style: theme.textTheme.bodyMedium),
          ],
          const SizedBox(height: 18),
          if (!MediaQuery.of(context).disableAnimations)
            LinearProgressIndicator(minHeight: 2, color: accent)
          else
            Divider(height: 2, color: accent),
        ],
      ),
    );
  }
}

class ReachSessionIdentity extends StatelessWidget {
  const ReachSessionIdentity({
    super.key,
    required this.state,
    required this.name,
    required this.peer,
    required this.mode,
    this.elapsed,
    this.action,
  });

  final String state;
  final String name;
  final String peer;
  final String mode;
  final Widget? elapsed;
  final Widget? action;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final accent = _accent(context);
    return Container(
      width: double.infinity,
      margin: const EdgeInsets.fromLTRB(6, 7, 6, 4),
      padding: const EdgeInsets.fromLTRB(12, 9, 10, 10),
      decoration: BoxDecoration(
        color: theme.colorScheme.surface,
        border: Border.all(color: theme.dividerColor),
        borderRadius: BorderRadius.circular(12),
      ),
      child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
        Row(children: [
          Image.asset('assets/icon.png', width: 18, height: 18),
          const SizedBox(width: 7),
          Expanded(child: Semantics(liveRegion: true, child: Text(state,
              style: theme.textTheme.labelLarge?.copyWith(color: accent)))),
          if (elapsed != null) elapsed!,
        ]),
        const SizedBox(height: 7),
        Row(children: [
          Expanded(child: Column(crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                if (name.isNotEmpty)
                  Tooltip(message: name, child: Text(name, maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                      style: theme.textTheme.titleMedium?.copyWith(fontWeight: FontWeight.w600))),
                SelectableText(peer, style: theme.textTheme.bodyMedium),
              ])),
          if (action != null) action!,
        ]),
        const SizedBox(height: 3),
        Text(mode, style: theme.textTheme.labelMedium),
      ]),
    );
  }
}

class ReachPermissionTile extends StatelessWidget {
  const ReachPermissionTile({
    super.key,
    required this.icon,
    required this.label,
    required this.hint,
    required this.enabled,
    required this.onTap,
  });

  final IconData icon;
  final String label;
  final String hint;
  final bool enabled;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final color = enabled ? _accent(context) : theme.colorScheme.onSurfaceVariant;
    final radius = BorderRadius.circular(7);
    return Semantics(
      label: label, toggled: enabled, enabled: onTap != null, button: true,
      child: Tooltip(message: hint, excludeFromSemantics: true,
        child: Material(
          color: color.withOpacity(enabled ? 0.13 : 0.06),
          borderRadius: radius,
          child: InkWell(
            borderRadius: radius,
            onTap: onTap,
            child: ExcludeSemantics(child: Padding(
              padding: const EdgeInsets.symmetric(horizontal: 3),
              child: Column(mainAxisAlignment: MainAxisAlignment.center, children: [
                Row(mainAxisSize: MainAxisSize.min, children: [
                  Icon(icon, size: 16, color: color),
                  const SizedBox(width: 3),
                  Icon(enabled ? Icons.check : Icons.remove, size: 12, color: color),
                ]),
                const SizedBox(height: 2),
                Text(label, maxLines: 1, overflow: TextOverflow.ellipsis,
                    style: theme.textTheme.labelSmall),
              ]),
            )),
          ),
        ),
      ),
    );
  }
}

/// The host decides which actions are available for this particular request.
class ReachApprovalActions extends StatelessWidget {
  const ReachApprovalActions({
    super.key,
    required this.rejectLabel,
    required this.allowLabel,
    required this.rememberLabel,
    required this.remember,
    required this.onReject,
    this.onAllow,
    this.onRemember,
    this.confirming = false,
  });

  final String rejectLabel, allowLabel, rememberLabel;
  final bool remember, confirming;
  final VoidCallback onReject;
  final VoidCallback? onAllow;
  final ValueChanged<bool>? onRemember;

  @override
  Widget build(BuildContext context) {
    final accent = _accent(context);
    return Padding(
      padding: const EdgeInsets.fromLTRB(6, 4, 6, 8),
      child: Column(mainAxisSize: MainAxisSize.min, children: [
        if (onRemember != null)
          CheckboxListTile(
            value: remember,
            onChanged: confirming ? null : (value) => onRemember!(value == true),
            title: Text(rememberLabel, style: Theme.of(context).textTheme.bodyMedium),
            contentPadding: EdgeInsets.zero,
            controlAffinity: ListTileControlAffinity.leading,
            dense: true,
            visualDensity: VisualDensity.compact,
          ),
        Row(children: [
          Expanded(child: OutlinedButton(onPressed: onReject, child: Text(rejectLabel))),
          if (onAllow != null) ...[
            const SizedBox(width: 8),
            Expanded(child: FilledButton(
              style: FilledButton.styleFrom(backgroundColor: accent,
                  foregroundColor: ThemeData.estimateBrightnessForColor(accent) ==
                      Brightness.dark ? Colors.white : Colors.black),
              onPressed: confirming ? null : onAllow,
              child: Text(allowLabel, textAlign: TextAlign.center),
            )),
          ],
        ]),
      ]),
    );
  }
}

/// Gives every menu label the same starting edge, including rows with custom icons.
class ReachMenuIcon extends StatelessWidget {
  const ReachMenuIcon(this.icon, {super.key});

  final Widget icon;

  @override
  Widget build(BuildContext context) =>
      SizedBox.square(dimension: 20, child: Center(child: icon));
}

/// Fixed title-bar actions for the active controller session.
class ReachSessionBar extends StatelessWidget {
  const ReachSessionBar({super.key, required this.label, required this.disconnectLabel,
    required this.onDisconnect, required this.onOpen, required this.controls});

  final String label, disconnectLabel;
  final VoidCallback onDisconnect, onOpen;
  final List<Widget> controls;

  @override
  Widget build(BuildContext context) {
    final compact = MediaQuery.sizeOf(context).width < 740;
    final theme = Theme.of(context);
    final colors = theme.colorScheme;
    final itemStyle = ButtonStyle(
      alignment: AlignmentDirectional.centerStart,
      minimumSize: const MaterialStatePropertyAll(Size(196, 30)),
      visualDensity: VisualDensity.standard,
      tapTargetSize: MaterialTapTargetSize.shrinkWrap,
      padding: const MaterialStatePropertyAll(EdgeInsets.symmetric(horizontal: 12)),
      iconSize: const MaterialStatePropertyAll(17),
      textStyle: MaterialStatePropertyAll(theme.textTheme.bodyMedium),
      shape: MaterialStatePropertyAll(RoundedRectangleBorder(borderRadius: BorderRadius.circular(5))),
    );
    final menuStyle = MenuStyle(
      padding: const MaterialStatePropertyAll(EdgeInsets.symmetric(horizontal: 4, vertical: 3)),
      backgroundColor: MaterialStatePropertyAll(colors.surface),
      surfaceTintColor: const MaterialStatePropertyAll(Colors.transparent),
      elevation: const MaterialStatePropertyAll(4),
      shape: MaterialStatePropertyAll(RoundedRectangleBorder(borderRadius: BorderRadius.circular(9))),
    );
    return Theme(
      data: theme.copyWith(menuButtonTheme: MenuButtonThemeData(style: itemStyle),
          menuTheme: MenuThemeData(style: menuStyle)),
      child: MenuAnchor(
        consumeOutsideTap: true,
        onOpen: onOpen,
        style: menuStyle,
        menuChildren: [
          ...controls,
          MenuItemButton(
            style: itemStyle.copyWith(foregroundColor: MaterialStatePropertyAll(colors.error)),
            leadingIcon: const ReachMenuIcon(Icon(Icons.logout_rounded)),
            onPressed: onDisconnect,
            child: Text(disconnectLabel),
          ),
        ],
        builder: (context, controller, _) {
          void toggle() => controller.isOpen ? controller.close() : controller.open();
          const icon = Icon(Icons.tune_rounded, size: 16);
          final style = TextButton.styleFrom(
            foregroundColor: colors.onSurface,
            backgroundColor: controller.isOpen ? colors.onSurface.withOpacity(.09) : null,
            shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(7)),
          );
          return compact
              ? IconButton(tooltip: label, onPressed: toggle, icon: icon)
              : TextButton.icon(style: style, onPressed: toggle, icon: icon, label: Text(label));
        },
      ),
    );
  }
}

class ReachHostStatus extends StatefulWidget {
  const ReachHostStatus({super.key, required this.translateLabel, required this.readDevices,
      required this.onSessionStart, required this.onDisconnect, required this.home});

  final String Function(String) translateLabel;
  final Future<String> Function() readDevices;
  final Future<void> Function() onSessionStart;
  final Future<void> Function(List<int>) onDisconnect;
  final Widget home;

  @override
  State<ReachHostStatus> createState() => _ReachHostStatusState();
}

class _ReachHostStatusState extends State<ReachHostStatus> {
  Timer? _timer;
  List<_HostPeer> _devices = [];
  bool _expanded = false;
  int _missedReads = 0;

  @override
  void initState() {
    super.initState();
    _refresh();
  }

  Future<void> _refresh() async {
    try {
      final raw = await widget.readDevices();
      if (!mounted) return;
      if (raw.isEmpty) throw const FormatException('Missing session snapshot');
      final devices = (jsonDecode(raw) as List)
          .map((row) => _HostPeer(row['id'], row['name'], row['seconds'],
              List<int>.from(row['connections'] ?? const []), row['rtt_ms'] as int?)).toList();
      _missedReads = 0;
      if (_devices.isEmpty && devices.isEmpty) return;
      final started = _devices.isEmpty && devices.isNotEmpty;
      setState(() {
        _devices = devices;
        if (started || devices.isEmpty) _expanded = started;
      });
      if (started) await widget.onSessionStart();
    } on Exception {
      // Allow a transient IPC failure, but remove stale device data on service shutdown.
      if (mounted && ++_missedReads >= 2 && _devices.isNotEmpty) {
        setState(() {
          _devices = [];
          _expanded = false;
        });
      }
    } finally {
      if (mounted) _timer = Timer(Duration(seconds: _devices.isEmpty ? 2 : 1), _refresh);
    }
  }

  @override
  void dispose() {
    _timer?.cancel();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final tr = widget.translateLabel;
    final theme = Theme.of(context);
    final dark = theme.brightness == Brightness.dark;
    final secondary = dark ? Colors.white70 : const Color(0xff646b76);
    final signal = dark ? _mint : const Color(0xff00a98e);
    final danger = dark ? theme.colorScheme.error : const Color(0xffcf2626);
    final open = _devices.isNotEmpty && _expanded;
    return IndexedStack(index: open ? 1 : 0, sizing: StackFit.expand, children: [
        _SidebarSession(
          count: open ? 0 : _devices.length,
          expand: _expand,
          translateLabel: tr,
          child: widget.home,
        ),
        if (open) ColoredBox(
          color: dark ? theme.scaffoldBackgroundColor : const Color(0xfffaf9fa),
          child: SafeArea(child: Padding(
            padding: const EdgeInsets.fromLTRB(24, 16, 24, 8),
            child: Column(crossAxisAlignment: CrossAxisAlignment.stretch, children: [
              Expanded(child: Align(
                alignment: const Alignment(0, -.36),
                child: ConstrainedBox(
                  constraints: const BoxConstraints(maxWidth: 634),
                  child: SingleChildScrollView(child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start, children: [
                    Row(children: [
                      Icon(Icons.circle, size: 18, color: signal),
                      const SizedBox(width: 14),
                      Flexible(child: Text(tr('Remote assistance in progress'),
                          style: theme.textTheme.titleMedium?.copyWith(
                            fontSize: 23, height: 1.25, fontWeight: FontWeight.w600))),
                    ]),
                    const SizedBox(height: 26),
                    Text(_devices.length == 1
                        ? tr('{} is controlling this computer').replaceFirst('{}', _devices.first.label)
                        : tr('Connected devices: {}').replaceFirst('{}', '${_devices.length}'),
                        style: theme.textTheme.headlineSmall?.copyWith(
                            fontSize: 39, height: 1.2, fontWeight: FontWeight.w700)),
                    for (final device in _devices) ...[
                      const SizedBox(height: 24),
                      if (_devices.length > 1)
                        Padding(padding: const EdgeInsets.only(bottom: 4), child: Text(device.label)),
                      Container(
                        width: double.infinity,
                        decoration: BoxDecoration(
                          border: Border.all(color: dark ? theme.dividerColor : const Color(0xffbec2ca)),
                          borderRadius: BorderRadius.circular(7),
                        ),
                        padding: const EdgeInsets.symmetric(horizontal: 18, vertical: 20),
                        child: Wrap(alignment: WrapAlignment.spaceBetween, spacing: 14, runSpacing: 10, crossAxisAlignment: WrapCrossAlignment.center,
                          children: [
                            _LatencyLink(rtt: device.rtt, translateLabel: tr,
                                normal: signal, divider: secondary.withOpacity(.45)),
                            Wrap(spacing: 14, crossAxisAlignment: WrapCrossAlignment.center, children: [
                              Text(tr('Connection duration'), style: theme.textTheme.bodyLarge?.copyWith(
                                fontSize: 19, color: secondary, fontWeight: FontWeight.w600)),
                              Text(_elapsed(device.seconds), style: theme.textTheme.titleLarge?.copyWith(
                                fontSize: 32, height: 1.2, fontWeight: FontWeight.w600,
                                fontFeatures: const [FontFeature.tabularFigures()])),
                            ]),
                            OutlinedButton.icon(
                              style: OutlinedButton.styleFrom(foregroundColor: danger,
                                side: BorderSide(color: danger), minimumSize: const Size(0, 40),
                                padding: const EdgeInsets.symmetric(horizontal: 17, vertical: 6),
                                shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(6)),
                                tapTargetSize: MaterialTapTargetSize.shrinkWrap,
                                visualDensity: VisualDensity.standard,
                                textStyle: theme.textTheme.labelLarge?.copyWith(fontSize: 19, fontWeight: FontWeight.w600)),
                              icon: const Icon(Icons.link_off, size: 21),
                              label: Text(tr('Disconnect')),
                              onPressed: device.connections.isEmpty ? null :
                                  () => widget.onDisconnect(device.connections),
                            ),
                          ])),
                    ],
                  ])),
                ),
              )),
              Align(alignment: AlignmentDirectional.centerEnd, child: TextButton.icon(
                style: TextButton.styleFrom(foregroundColor: secondary,
                    textStyle: theme.textTheme.labelLarge?.copyWith(fontSize: 18, fontWeight: FontWeight.w600)),
                onPressed: () => setState(() => _expanded = false),
                icon: const Icon(Icons.expand_more), label: Text(tr('Collapse session view')))),
            ]),
          )),
        ),
    ]);
  }

  void _expand() => setState(() => _expanded = true);
}

class _SidebarSession extends InheritedWidget {
  const _SidebarSession({required this.count, required this.expand,
      required this.translateLabel, required super.child});
  final int count;
  final VoidCallback expand;
  final String Function(String) translateLabel;

  @override
  bool updateShouldNotify(_SidebarSession old) =>
      count != old.count || translateLabel != old.translateLabel || expand != old.expand;
}

class ReachHostSidebarCard extends StatelessWidget {
  const ReachHostSidebarCard({super.key});

  @override
  Widget build(BuildContext context) {
    final session = context.dependOnInheritedWidgetOfExactType<_SidebarSession>();
    if (session == null || session.count == 0) return const SizedBox.shrink();
    final title = session.translateLabel('This computer is being controlled');
    final detail = session.translateLabel('Connected devices: {}')
        .replaceFirst('{}', '${session.count}');
    final theme = Theme.of(context);
    return Padding(
      padding: const EdgeInsets.fromLTRB(6, 6, 6, 2),
      child: LayoutBuilder(builder: (context, constraints) {
        final compact = constraints.maxWidth < 100;
        final label = '$title. $detail';
        return Semantics(button: true, label: label, child: Tooltip(
          message: compact ? label : '',
          excludeFromSemantics: true,
          child: Material(
            color: theme.brightness == Brightness.dark
                ? const Color(0xff214a75) : const Color(0xff2364b6),
            borderRadius: BorderRadius.circular(8),
            clipBehavior: Clip.antiAlias,
            child: InkWell(onTap: session.expand, child: ExcludeSemantics(
              child: compact
                  ? const SizedBox(height: 46, child: Icon(Icons.connected_tv, color: Colors.white))
                  : Padding(padding: const EdgeInsets.fromLTRB(14, 12, 10, 14),
                      child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
                        Row(children: [
                          Expanded(child: Text(title, style: theme.textTheme.titleMedium?.copyWith(
                              color: Colors.white, fontWeight: FontWeight.w600))),
                          const Icon(Icons.open_in_full_rounded, size: 16, color: Colors.white),
                        ]),
                        const SizedBox(height: 7),
                        Text(detail, style: theme.textTheme.bodySmall?.copyWith(color: Colors.white)),
                      ])),
            )),
          ),
        ));
      }),
    );
  }
}

class _LatencyLink extends StatelessWidget {
  const _LatencyLink({required this.rtt, required this.translateLabel,
      required this.normal, required this.divider});

  final int? rtt;
  final String Function(String) translateLabel;
  final Color normal, divider;

  @override
  Widget build(BuildContext context) {
    final (key, color) = switch (rtt) {
      null => ('Measuring round-trip latency', Theme.of(context).disabledColor),
      < 80 => ('Round-trip latency {} ms · Low', normal),
      < 180 => ('Round-trip latency {} ms · Medium', const Color(0xffc68b00)),
      _ => ('Round-trip latency {} ms · High', Theme.of(context).colorScheme.error),
    };
    return Tooltip(
      message: translateLabel(key).replaceFirst('{}', '$rtt'),
      child: ExcludeSemantics(child: Row(mainAxisSize: MainAxisSize.min, children: [
        const Icon(Icons.desktop_windows_outlined, size: 36),
        Padding(padding: const EdgeInsets.symmetric(horizontal: 4),
          child: Row(mainAxisSize: MainAxisSize.min, children: [
            for (var i = 0; i < 7; i++)
              Padding(padding: const EdgeInsets.symmetric(horizontal: 1.5),
                child: DecoratedBox(decoration: BoxDecoration(shape: BoxShape.circle, color: color),
                  child: const SizedBox.square(dimension: 4))),
          ])),
        const Icon(Icons.desktop_windows_outlined, size: 36),
        const SizedBox(width: 22),
        SizedBox(height: 37, child: VerticalDivider(width: 1, color: divider)),
      ])),
    );
  }
}

class _HostPeer {
  const _HostPeer(this.id, this.name, this.seconds, this.connections, this.rtt);
  final String id, name;
  final int seconds;
  final List<int> connections;
  final int? rtt;
  String get label => name.isEmpty ? id : name;
}

String _elapsed(int seconds) {
  String digits(int n) => n.toString().padLeft(2, '0');
  return '${digits(seconds ~/ 3600)}:${digits(seconds ~/ 60 % 60)}:${digits(seconds % 60)}';
}
