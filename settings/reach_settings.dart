part of 'desktop_setting_page.dart';

const _settingsPadding = EdgeInsets.fromLTRB(4, 0, 4, 24);
const _awakeKey = 'allow-reach-idle-wakelock';
const _incomingKey = 'enable-reach-incoming';
const _pairedKey = 'enable-reach-paired-access';

class _SettingsCard extends StatelessWidget {
  final List<Widget> children;
  const _SettingsCard(this.children);

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Card(
      semanticContainer: false,
      color:
          theme.brightness == Brightness.light ? Colors.white : theme.cardColor,
      elevation: 0,
      margin: const EdgeInsets.only(bottom: 6),
      shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(5),
          side: BorderSide(color: theme.dividerColor)),
      child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch, children: children),
    );
  }
}

enum _GeneralIcon {
  startup('<rect x="2.5" y="3.5" width="19" height="14" rx="2.5"/>'
      '<path d="M12 13V7m-3 3 3-3 3 3m-3 7.5v3m-4 0h8"/>'),
  awake('<path d="M4 10h13v5a5 5 0 0 1-5 5H9a5 5 0 0 1-5-5z'
      'm13 1h1.5a2.5 2.5 0 0 1 0 5h-1.6M8 7c-2-2 2-2 0-4m5 4c-2-2 2-2 0-4"/>'),
  theme('<circle cx="12" cy="12" r="9"/>'
      '<path d="M12 3v18a9 9 0 0 0 0-18z" fill="currentColor" fill-opacity=".30"/>'),
  window('<rect x="2.5" y="4" width="19" height="16" rx="2.5"/>'
      '<path d="M3 9h18m-7 3 5 5m0-5-5 5"/>'),
  language('<path d="M2.5 6h12M8.5 3.5V6m3.5 0c-.7 4.5-3.7 8.4-8.5 11'
      'm2-8c1.1 2.7 3 5 5.5 6.7m2 4.3 4.2-11 4.3 11m-7-3.5h5.4"/>');

  const _GeneralIcon(this.paths);
  final String paths;

  Widget build(BuildContext context) => SvgPicture.string(
      '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" '
      'fill="none" stroke="currentColor" stroke-width="1.65" '
      'stroke-linecap="round" stroke-linejoin="round">$paths</svg>',
      width: 22,
      height: 22,
      theme: SvgTheme(
          currentColor:
              Theme.of(context).colorScheme.onSurface.withOpacity(.84)),
      excludeFromSemantics: true);
}

class _SettingRow extends StatelessWidget {
  final Widget leading;
  final String title;
  final String? detail;
  final Widget control;
  final Widget? body;
  _SettingRow(IconData icon, this.title, this.control, {this.detail, this.body})
      : leading = Icon(icon, size: 22);
  _SettingRow.general(_GeneralIcon icon, this.title, this.control,
      {this.detail})
      : leading = Builder(builder: icon.build),
        body = null;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final label = Row(children: [
      leading,
      const SizedBox(width: 16),
      Expanded(
          child:
              Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
        Text(translate(title), style: theme.textTheme.titleMedium),
        if (detail != null) ...[
          const SizedBox(height: 3),
          Text(translate(detail!), style: theme.textTheme.bodySmall),
        ],
      ])),
    ]);
    return _SettingsCard([
      ConstrainedBox(
          constraints: const BoxConstraints(minHeight: 68),
          child: Padding(
              padding: const EdgeInsets.symmetric(horizontal: 18, vertical: 12),
              child: LayoutBuilder(builder: (context, box) {
                if (box.maxWidth < 320 ||
                    MediaQuery.textScalerOf(context).scale(16) > 24) {
                  return Column(
                      crossAxisAlignment: CrossAxisAlignment.stretch,
                      children: [
                        label,
                        Align(alignment: Alignment.centerRight, child: control),
                      ]);
                }
                return Row(children: [
                  Expanded(child: label),
                  const SizedBox(width: 10),
                  ConstrainedBox(
                      constraints: BoxConstraints(maxWidth: box.maxWidth * .5),
                      child: control),
                ]);
              }))),
      if (body != null) ...[const Divider(height: 1), body!],
    ]);
  }
}

Widget _settingSwitch(String title, bool value, ValueChanged<bool>? change) =>
    Row(mainAxisSize: MainAxisSize.min, children: [
      ExcludeSemantics(child: Text(translate(value ? 'On' : 'Off'))),
      const SizedBox(width: 8),
      Semantics(
          container: true,
          label: translate(title),
          child: Switch.adaptive(value: value, onChanged: change)),
    ]);

