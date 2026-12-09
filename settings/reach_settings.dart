part of 'desktop_setting_page.dart';

const _settingsPadding = EdgeInsets.fromLTRB(4, 0, 4, 24);
const _awakeKey = 'allow-reach-idle-wakelock';
const _incomingKey = 'enable-reach-incoming';

class _SettingRow extends StatelessWidget {
  final IconData icon;
  final String title;
  final String? detail;
  final Widget control;
  const _SettingRow(this.icon, this.title, this.control, {this.detail});

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final label = Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
      Text(translate(title), style: theme.textTheme.titleMedium),
      if (detail != null) ...[
        const SizedBox(height: 4),
        Text(translate(detail!), style: theme.textTheme.bodySmall),
      ],
    ]);
    return Card(
      semanticContainer: false,
      color: theme.brightness == Brightness.light ? Colors.white : theme.cardColor,
      elevation: 0,
      margin: const EdgeInsets.only(bottom: 7),
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(8),
          side: BorderSide(color: theme.dividerColor.withOpacity(.25))),
      child: Padding(padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
        child: LayoutBuilder(builder: (context, box) {
          final heading = Row(children: [
            Icon(icon, size: 21), const SizedBox(width: 14), Expanded(child: label),
          ]);
          if (box.maxWidth < 360 || MediaQuery.textScalerOf(context).scale(16) > 24) {
            return Column(crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [heading, Align(alignment: Alignment.centerRight, child: control)]);
          }
          return Row(children: [Expanded(child: heading), const SizedBox(width: 12),
            Flexible(fit: FlexFit.loose, child: Align(
                alignment: Alignment.centerRight, widthFactor: 1, child: control))]);
        }),
      ),
    );
  }
}

Widget _settingSwitch(String title, bool value, ValueChanged<bool>? change) =>
    Row(mainAxisSize: MainAxisSize.min, children: [
      ExcludeSemantics(child: Text(translate(value ? 'On' : 'Off'))),
      const SizedBox(width: 6),
      Semantics(container: true, label: translate(title), child: Switch(value: value, onChanged: change)),
    ]);

Widget _settingChoice(String title, String current, Map<String, String> choices,
    ValueChanged<String>? change) => Semantics(container: true, label: translate(title), child:
  PopupMenuButton<String>(
    enabled: change != null,
    tooltip: translate(title),
    initialValue: current,
    position: PopupMenuPosition.under,
    onSelected: change,
    itemBuilder: (_) => [
      for (final e in choices.entries)
        CheckedPopupMenuItem(value: e.key, checked: e.key == current,
            child: Text(translate(e.value))),
    ],
    child: Padding(padding: const EdgeInsets.symmetric(vertical: 10, horizontal: 6),
      child: Row(mainAxisSize: MainAxisSize.min, children: [
        Flexible(child: Text(translate(choices[current] ?? current))),
        const SizedBox(width: 4), const Icon(Icons.expand_more, size: 18),
      ])),
  ));

class _StartupRow extends StatefulWidget {
  const _StartupRow();
  @override
  State<_StartupRow> createState() => _StartupRowState();
}

class _StartupRowState extends State<_StartupRow> with WidgetsBindingObserver {
  int? status;
  bool busy = false;
  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);
    update('read');
  }
  @override
  void dispose() {
    WidgetsBinding.instance.removeObserver(this);
    super.dispose();
  }
  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    if (state == AppLifecycleState.resumed) update('read');
  }

  Future<int> run(String command) async {
    final exe = File(Platform.resolvedExecutable).parent;
    return (await Process.run('${exe.path}/ReachUpdate.exe', ['--tray-startup', command])).exitCode;
  }

  Future<void> update(String command) async {
    if (busy) return;
    setState(() => busy = true);
    int next = 3;
    try {
      next = await run(command);
      if (command != 'read' && next != (command == 'on' ? 0 : 1)) {
        if (mounted) showToast(translate('Startup setting was not changed.'));
        next = await run('read');
      }
    } on ProcessException catch (e) {
      debugPrint('ReachDesk startup: $e');
    } finally {
      if (mounted) setState(() { status = next; busy = false; });
    }
  }

  @override
  Widget build(BuildContext context) {
    const title = 'Start at sign-in';
    final ready = status == 0 || status == 1;
    return _SettingRow(Icons.power_settings_new, title,
        _settingSwitch(title, status == 0,
            ready && !busy ? (on) => update(on ? 'on' : 'off') : null),
        detail: status == null || ready ? 'Start the tray when Windows users sign in.'
            : 'The Windows startup entry is unavailable.');
  }
}

class _ProxyRow extends StatefulWidget {
  final void Function(VoidCallback) authorize;
  const _ProxyRow(this.authorize);
  @override
  State<_ProxyRow> createState() => _ProxyRowState();
}

class _ProxyRowState extends State<_ProxyRow> {
  bool? manual;
  bool busy = false;
  @override
  void initState() { super.initState(); refresh(); }

  Future<void> refresh() async {
    final values = await bind.mainGetSocks();
    if (mounted) setState(() => manual = values.isNotEmpty && values.first.isNotEmpty);
  }

  Future<void> change(String mode) async {
    if (busy || !mounted) return;
    setState(() => busy = true);
    try {
      if (mode == 'manual') {
        await changeSocks5Proxy();
      } else {
        await bind.mainSetSocks(proxy: '', username: '', password: '');
      }
      await refresh();
      if (mode == 'none' && manual == true && mounted) showToast(translate('Failed'));
    } finally {
      if (mounted) setState(() => busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    const title = 'Proxy';
    return _SettingRow(Icons.lan_outlined, title,
      _settingChoice(title, manual == true ? 'manual' : 'none',
        const {'none': 'No proxy', 'manual': 'Manual proxy'},
        busy || manual == null || isOptionFixed('proxy-url') ? null :
            (mode) => widget.authorize(() => change(mode))));
  }
}
