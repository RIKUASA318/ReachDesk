// Shared by the Windows client and host. The rendezvous-authenticated host key
// binds proofs to the peer the controller actually dialled.
use self::sodiumoxide::crypto::{hash::sha256, sign};

const DOMAIN: &[u8] = b"Reach Remote desktop pairing proof v1\0";

fn message(nonce: &[u8], host: &[u8], id: &str) -> Option<Vec<u8>> {
    if nonce.len() != 32 || host.len() != 32 || id.is_empty() || id.len() > 64
        || !id.bytes().all(|b| b.is_ascii_alphanumeric() || b == b'-' || b == b'_') {
        return None;
    }
    Some([DOMAIN, nonce, host, id.as_bytes()].concat())
}

pub fn create(nonce: &[u8], host: &[u8], id: &str, secret: &[u8]) -> Option<(Vec<u8>, Vec<u8>)> {
    let body = message(nonce, host, id)?;
    if secret.len() != sign::SECRETKEYBYTES { return None; }
    let mut hash = sha256::State::new();
    hash.update(b"Reach Remote per-host controller seed v1\0");
    hash.update(secret);
    hash.update(host);
    let seed = sign::Seed::from_slice(&hash.finalize().0)?;
    let (public, private) = sign::keypair_from_seed(&seed);
    Some((public.0.to_vec(), sign::sign_detached(&body, &private).to_bytes().to_vec()))
}

pub fn verify(nonce: &[u8], host: &[u8], id: &str, key: &[u8], signature: &[u8]) -> Option<String> {
    let body = message(nonce, host, id)?;
    let public = sign::PublicKey::from_slice(key)?;
    let signature = sign::Signature::from_bytes(signature).ok()?;
    if !sign::verify_detached(&signature, &body, &public) { return None; }
    Some(key.iter().map(|byte| format!("{byte:02x}")).collect())
}

#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn only_the_enrolled_key_can_answer_a_fresh_challenge_for_this_host_and_id() {
        sodiumoxide::init().unwrap();
        let host = [12; 32];
        let nonce = [9; 32];
        let (_, controller) = sign::gen_keypair();
        let (_, stranger) = sign::gen_keypair();
        let (key, sig) = create(&nonce, &host, "2468", &controller.0).unwrap();
        let enrolled = verify(&nonce, &host, "2468", &key, &sig).unwrap();
        assert_eq!(enrolled.len(), 64);
        let (next_key, next_sig) = create(&[10; 32], &host, "2468", &controller.0).unwrap();
        assert_eq!(verify(&[10; 32], &host, "2468", &next_key, &next_sig).unwrap(), enrolled);
        let (other_key, other_sig) = create(&nonce, &host, "2468", &stranger.0).unwrap();
        assert_ne!(verify(&nonce, &host, "2468", &other_key, &other_sig).unwrap(), enrolled);
        assert!(verify(&nonce, &host, "2468", &key, &other_sig).is_none());
        assert!(verify(&[10; 32], &host, "2468", &key, &sig).is_none());
        assert!(verify(&nonce, &[11; 32], "2468", &key, &sig).is_none());
        assert!(verify(&nonce, &host, "8642", &key, &sig).is_none());
        assert!(verify(&[], &host, "2468", &key, &sig).is_none());
        assert!(verify(&nonce, &host, "2468", &key, &[]).is_none());
    }
}
