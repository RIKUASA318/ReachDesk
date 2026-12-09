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

pub fn catalog() -> std::collections::BTreeMap<String, String> {
    let mut apps = std::collections::BTreeMap::new();
    let Ok(key) = RegKey::predef(HKEY_LOCAL_MACHINE).open_subkey(CATALOG) else { return apps };
    for (id, _) in key.enum_values().flatten().take(64) {
        if !valid_id(&id) { continue; }
        if let Ok(path) = key.get_value::<String, _>(&id) {
            let path = Path::new(&path);
            if path.is_file() {
                if let Some(name) = path.file_stem().and_then(|s| s.to_str()) {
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
