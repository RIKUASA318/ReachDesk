// Compile the exact proof code included by the Windows client and host.
#[cfg(test)]
mod pairing {
    use ::sodiumoxide;
    include!("proof.rs");
}