Widget _settingChoice(String title, String current, Map<String, String> choices,
        ValueChanged<String>? change) =>
    Builder(builder: (context) {
      final theme = Theme.of(context);
      final accent = theme.colorScheme.primary;
      return Semantics(
          container: true,
          label: translate(title),
          child: PopupMenuButton<String>(
            enabled: change != null,
            tooltip: translate(title),
            position: PopupMenuPosition.under,
            shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(8),
                side: BorderSide(color: theme.dividerColor)),
            elevation: 3,
            onSelected: change,
            itemBuilder: (_) => [
              for (final e in choices.entries)
                PopupMenuItem(
                    value: e.key,
                    height: 34,
                    padding: const EdgeInsets.symmetric(horizontal: 5),
                    child: Semantics(
                        selected: e.key == current,
                        child: Container(
                            constraints: const BoxConstraints(minHeight: 30),
                            decoration: BoxDecoration(
                                borderRadius: BorderRadius.circular(4),
                                color:
                                    e.key == current ? theme.hoverColor : null),
                            child: Row(children: [
                              Container(
                                  width: 3,
                                  height: 17,
                                  decoration: BoxDecoration(
                                      color: e.key == current ? accent : null,
                                      borderRadius: BorderRadius.circular(2))),
                              const SizedBox(width: 8),
                              Flexible(child: Text(translate(e.value))),
                            ])))),
            ],
            child: Container(
                width: 144,
                padding:
                    const EdgeInsets.symmetric(horizontal: 10, vertical: 5),
                decoration: BoxDecoration(
                    border: Border.all(
                        color: theme.colorScheme.onSurface.withOpacity(.18)),
                    borderRadius: BorderRadius.circular(4)),
                child: Row(children: [
                  Expanded(
                      child: Text(translate(choices[current] ?? current),
                          style: change == null
                              ? TextStyle(color: theme.disabledColor)
                              : null)),
                  const SizedBox(width: 12),
                  const Icon(Icons.expand_more, size: 16),
                ])),
          ));
    });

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
    return (await Process.run(
            '${exe.path}/ReachUpdate.exe', ['--tray-startup', command]))
        .exitCode;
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
      if (mounted)
        setState(() {
          status = next;
          busy = false;
        });
    }
  }

  @override
  Widget build(BuildContext context) {
    const title = 'Start at sign-in';
    final ready = status == 0 || status == 1;
    return _SettingRow.general(
        _GeneralIcon.startup,
        title,
        _settingSwitch(title, status == 0,
            ready && !busy ? (on) => update(on ? 'on' : 'off') : null),
        detail: status == null || ready
            ? 'Start the tray when Windows users sign in.'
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
  final host = TextEditingController(), port = TextEditingController();
  final user = TextEditingController(), password = TextEditingController();
  bool ready = false, manual = false, busy = false, obscure = true;
  String scheme = 'http', feedback = '';
  static const protocols = {
    'http': 'HTTP',
    'https': 'HTTPS',
    'socks5': 'SOCKS5'
  };
  static const ports = {'http': 80, 'https': 443, 'socks5': 1080};

  @override
  void initState() {
    super.initState();
    load();
  }

  Future<void> load() async {
    try {
      final saved = await bind.mainGetSocks();
      if (!mounted) return;
      final raw = saved.isEmpty ? '' : saved.first;
      manual = raw.isNotEmpty;
      if (manual) {
        final uri = Uri.parse(raw.contains('://') ? raw : 'socks5://$raw');
        scheme = uri.scheme;
        host.text = uri.host;
        port.text = (uri.hasPort ? uri.port : ports[scheme] ?? '').toString();
        if (saved.length >= 3) {
          user.text = saved[1];
          password.text = saved[2];
        }
      } else {
        port.text = '80';
      }
    } catch (_) {
      feedback = 'Could not read proxy settings';
    }
    if (mounted) setState(() => ready = true);
  }

  @override
  void dispose() {
    for (final field in [host, port, user, password]) {
      field.dispose();
    }
    super.dispose();
  }

  String? get address {
    var value = host.text.trim();
    if (value.startsWith('[') && value.endsWith(']'))
      value = value.substring(1, value.length - 1);
    if (value.isEmpty || RegExp(r'[\s/?#@\\%]').hasMatch(value)) return null;
    if (value.contains(':') &&
        InternetAddress.tryParse(value)?.type != InternetAddressType.IPv6)
      return null;
    return value;
  }

  Future<void> submit({bool clear = false, bool test = false}) async {
    if (!mounted || busy) return;
    final server = address, number = int.tryParse(port.text);
    if (!clear &&
        (server == null ||
            number == null ||
            number < 1 ||
            number > 65535 ||
            !protocols.containsKey(scheme))) {
      setState(() => feedback = 'Check the address and port');
      return;
    }
    setState(() {
      busy = true;
      feedback = '';
    });
    try {
      if (test) {
        final socket = await Socket.connect(server!, number!,
            timeout: const Duration(seconds: 5));
        socket.destroy();
        feedback = 'Proxy port reachable';
      } else {
        final endpoint = clear
            ? ''
            : '$scheme://${server!.contains(':') ? '[$server]' : server}:$number';
        final name = clear ? '' : user.text;
        final secret = clear ? '' : password.text;
        await bind.mainSetSocks(
            proxy: endpoint, username: name, password: secret);
        final saved = await bind.mainGetSocks();
        final ok = clear
            ? saved.isEmpty || saved.first.isEmpty
            : saved.length >= 3 &&
                saved[0] == endpoint &&
                saved[1] == name &&
                saved[2] == secret;
        if (ok && clear) {
          manual = false;
          user.clear();
          password.clear();
        }
        feedback = ok ? (clear ? '' : 'Applied') : 'Failed';
      }
    } catch (_) {
      feedback = test ? 'Proxy port unreachable' : 'Failed';
    } finally {
      if (mounted) setState(() => busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final editable = ready && !busy && !isOptionFixed('proxy-url');
    final canSubmit = editable &&
        address != null &&
        (int.tryParse(port.text) ?? 0) > 0 &&
        (int.tryParse(port.text) ?? 65536) <= 65535 &&
        protocols.containsKey(scheme);
    Widget formRow(String? title, Widget input) =>
        LayoutBuilder(builder: (context, box) {
          final label = title == null ? null : Text(translate(title));
          if (box.maxWidth < 260 ||
              MediaQuery.textScalerOf(context).scale(16) > 24) {
            if (label == null) return input;
            return Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [label, const SizedBox(height: 5), input]);
          }
          return Row(children: [
            SizedBox(width: 94, child: label),
            Expanded(child: input)
          ]);
        });
    Widget field(String title, TextEditingController controller,
            {bool secret = false, String? hint}) =>
        formRow(
            title,
            Semantics(
                label: translate(title),
                child: TextField(
                    controller: controller,
                    enabled: editable,
                    obscureText: secret && obscure,
                    onChanged: (_) => setState(() => feedback = ''),
                    keyboardType: controller == port
                        ? TextInputType.number
                        : TextInputType.text,
                    decoration: InputDecoration(
                        isDense: true,
                        hintText: hint == null ? null : translate(hint),
                        border: const OutlineInputBorder(),
                        suffixIcon: secret
                            ? IconButton(
                                tooltip: translate(obscure
                                    ? 'Show password'
                                    : 'Hide password'),
                                icon: Icon(
                                    obscure
                                        ? Icons.visibility_off_outlined
                                        : Icons.visibility_outlined,
                                    size: 18),
                                onPressed: () =>
                                    setState(() => obscure = !obscure))
                            : null))));
    return _SettingRow(
        Icons.lan_outlined,
        'Proxy settings',
        _settingChoice(
            'Proxy',
            manual ? 'manual' : 'none',
            const {'none': 'No proxy', 'manual': 'Manual proxy'},
            editable
                ? (mode) {
                    if (manual == (mode == 'manual')) return;
                    if (mode == 'manual') {
                      setState(() {
                        manual = true;
                        feedback = '';
                      });
                    } else {
                      widget.authorize(() => submit(clear: true));
                    }
                  }
                : null),
        body: manual
            ? Padding(
                padding:
                    const EdgeInsets.symmetric(horizontal: 24, vertical: 18),
                child: Align(
                    alignment: Alignment.centerLeft,
                    child: ConstrainedBox(
                        constraints: const BoxConstraints(maxWidth: 350),
                        child: Column(
                            crossAxisAlignment: CrossAxisAlignment.stretch,
                            children: [
                              formRow(
                                  'Protocol',
                                  _settingChoice(
                                      'Protocol',
                                      scheme,
                                      protocols,
                                      editable
                                          ? (value) => setState(() {
                                                if (port.text ==
                                                    ports[scheme]?.toString())
                                                  port.text =
                                                      ports[value].toString();
                                                scheme = value;
                                                feedback = '';
                                              })
                                          : null)),
                              const SizedBox(height: 14),
                              field('Proxy address', host),
                              const SizedBox(height: 12),
                              field('Port', port),
                              const SizedBox(height: 12),
                              field('Username', user, hint: 'Optional'),
                              const SizedBox(height: 12),
                              field('Password', password,
                                  secret: true, hint: 'Optional'),
                              const SizedBox(height: 14),
                              formRow(
                                  null,
                                  Wrap(spacing: 8, runSpacing: 4, children: [
                                    OutlinedButton(
                                        onPressed: canSubmit
                                            ? () => submit(test: true)
                                            : null,
                                        child: Text(translate('Test port'))),
                                    ElevatedButton(
                                        onPressed: canSubmit
                                            ? () =>
                                                widget.authorize(() => submit())
                                            : null,
                                        child: Text(translate('Apply'))),
                                  ])),
                              if (feedback.isNotEmpty)
                                formRow(null, Text(translate(feedback))),
                            ]))))
            : feedback.isEmpty
                ? null
                : Padding(
                    padding: const EdgeInsets.all(12),
                    child: Text(translate(feedback))));
  }
}
