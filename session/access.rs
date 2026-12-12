// Windows host authorization. Old pairing grants and upstream password
// preferences are deliberately not inputs to this policy.
use std::time::{Duration, Instant};
use std::sync::Mutex;

#[derive(Debug, PartialEq)]
pub enum Codes { Temporary, Custom, Either }
impl Codes {
    pub fn parse(value: &str) -> Self {
        match value {
            "use-permanent-password" => Self::Custom,
            "use-both-passwords" => Self::Either,
            _ => Self::Temporary,
        }
    }
}
fn period(value: &str) -> Option<Duration> {
    match value {
        "1" => Some(Duration::from_secs(3600)),
        "12" => Some(Duration::from_secs(43200)),
        "24" => Some(Duration::from_secs(86400)),
        _ => None,
    }
}
fn due(period: Option<Duration>, elapsed: Duration, finished: bool) -> bool {
    period.map_or(finished, |limit| elapsed >= limit)
}
static START: Mutex<Option<(Instant,Codes)>> = Mutex::new(None);

#[cfg(windows)]
pub fn codes() -> Codes {
    Codes::parse(&hbb_common::config::Config::get_option("yori-code-method"))
}
#[cfg(windows)]
pub fn refresh(finished: bool, explicit: bool) {
    use hbb_common::{config::Config,password_security};
    let mut state = START.lock().unwrap();
    let mode = codes();
    let interval = period(&Config::get_option("yori-code-hours"));
    if explicit || state.as_ref().map_or(true, |(at, old)| {
        old != &mode || due(interval, at.elapsed(), finished)
    }) {
        password_security::update_temporary_password();
        *state = Some((Instant::now(),mode));
    }
}
#[cfg(test)]
mod tests {
    use super::*;
    #[test] fn upgrade_requires_explicit_custom_opt_in() {
        for v in ["", "Y", "click", "paired", "unknown"] {
            assert_eq!(Codes::parse(v), Codes::Temporary);
        }
        assert_eq!(Codes::parse("use-permanent-password"), Codes::Custom);
        assert_eq!(Codes::parse("use-both-passwords"), Codes::Either);
    }
    #[test] fn rotate_after_session_by_default() {
        for key in ["","0","never","48"] {
            assert!(due(period(key),Duration::ZERO,true));
            assert!(!due(period(key),Duration::MAX,false));
        }
    }
    #[test] fn timed_codes_have_a_fixed_expiry() {
        for hours in [1,12,24] {
            let interval = period(&hours.to_string());
            assert!(!due(interval,Duration::from_secs(hours*3600-1),true));
            assert!(due(interval,Duration::from_secs(hours*3600),false));
        }
    }
}
