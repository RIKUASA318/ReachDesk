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
    final colors = Theme.of(context).colorScheme;
    return Row(mainAxisSize: MainAxisSize.min, children: [
      MenuAnchor(
        consumeOutsideTap: true,
        onOpen: onOpen,
        style: MenuStyle(shape: MaterialStatePropertyAll(RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(12)))),
        menuChildren: controls,
        builder: (context, controller, _) {
          void toggle() => controller.isOpen ? controller.close() : controller.open();
          const icon = Icon(Icons.tune_rounded, size: 17);
          return compact
              ? IconButton(tooltip: label, onPressed: toggle, icon: icon)
              : TextButton.icon(onPressed: toggle, icon: icon, label: Text(label));
        },
      ),
      VerticalDivider(width: 9, indent: 7, endIndent: 7, color: colors.outlineVariant),
      IconButton(
        tooltip: disconnectLabel,
        onPressed: onDisconnect,
        color: colors.error,
        icon: const Icon(Icons.link_off_rounded, size: 18),
      ),
    ]);
  }
}
