use crate::client::translate;
use crate::platform::{wide_string, REACH_WINDOW_TITLE};
use hbb_common::{anyhow::Context, ResultType};
use std::{fs, process::Command, ptr::null_mut};
use tray_icon::menu::{Icon, IconMenuItem, Menu, MenuId, PredefinedMenuItem};
use winapi::um::winuser::*;

pub(super) struct Actions {
    lock: IconMenuItem,
    help: IconMenuItem,
    update: IconMenuItem,
}

pub(super) fn populate(
    menu: &Menu,
    hide_exit: bool,
) -> ResultType<(IconMenuItem, Option<IconMenuItem>, Actions)> {
    let symbols = image::load_from_memory(include_bytes!("symbols.png"))?.into_rgba8();
    let color = unsafe { GetSysColor(COLOR_MENUTEXT) }.to_le_bytes();
    let item = |index: u32, label: &str| -> ResultType<IconMenuItem> {
        let size = symbols.height();
        let mut image = image::imageops::crop_imm(&symbols, size * index, 0, size, size).to_image();
        for pixel in image.pixels_mut() {
            pixel.0[..3].copy_from_slice(&color[..3]);
        }
        let icon = Icon::from_rgba(image.into_raw(), size, size)?;
        Ok(IconMenuItem::new(translate(label.into()), true, Some(icon), None))
    };
    let open = item(0, "Show main window")?;
    let actions = Actions {
        lock: item(1, "Lock this computer")?,
        help: item(2, "Help and feedback")?,
        update: item(3, "Check for updates")?,
    };
    menu.append_items(&[
        &open,
        &actions.lock,
        &actions.help,
        &PredefinedMenuItem::separator(),
        &actions.update,
    ])?;
    let exit = if hide_exit {
        None
    } else {
        let exit = item(4, "Quit")?;
        menu.append_items(&[&PredefinedMenuItem::separator(), &exit])?;
        Some(exit)
    };
    Ok((open, exit, actions))
}

fn message(text: &str, flags: u32) -> i32 {
    let text = wide_string(&translate(text.into()));
    let title = wide_string(REACH_WINDOW_TITLE);
    unsafe { MessageBoxW(null_mut(), text.as_ptr(), title.as_ptr(), flags | MB_SETFOREGROUND) }
}

pub(super) fn quit() -> bool {
    if message(
        "Quit YoriDesk and disconnect this computer?",
        MB_YESNO | MB_DEFBUTTON2 | MB_ICONQUESTION,
    ) != IDYES {
        return false;
    }
    if let Err(err) = stop_service() {
        hbb_common::log::warn!("Tray exit: {err}");
        message("Could not stop YoriDesk. The tray is still open.", MB_OK | MB_ICONWARNING);
        return false;
    }
    let class = wide_string(crate::platform::FLUTTER_RUNNER_WIN32_WINDOW_CLASS);
    let title = wide_string(REACH_WINDOW_TITLE);
    unsafe {
        let window = FindWindowW(class.as_ptr(), title.as_ptr());
        if !window.is_null() {
            PostMessageW(window, WM_CLOSE, 0, 0);
        }
    }
    true
}

// Stop only this run. Leave service registration, pairing and login startup intact.
fn stop_service() -> ResultType<()> {
    use std::time::{Duration, Instant};
    use windows_service::{
        service::{ServiceAccess, ServiceState},
        service_manager::{ServiceManager, ServiceManagerAccess},
        Error,
    };
    let manager = ServiceManager::local_computer(None::<&str>, ServiceManagerAccess::CONNECT)?;
    let name = crate::get_app_name();
    let query = match manager.open_service(&name, ServiceAccess::QUERY_STATUS) {
        Ok(service) => service,
        Err(Error::Winapi(e)) if e.raw_os_error() == Some(1060) => return Ok(()),
        Err(e) => return Err(e.into()),
    };
    match query.query_status()?.current_state {
        ServiceState::Stopped => return Ok(()),
        ServiceState::StopPending => (),
        _ => {
            match manager.open_service(&name, ServiceAccess::STOP).and_then(|svc| svc.stop()) {
                Ok(_) => (),
                Err(Error::Winapi(e)) if e.raw_os_error() == Some(1062) => return Ok(()),
                Err(Error::Winapi(e)) if e.raw_os_error() == Some(5) => {
                    let mut buf = [0u16; 260];
                    let n = unsafe {
                        winapi::um::sysinfoapi::GetSystemDirectoryW(buf.as_mut_ptr(), buf.len() as u32)
                    } as usize;
                    hbb_common::anyhow::ensure!(n > 0 && n < buf.len(), "Missing system directory");
                    let sc = std::path::PathBuf::from(String::from_utf16(&buf[..n])?).join("sc.exe");
                    hbb_common::anyhow::ensure!(
                        crate::platform::run_uac(&sc.to_string_lossy(), &format!("stop \"{}\"", name))?,
                        "Service stop was cancelled"
                    );
                }
                Err(e) => return Err(e.into()),
            }
        }
    }
    let deadline = Instant::now() + Duration::from_secs(10);
    while query.query_status()?.current_state != ServiceState::Stopped {
        hbb_common::anyhow::ensure!(Instant::now() < deadline, "Service did not stop");
        std::thread::sleep(Duration::from_millis(100));
    }
    Ok(())
}

impl Actions {
    pub(super) fn handle(&self, id: &MenuId) {
        if id == self.lock.id() {
            crate::platform::lock_screen();
        } else if id == self.help.id() {
            let url = wide_string("https://rikuasa318.github.io/YoriDesk/faq.html");
            let result = unsafe {
                winapi::um::shellapi::ShellExecuteW(null_mut(), std::ptr::null(), url.as_ptr(),
                    std::ptr::null(), std::ptr::null(), SW_SHOWNORMAL)
            };
            if result as isize <= 32 {
                message("Could not open help and feedback.", MB_OK | MB_ICONWARNING);
            }
        } else if id == self.update.id() {
            std::thread::spawn(|| {
                if let Err(err) = check_update() {
                    hbb_common::log::warn!("Tray update: {err}");
                    message("Could not start the update checker.", MB_OK | MB_ICONWARNING);
                }
            });
        }
    }
}

// Like the About page, run the updater from a temporary copy so the installer
// can replace the installed helper while the update dialog is open.
fn check_update() -> ResultType<()> {
    let executable = std::env::current_exe()?;
    let root = executable.parent().context("Missing application directory")?;
    let dir = std::env::temp_dir().join(format!("YoriCheck-{}", uuid::Uuid::new_v4()));
    fs::create_dir(&dir)?;
    let copy = dir.join("YoriUpdate.exe");
    let mut command = Command::new(&copy);
    command.arg("--root").arg(root);
    let lang = crate::common::get_local_option("lang");
    if !lang.is_empty() && lang != "default" {
        command.env("REACH_UI_LANGUAGE", lang);
    }
    let result = fs::copy(root.join("YoriUpdate.exe"), &copy)
        .and_then(|_| command.status());
    let _ = fs::remove_file(copy);
    let _ = fs::remove_dir(dir);
    result?;
    Ok(())
}
