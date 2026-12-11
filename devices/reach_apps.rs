// Host-owned HKLM catalog. Only opaque IDs and display names go over the session.
use std::path::Path;
use winreg::{enums::HKEY_LOCAL_MACHINE, RegKey};

const CATALOG: &str = r"SOFTWARE\ReachRemote\QuickApps";
const GRANTS: &str = r"SOFTWARE\ReachRemote\PairedControllers";

pub fn allowed_controller(fingerprint: &str, peer_id: &str) -> bool {
    RegKey::predef(HKEY_LOCAL_MACHINE).open_subkey(GRANTS).ok()
        .and_then(|key| key.get_value::<String, _>(fingerprint).ok())
        .as_deref() == Some(peer_id)
}

pub fn valid_id(id: &str) -> bool {
    id.len() == 32 && id.bytes().all(|b| b.is_ascii_digit() || (b'a'..=b'f').contains(&b))
}

/// Mirror the path checks enforced by QuickApps.cs so the advertised catalog stays aligned
/// with what ReachPairing.exe will actually launch.
fn is_allowed_executable(raw: &str) -> bool {
    let bytes = raw.as_bytes();
    if bytes.len() < 4 || !bytes[0].is_ascii_alphabetic() || bytes[1] != b':' || bytes[2] != b'\\' {
        return false;
    }
    if raw.contains('/') || raw[2..].contains(':') {
        return false;
    }
    let path = Path::new(raw);
    if !path.extension().and_then(|e| e.to_str()).is_some_and(|e| e.eq_ignore_ascii_case("exe")) {
        return false;
    }
    let Ok(meta) = std::fs::symlink_metadata(path) else { return false };
    if !meta.file_type().is_file() {
        return false;
    }
    let temp = std::env::temp_dir().to_string_lossy().to_ascii_lowercase();
    let temp_prefix = if temp.ends_with('\\') { temp } else { format!("{temp}\\") };
    !raw.to_ascii_lowercase().starts_with(&temp_prefix)
}

pub fn catalog() -> std::collections::BTreeMap<String, String> {
    let mut apps = std::collections::BTreeMap::new();
    let Ok(key) = RegKey::predef(HKEY_LOCAL_MACHINE).open_subkey(CATALOG) else { return apps };
    for (id, _) in key.enum_values().flatten().take(64) {
        if !valid_id(&id) { continue; }
        if let Ok(path) = key.get_value::<String, _>(&id) {
            if is_allowed_executable(&path) {
                if let Some(name) = Path::new(&path).file_stem().and_then(|s| s.to_str()) {
                    apps.insert(id, name.chars().take(80).collect());
                }
            }
        }
    }
    apps
}

pub fn open(id: &str) -> bool {
    use crate::platform;
    if !valid_id(id) || !catalog().contains_key(id) || platform::is_prelogin() || platform::is_locked() {
        return false;
    }
    let Ok(mut helper) = std::env::current_exe() else { return false };
    helper.set_file_name("ReachPairing.exe");
    let Some(exe) = helper.to_str() else { return false };
    let args = vec!["open-app", id];
    match platform::is_elevated(None) {
        Ok(false) => platform::run_exe_direct(exe, args, true).is_ok(),
        Ok(true) => platform::get_current_process_session_id().filter(|sid| *sid != 0)
            .is_some_and(|sid| platform::run_exe_in_session(exe, args, sid, true).is_ok()),
        Err(_) => false,
    }
}
