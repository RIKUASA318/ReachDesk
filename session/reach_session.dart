import 'dart:async';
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
  const ReachHostStatus({super.key, required this.label, required this.readSeconds});

  final String label;
  final Future<int?> Function() readSeconds;

  @override
  State<ReachHostStatus> createState() => _ReachHostStatusState();
}

class _ReachHostStatusState extends State<ReachHostStatus> {
  Timer? _timer;
  int? _seconds;

  @override
  void initState() {
    super.initState();
    _refresh();
  }

  Future<void> _refresh() async {
    int? seconds;
    try {
      seconds = await widget.readSeconds();
    } on Exception {
      // The host service may be restarting or unavailable.
    }
    if (!mounted) return;
    if (seconds != _seconds) setState(() => _seconds = seconds);
    _timer = Timer(Duration(seconds: seconds == null ? 2 : 1), _refresh);
  }

  @override
  void dispose() {
    _timer?.cancel();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final seconds = _seconds;
    if (seconds == null) return const SizedBox.shrink();
    final theme = Theme.of(context);
    final color = _accent(context);
    String digits(int n) => n.toString().padLeft(2, '0');
    final elapsed = '${digits(seconds ~/ 3600)}:${digits(seconds ~/ 60 % 60)}:${digits(seconds % 60)}';
    return Container(
      padding: const EdgeInsets.symmetric(vertical: 10, horizontal: 20),
      color: color.withOpacity(.09),
      child: Row(children: [
        Icon(Icons.connected_tv, color: color, size: 19),
        const SizedBox(width: 10),
        Expanded(child: Text(widget.label, style: theme.textTheme.titleSmall)),
        Text(elapsed, style: theme.textTheme.titleMedium?.copyWith(
          fontFeatures: const [FontFeature.tabularFigures()],
        )),
      ]),
    );
  }
}
