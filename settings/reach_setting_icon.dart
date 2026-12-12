import 'package:flutter/material.dart';
import 'package:flutter_svg/flutter_svg.dart';

enum ReachSettingIcon {
  startup('<rect x="2.5" y="3.5" width="19" height="14" rx="2.5"/>'
      '<path d="M12 13V7m-3 3 3-3 3 3m-3 7.5v3m-4 0h8"/>'),
  awake('<path d="M4 10h13v5a5 5 0 0 1-5 5H9a5 5 0 0 1-5-5z'
      'm13 1h1.5a2.5 2.5 0 0 1 0 5h-1.6M8 7c-2-2 2-2 0-4m5 4c-2-2 2-2 0-4"/>'),
  theme('<circle cx="12" cy="12" r="9"/>'
      '<path d="M12 3v18a9 9 0 0 0 0-18z" fill="currentColor" fill-opacity=".30"/>'),
  window('<rect x="2.5" y="4" width="19" height="16" rx="2.5"/>'
      '<path d="M3 9h18m-7 3 5 5m0-5-5 5"/>'),
  language('<path d="M2.5 6h12M8.5 3.5V6m3.5 0c-.7 4.5-3.7 8.4-8.5 11'
      'm2-8c1.1 2.7 3 5 5.5 6.7m2 4.3 4.2-11 4.3 11m-7-3.5h5.4"/>'),
  paired(
      '<rect x="2" y="4" width="14" height="11" rx="2"/><path d="M6 19h5m-2-4v4"/>'
      '<rect x="14" y="10" width="8" height="11" rx="2"/>'),
  assist(
      '<rect x="2.5" y="4" width="19" height="15" rx="2.5"/><path d="m8 8 7 3-3 1.3L10.5 16z"/>'),
  approval(
      '<path d="M12 2.5 20 6v6c0 4.5-4.2 7.8-8 9.5-3.8-1.7-8-5-8-9.5V6z"/><path d="m8.5 11.8 2.5 2.5 4.5-5"/>'),
  permissions(
      '<path d="M4 7h6m4 0h6M4 17h10m4 0h2"/><circle cx="12" cy="7" r="2.3"/><circle cx="16" cy="17" r="2.3"/>'),
  files(
      '<path d="M3 17V6a2 2 0 0 1 2-2h5l2.5 3H19a2 2 0 0 1 2 2v2M3 19h14m-3-3 3 3-3 3m7-8H7m3-3-3 3 3 3"/>'),
  lock(
      '<rect x="4.5" y="10" width="15" height="11" rx="2.5"/><path d="M8 10V7a4 4 0 0 1 8 0v3m-4 4v3"/>'),
  apps(
      '<rect x="3" y="3" width="7" height="7" rx="1.6"/><rect x="14" y="3" width="7" height="7" rx="1.6"/>'
      '<rect x="3" y="14" width="7" height="7" rx="1.6"/><path d="M14 17.5h7m-3.5-3.5v7"/>'),
  display(
      '<rect x="2.5" y="4" width="19" height="14" rx="2.5"/><path d="M12 18v3m-4 0h8M6 10V7h4m8 5v3h-4"/>'),
  quality(
      '<rect x="2.5" y="3.5" width="19" height="17" rx="2.5"/><circle cx="8" cy="8.5" r="1.6"/><path d="m4 18 5-5 3 3 4-6 5 6"/>'),
  gpu('<rect x="5" y="5" width="14" height="14" rx="2.5"/>'
      '<path d="M9 2v3m6-3v3M9 19v3m6-3v3M2 9h3m-3 6h3m14-6h3m-3 6h3"/><rect x="9" y="9" width="6" height="6" rx="1"/>'),
  cursor('<path d="M4 3l16 10-7 1-3 7L4 3z"/>'),
  verify('<rect x="2.5" y="5.5" width="19" height="13" rx="2.5"/>'
      '<path d="M7 11v2m5-2v2m5-2v2"/>'),
  restrictions(
      '<path d="M12 2.5 20 6v6c0 4.5-4.2 7.8-8 9.5-3.8-1.7-8-5-8-9.5V6zM8.5 12h7"/>'),
  timer('<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>'),
  restart('<path d="M4 10a8.4 8.4 0 1 1 2 8M3 4v6h6"/>'),
  camera(
      '<rect x="2" y="6" width="14" height="12" rx="2.5"/><path d="m16 10 6-3v10l-6-3"/>'),
  terminal(
      '<rect x="2" y="4" width="20" height="16" rx="2.5"/><path d="m6 9 3 3-3 3m6 0h5"/>'),
  network(
      '<rect x="7.5" y="2.5" width="9" height="7" rx="1.6"/><path d="M12 10v4M5 17v-3h14v3"/>'
      '<rect x="2" y="17" width="6" height="4" rx="1"/><rect x="16" y="17" width="6" height="4" rx="1"/>'),
  keyboard(
      '<rect x="2" y="5" width="20" height="14" rx="2.5"/><path d="M6 9h.5m3.5 0h.5m3.5 0h.5m3.5 0h.5M6 12h.5m3.5 0h.5m3.5 0h.5m3.5 0h.5m-10 4h7"/>'),
  shortcuts(
      '<rect x="2" y="4" width="20" height="16" rx="3"/><path d="m13 6-5 7h4l-1 5 6-8h-5z"/>'),
  localKeys(
      '<rect x="2.5" y="3.5" width="19" height="14" rx="2.5"/><path d="M8 21h8m-4-3.5V21m4-14v3H8m2.5-2.5L8 10l2.5 2.5"/>'),
  clipboard(
      '<rect x="5" y="5" width="14" height="16" rx="2"/><rect x="9" y="3" width="6" height="4" rx="1"/><path d="M9 12h6m-6 4h5"/>'),
  audio(
      '<path d="M3 9h4l5-4v14l-5-4H3zm13-.5a5 5 0 0 1 0 7m2.8-10a9 9 0 0 1 0 13"/>'),
  microphone(
      '<rect x="8.5" y="2" width="7" height="13" rx="3.5"/><path d="M5 10.5a7 7 0 0 0 14 0m-7 7V22m-4 0h8"/>'),
  version('<circle cx="12" cy="12" r="9"/><path d="M12 11v5m0-9v.4"/>'),
  update(
      '<path d="M20.3 9A8.5 8.5 0 1 0 20 16m.5-12v5h-5M12 16V8m-3 3 3-3 3 3"/>');

  const ReachSettingIcon(this.paths);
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
