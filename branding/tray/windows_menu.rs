use crate::client::translate;
use crate::platform::{wide_string, REACH_WINDOW_TITLE};
use hbb_common::{anyhow::Context, ResultType};
use std::{fs, process::Command, ptr::null_mut};
use tray_icon::menu::{Icon, IconMenuItem, Menu, MenuId, PredefinedMenuItem};
use winapi::um::winuser::*;

// Draw on the native popup, keeping Windows keyboard navigation, dismissal,
// accessibility labels and the original command IDs. The stock icon menu is
// still usable in high contrast or if the window subclass cannot be installed.
use tray_icon::menu::ContextMenu;
use winapi::{
    shared::{minwindef::{LPARAM, LRESULT, UINT, WPARAM}, windef::{HDC, HMENU, HWND, RECT}},
    um::{
        commctrl::{DefSubclassProc, RemoveWindowSubclass, SetWindowSubclass},
        shellscalingapi::{GetDpiForMonitor, MDT_EFFECTIVE_DPI},
        wingdi::*,
    },
};

const ROWS: [(&str, &str); 5] = [
    ("Show main window", "\u{E80F}"),
    ("Lock this computer", "\u{E72E}"),
    ("Help and feedback", "\u{E897}"),
    ("Check for updates", "\u{E72C}"),
    ("Quit", "\u{E7E8}"),
];

pub(super) fn style(hwnd: HWND, menu: &Menu) {
    // No borrowed Rust data crosses the callback boundary. The tray owns
    // the menu and its HWND for the lifetime of this subclass.
    unsafe {
        SetWindowSubclass(hwnd, Some(menu_proc), 1, menu.hpopupmenu() as usize);
    }
}

unsafe fn menu_dpi() -> i32 {
    let mut cursor = std::mem::zeroed();
    GetCursorPos(&mut cursor);
    let monitor = MonitorFromPoint(cursor, MONITOR_DEFAULTTONEAREST);
    let (mut x, mut y) = (96, 96);
    if GetDpiForMonitor(monitor, MDT_EFFECTIVE_DPI, &mut x, &mut y) == 0 {
        x.clamp(96, 768) as i32
    } else {
        96
    }
}

unsafe fn prepare_popup(menu: HMENU) {
    let mut hc: HIGHCONTRASTW = std::mem::zeroed();
    hc.cbSize = std::mem::size_of::<HIGHCONTRASTW>() as u32;
    SystemParametersInfoW(SPI_GETHIGHCONTRAST, hc.cbSize, &mut hc as *mut _ as _, 0);
    let custom = hc.dwFlags & HCF_HIGHCONTRASTON == 0;
    let dpi = menu_dpi() as usize;
    // Separators stay native. Updating the type before each measure also
    // refreshes cached row sizes after a move between monitors.
    let count = GetMenuItemCount(menu);
    for (index, pos) in [0, 1, 2, 4, 6].iter().copied().enumerate() {
        if pos >= count {
            break;
        }
        let mut info: MENUITEMINFOW = std::mem::zeroed();
        info.cbSize = std::mem::size_of::<MENUITEMINFOW>() as u32;
        info.fMask = MIIM_FTYPE | MIIM_DATA;
        info.fType = if custom { MFT_OWNERDRAW } else { MFT_STRING };
        info.dwItemData = (dpi << 8) | index;
        SetMenuItemInfoW(menu, pos as u32, 1, &info);
    }
}

unsafe extern "system" fn menu_proc(
    hwnd: HWND, msg: UINT, w: WPARAM, l: LPARAM, id: usize, popup: usize,
) -> LRESULT {
    match msg {
        WM_INITMENUPOPUP if w == popup => prepare_popup(popup as HMENU),
        WM_MEASUREITEM if w == 0 && l != 0 => {
            let item = &mut *(l as *mut MEASUREITEMSTRUCT);
            if item.CtlType == ODT_MENU && GetMenuState(popup as HMENU, item.itemID, MF_BYCOMMAND) != u32::MAX {
                let dpi = (item.itemData >> 8) as u32;
                item.itemWidth = 190 * dpi / 96;
                item.itemHeight = 42 * dpi / 96;
                return 1;
            }
        }
        WM_DRAWITEM if w == 0 && l != 0 => {
            let item = &*(l as *const DRAWITEMSTRUCT);
            if item.CtlType == ODT_MENU && item.hwndItem as usize == popup {
                if let Some(&(label, glyph)) = ROWS.get(item.itemData & 255) {
                    paint_row(item, label, glyph);
                    return 1;
                }
            }
        }
        WM_NCDESTROY => {
            RemoveWindowSubclass(hwnd, Some(menu_proc), id);
        }
        _ => {}
    }
    DefSubclassProc(hwnd, msg, w, l)
}

unsafe fn draw_label(dc: HDC, mut rect: RECT, text: &str, face: &str, size: i32, color: u32, align: UINT) {
    let mut font: LOGFONTW = std::mem::zeroed();
    font.lfHeight = -size;
    font.lfQuality = CLEARTYPE_QUALITY as u8;
    font.lfCharSet = DEFAULT_CHARSET as u8;
    for (dest, ch) in font.lfFaceName.iter_mut().zip(face.encode_utf16()) {
        *dest = ch;
    }
    let handle = CreateFontIndirectW(&font);
    let previous = SelectObject(dc, handle as _);
    SetTextColor(dc, color);
    let text = wide_string(text);
    DrawTextW(dc, text.as_ptr(), -1, &mut rect,
        align | DT_SINGLELINE | DT_VCENTER | DT_NOPREFIX | DT_END_ELLIPSIS);
    SelectObject(dc, previous);
    DeleteObject(handle as _);
}

unsafe fn paint_row(item: &DRAWITEMSTRUCT, label: &str, glyph: &str) {
    let dpi = (item.itemData >> 8) as i32;
    let px = |n: i32| (n * dpi + 48) / 96;
    let dc = item.hDC;
    let saved = SaveDC(dc);
    let selected = item.itemState & (ODS_SELECTED | ODS_HOTLIGHT) != 0;
    let r = item.rcItem;
    FillRect(dc, &r, GetSysColorBrush(COLOR_MENU));
    if selected {
        let brush = CreateSolidBrush(RGB(236, 232, 255));
        SelectObject(dc, brush as _);
        SelectObject(dc, GetStockObject(NULL_PEN as _) as _);
        RoundRect(dc, r.left + px(4), r.top + px(2), r.right - px(4),
            r.bottom - px(2), px(13), px(13));
        SelectObject(dc, GetStockObject(WHITE_BRUSH as _) as _);
        DeleteObject(brush as _);
    }
    SetBkMode(dc, TRANSPARENT as i32);
    let primary = RGB(91, 63, 209);
    let mut icon = r;
    icon.right = r.left + px(46);
    draw_label(dc, icon, glyph, "Segoe MDL2 Assets", px(18),
        if label == "Quit" { RGB(207, 52, 67) } else { primary }, DT_CENTER);
    let mut text = r;
    text.left += px(46);
    text.right -= px(10);
    draw_label(dc, text, &translate(label.into()), "Segoe UI", px(15),
        if selected { primary } else { GetSysColor(COLOR_MENUTEXT) }, DT_LEFT);
    RestoreDC(dc, saved);
}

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
    let open = item(0, ROWS[0].0)?;
    let actions = Actions {
        lock: item(1, ROWS[1].0)?,
        help: item(2, ROWS[2].0)?,
        update: item(3, ROWS[3].0)?,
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
        let exit = item(4, ROWS[4].0)?;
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
