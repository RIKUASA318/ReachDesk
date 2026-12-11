"""Integrate ReachDesk patches, branding, and custom modules into the pinned upstream checkout."""
from pathlib import Path
from shutil import copyfile
import re
import subprocess
import sys

root = Path(sys.argv[1])
build = int(sys.argv[2])
source_dir = Path(__file__).resolve().parents[1]
branding = source_dir / "branding"
version = (source_dir / "VERSION").read_text(encoding="utf-8").strip()
if not re.fullmatch(r"(?:0|[1-9][0-9]*)\.(?:0|[1-9][0-9]*)\.(?:0|[1-9][0-9]*)", version):
    raise ValueError("Expected a three-part Reach release version")


def replace_once(rel_path: str, old: str, new: str) -> None:
    target = root / rel_path
    content = target.read_text(encoding="utf-8")
    if content.count(old) != 1:
        raise ValueError(f"Expected exactly one match in {rel_path}: {old!r}")
    target.write_text(content.replace(old, new), encoding="utf-8")


# 1. Apply the four strictly disjoint domain patches (zero file overlap).
for patch_name in (
    "rust-core.patch",
    "flutter-ui.patch",
    "i18n.patch",
    "msi.patch",
):
    subprocess.run(
        ["git", "apply", str(source_dir / "patches" / patch_name)],
        cwd=root,
        check=True,
    )

# 2. Inject dynamic ReachDesk release version and CI build number.
replace_once("src/core_main.rs", 'println!("REACH_VERSION");', f'println!("{version}");')
replace_once(
    "flutter/lib/desktop/pages/desktop_setting_page.dart",
    "SelectableText('REACH_VERSION')",
    f"SelectableText('{version}')",
)

pubspec = "flutter/pubspec.yaml"
upstream_versions = re.findall(
    r"(?m)^version: \d+\.\d+\.\d+\+\d+$",
    (root / pubspec).read_text(encoding="utf-8"),
)
if len(upstream_versions) != 1:
    raise ValueError("Expected one Flutter package version in the pinned upstream source")
replace_once(pubspec, upstream_versions[0], f"version: {version}+{build}")

# 3. Copy branding assets (runner, tray, Flutter assets, and MSI banners).
for target in (
    "flutter/windows/runner/resources/app_icon.ico",
    "flutter/assets/icon.ico",
    "res/icon.ico",
    "res/tray-icon.ico",
):
    copyfile(branding / "ReachLink.ico", root / target)
for target in ("flutter/assets/icon.png", "flutter/assets/logo.png"):
    copyfile(branding / "ReachLink.png", root / target)

msi_resources = root / "res/msi/Package/Resources"
msi_resources.mkdir(exist_ok=True)
for name in ("WixUIDialogBmp.bmp", "WixUIBannerBmp.bmp"):
    copyfile(branding / name, msi_resources / name)

# 4. Copy standalone ReachDesk Rust & Dart modules and unit tests.
MODULE_COPIES = (
    ("pairing/proof.rs", "src/reach_pairing_proof.rs"),
    ("session/pacing.rs", "src/reach_stream.rs"),
    ("session/reach_session.dart", "flutter/lib/common/widgets/reach_session.dart"),
    ("session/reach_session_test.dart", "flutter/test/reach_session_test.dart"),
    ("devices/reach_apps.rs", "src/reach_apps.rs"),
    ("devices/reach_device_ownership.dart", "flutter/lib/models/reach_device_ownership.dart"),
    ("devices/reach_device_directory.dart", "flutter/lib/models/reach_device_directory.dart"),
    ("devices/reach_device_toolbar.dart", "flutter/lib/desktop/widgets/reach_device_toolbar.dart"),
    ("devices/reach_quick_apps.dart", "flutter/lib/desktop/widgets/reach_quick_apps.dart"),
    ("devices/reach_device_ownership_test.dart", "flutter/test/reach_device_ownership_test.dart"),
    ("settings/reach_setting_icon.dart", "flutter/lib/common/widgets/reach_setting_icon.dart"),
    ("settings/reach_settings.dart", "flutter/lib/desktop/pages/reach_settings.dart"),
    (
        "settings/reach_keyboard_settings.dart",
        "flutter/lib/common/widgets/keyboard_shortcuts/reach_keyboard_settings.dart",
    ),
)
for src_rel, dst_rel in MODULE_COPIES:
    copyfile(source_dir / src_rel, root / dst_rel)
