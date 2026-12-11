// Offline Sigstore v0.3 bundle verifier for ReachDesk updates.
// Verifies: (1) manifest SHA-256 digest, (2) Rekor Signed Entry Timestamp (SET) against
// the pinned Rekor public key and hashedrekord body, (3) Fulcio X.509 certificate chain
// at the Rekor-attested integratedTime against the pinned Sigstore Fulcio Root CA,
// (4) Fulcio SAN URI & OIDC Issuer extensions, and (5) leaf ECDSA P-256 signature.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

internal static class SigstoreVerifier {
    // Pinned Sigstore Fulcio CA chain (valid 2021-10-07 .. 2031-10-05) from sigstore/root-signing.
    const string FulcioIntermediateBase64 =
        "MIICGjCCAaGgAwIBAgIUALnViVfnU0brJasmRkHrn/UnfaQwCgYIKoZIzj0EAwMwKjEVMBMGA1UEChMMc2lnc3RvcmUuZGV2" +
        "MREwDwYDVQQDEwhzaWdzdG9yZTAeFw0yMjA0MTMyMDA2MTVaFw0zMTEwMDUxMzU2NThaMDcxFTATBgNVBAoTDHNpZ3N0b3Jl" +
        "LmRldjEeMBwGA1UEAxMVc2lnc3RvcmUtaW50ZXJtZWRpYXRlMHYwEAYHKoZIzj0CAQYFK4EEACIDYgAE8RVS/ysH+NOvuDZy" +
        "PIZtilgUF9NlarYpAd9HP1vBBH1U5CV77LSS7s0ZiH4nE7Hv7ptS6LvvR/STk798LVgMzLlJ4HeIfF3tHSaexLcYpSASr1kS" +
        "0N/RgBJz/9jWCiXno3sweTAOBgNVHQ8BAf8EBAMCAQYwEwYDVR0lBAwwCgYIKwYBBQUHAwMwEgYDVR0TAQH/BAgwBgEB/wIB" +
        "ADAdBgNVHQ4EFgQU39Ppz1YkEZb5qNjpKFWixi4YZD8wHwYDVR0jBBgwFoAUWMAeX5FFpWapesyQoZMi0CrFxfowCgYIKoZI" +
        "zj0EAwMDZwAwZAIwPCsQK4DYiZYDPIaDi5HFKnfxXx6ASSVmERfsynYBiX2X6SJRnZU84/9DZdnFvvxmAjBOt6QpBlc4J/0D" +
        "xvkTCqpclvziL6BCCPnjdlIB3Pu3BxsPmygUY7Ii2zbdCdliiow=";

    const string FulcioRootBase64 =
        "MIIB9zCCAXygAwIBAgIUALZNAPFdxHPwjeDloDwyYChAO/4wCgYIKoZIzj0EAwMwKjEVMBMGA1UEChMMc2lnc3RvcmUuZGV2" +
        "MREwDwYDVQQDEwhzaWdzdG9yZTAeFw0yMTEwMDcxMzU2NTlaFw0zMTEwMDUxMzU2NThaMCoxFTATBgNVBAoTDHNpZ3N0b3Jl" +
        "LmRldjERMA8GA1UEAxMIc2lnc3RvcmUwdjAQBgcqhkjOPQIBBgUrgQQAIgNiAAT7XeFT4rb3PQGwS4IajtLk3/OlnpgangaB" +
        "clYpsYBr5i+4ynB07ceb3LP0OIOZdxexX69c5iVuyJRQ+Hz05yi+UF3uBWAlHpiS5sh0+H2GHE7SXrk1EC5m1Tr19L9gg92j" +
        "YzBhMA4GA1UdDwEB/wQEAwIBBjAPBgNVHRMBAf8EBTADAQH/MB0GA1UdDgQWBBRYwB5fkUWlZql6zJChkyLQKsXF+jAfBgNV" +
        "HSMEGDAWgBRYwB5fkUWlZql6zJChkyLQKsXF+jAKBggqhkjOPQQDAwNpADBmAjEAj1nHeXZp+13NWBNa+EDsDP8G1WWg1tCM" +
        "WP/WHPqpaVo0jhsweNFZgSs0eE7wYI4qAjEA2WB9ot98sIkoF3vZYdd3/VtWB5b9TNMea7Ix/stJ5TfcLLeABLE4BNJOsQ4v" +
        "nBHJ";

    // Pinned Rekor v1 transparency log ECDSA P-256 public key (SPKI DER) and its SHA-256 log ID.
    const string RekorPublicKeySpkiBase64 =
        "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAE2G2Y+2tabdTV5BcGiBIx0a9fAFwrkBbmLSGtks4L3qX6yYY0zufBnhC8Ur/iy55GhWP/9A/bY2LhC30M9+RYtw==";
    const string RekorLogIdBase64 = "wNI9atQGlz+VWfO6LRygH4QUfY/8W4RFwiT5i5WRgB0=";
    const string RekorLogIdHex = "c0d23d6ad406973f9559f3ba2d1ca01f84147d8ffc5b8445c224f98b9591801d";

    const string OidEcPublicKey = "1.2.840.10045.2.1";
    static readonly byte[] OidPrime256v1Der = new byte[] { 0x06, 0x08, 0x2a, 0x86, 0x48, 0xce, 0x3d, 0x03, 0x01, 0x07 };
    const string OidCodeSigning = "1.3.6.1.5.5.7.3.3";
    const string OidSan = "2.5.29.17";
    const string OidFulcioIssuerV1 = "1.3.6.1.4.1.57264.1.1";
    const string OidFulcioIssuerV2 = "1.3.6.1.4.1.57264.1.8";

    internal static bool Verify(byte[] manifestBytes, string bundleJson, string expectedIdentity, string expectedIssuer) {
        string ignored;
        return Verify(manifestBytes, bundleJson, expectedIdentity, expectedIssuer, out ignored);
    }

    internal static bool Verify(byte[] manifestBytes, string bundleJson, string expectedIdentity, string expectedIssuer, out string reason) {
        reason = "ok";
        if (manifestBytes == null || String.IsNullOrEmpty(bundleJson) ||
            String.IsNullOrEmpty(expectedIdentity) || String.IsNullOrEmpty(expectedIssuer)) { reason = "invalid-args"; return false; }

        try {
            var serializer = new JavaScriptSerializer { MaxJsonLength = 2 * 1024 * 1024 };
            var root = serializer.DeserializeObject(bundleJson) as Dictionary<string, object>;
            if (root == null) { reason = "json-parse"; return false; }

            var mediaType = GetString(root, "mediaType");
            if (mediaType == null || !mediaType.StartsWith("application/vnd.dev.sigstore.bundle", StringComparison.Ordinal)) { reason = "media-type"; return false; }

            // 1. Verify manifest SHA-256 digest matches bundle messageDigest.
            var msgSigObj = GetDict(root, "messageSignature");
            var digestObj = GetDict(msgSigObj, "messageDigest");
            if (GetString(digestObj, "algorithm") != "SHA2_256") { reason = "digest-alg"; return false; }
            var expectedDigestB64 = GetString(digestObj, "digest");
            var msgSigB64 = GetString(msgSigObj, "signature");
            if (String.IsNullOrEmpty(expectedDigestB64) || String.IsNullOrEmpty(msgSigB64)) { reason = "missing-sig"; return false; }

            byte[] manifestHash;
            using (var sha = SHA256.Create()) manifestHash = sha.ComputeHash(manifestBytes);
            if (!ByteEquals(manifestHash, Convert.FromBase64String(expectedDigestB64))) { reason = "digest-mismatch(len=" + manifestBytes.Length + ")"; return false; }
            string manifestHashHex = ToLowerHex(manifestHash);

            // 2. Extract leaf certificate DER bytes.
            var vm = GetDict(root, "verificationMaterial");
            var certObj = GetDict(vm, "certificate");
            var certB64 = GetString(certObj, "rawBytes");
            if (String.IsNullOrEmpty(certB64)) { reason = "missing-cert"; return false; }
            byte[] leafDer = Convert.FromBase64String(certB64);

            // 3. Verify Rekor transparency log SET and binding to this leaf cert + signature + digest.
            long integratedTime;
            if (!VerifyRekorEntry(vm, serializer, leafDer, msgSigB64, manifestHashHex, out integratedTime)) { reason = "rekor-verify"; return false; }

            // 4. Verify Fulcio X.509 certificate chain at Rekor's integratedTime and OIDC identity extensions.
            DateTime integratedUtc = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(integratedTime);
            byte[] leafEcPoint;
            using (var leafCert = new X509Certificate2(leafDer)) {
                if (integratedUtc < leafCert.NotBefore.ToUniversalTime() || integratedUtc > leafCert.NotAfter.ToUniversalTime()) { reason = "cert-time"; return false; }
                if (!VerifyFulcioChain(leafCert, integratedUtc)) { reason = "fulcio-chain"; return false; }
                if (!VerifyLeafExtensions(leafCert, expectedIdentity, expectedIssuer)) { reason = "leaf-extensions"; return false; }
                leafEcPoint = ExtractP256PointFromCert(leafCert);
                if (leafEcPoint == null) { reason = "leaf-pubkey"; return false; }
            }

            // 5. Verify ECDSA P-256 signature over the manifest bytes using the leaf certificate's public key.
            byte[] msgSigDer = Convert.FromBase64String(msgSigB64);
            if (!VerifyEcdsaP256Sha256(leafEcPoint, manifestBytes, msgSigDer)) { reason = "leaf-sig"; return false; }
            return true;
        } catch (Exception ex) {
            reason = "exception:" + ex.GetType().Name + ":" + ex.Message;
            return false;
        }
    }

    static bool VerifyRekorEntry(Dictionary<string, object> vm, JavaScriptSerializer serializer,
                                 byte[] leafDer, string msgSigB64, string manifestHashHex, out long integratedTime) {
        integratedTime = 0;
        object entriesObj;
        if (vm == null || !vm.TryGetValue("tlogEntries", out entriesObj)) return false;
        var entries = entriesObj as IEnumerable;
        if (entries == null) return false;

        byte[] rekorSpki = Convert.FromBase64String(RekorPublicKeySpkiBase64);
        if (rekorSpki.Length != 91 || rekorSpki[26] != 0x04) return false;
        byte[] rekorPoint = new byte[65];
        Buffer.BlockCopy(rekorSpki, 26, rekorPoint, 0, 65);

        foreach (var item in entries) {
            var entry = item as Dictionary<string, object>;
            if (entry == null) continue;
            var logIdObj = GetDict(entry, "logId");
            if (GetString(logIdObj, "keyId") != RekorLogIdBase64) continue;

            long logIndex, entryTime;
            if (!TryGetInt64(entry, "logIndex", out logIndex) || !TryGetInt64(entry, "integratedTime", out entryTime)) continue;
            if (logIndex < 0 || entryTime <= 0) continue;

            var bodyB64 = GetString(entry, "canonicalizedBody");
            if (String.IsNullOrEmpty(bodyB64) || !Regex.IsMatch(bodyB64, @"\A[A-Za-z0-9+/]+={0,2}\z")) continue;

            var promise = GetDict(entry, "inclusionPromise");
            var setB64 = GetString(promise, "signedEntryTimestamp");
            if (String.IsNullOrEmpty(setB64)) continue;

            // Verify Rekor SET over RFC-8785 canonical JSON payload.
            string setPayload = "{\"body\":\"" + bodyB64 + "\",\"integratedTime\":" +
                entryTime.ToString(CultureInfo.InvariantCulture) + ",\"logID\":\"" + RekorLogIdHex +
                "\",\"logIndex\":" + logIndex.ToString(CultureInfo.InvariantCulture) + "}";
            byte[] setPayloadBytes = Encoding.UTF8.GetBytes(setPayload);
            byte[] setSigDer = Convert.FromBase64String(setB64);
            if (!VerifyEcdsaP256Sha256(rekorPoint, setPayloadBytes, setSigDer)) continue;

            // Verify canonicalizedBody binds this exact leaf cert, signature, and SHA-256 hash.
            string bodyJson = Encoding.UTF8.GetString(Convert.FromBase64String(bodyB64));
            var body = serializer.DeserializeObject(bodyJson) as Dictionary<string, object>;
            if (GetString(body, "kind") != "hashedrekord") continue;
            var spec = GetDict(body, "spec");
            var dataHash = GetDict(GetDict(spec, "data"), "hash");
            if (GetString(dataHash, "algorithm") != "sha256" || GetString(dataHash, "value") != manifestHashHex) continue;
            var sigObj = GetDict(spec, "signature");
            if (GetString(sigObj, "content") != msgSigB64) continue;
            var pubKeyB64 = GetString(GetDict(sigObj, "publicKey"), "content");
            if (String.IsNullOrEmpty(pubKeyB64)) continue;

            string certPem = Encoding.UTF8.GetString(Convert.FromBase64String(pubKeyB64));
            byte[] bodyCertDer = DecodePemCertificate(certPem);
            if (bodyCertDer == null || !ByteEquals(bodyCertDer, leafDer)) continue;

            integratedTime = entryTime;
            return true;
        }
        return false;
    }

    static bool VerifyFulcioChain(X509Certificate2 leafCert, DateTime integratedUtc) {
        byte[] interDer = Convert.FromBase64String(FulcioIntermediateBase64);
        byte[] rootDer = Convert.FromBase64String(FulcioRootBase64);
        using (var interCert = new X509Certificate2(interDer))
        using (var rootCert = new X509Certificate2(rootDer))
        using (var chain = new X509Chain()) {
            chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
            chain.ChainPolicy.VerificationTime = integratedUtc.ToLocalTime();
            chain.ChainPolicy.VerificationFlags = X509VerificationFlags.AllowUnknownCertificateAuthority;
            chain.ChainPolicy.ExtraStore.Add(interCert);
            chain.ChainPolicy.ExtraStore.Add(rootCert);

            if (!chain.Build(leafCert)) return false;
            if (chain.ChainElements.Count != 3) return false;
            if (!ByteEquals(chain.ChainElements[1].Certificate.RawData, interDer)) return false;
            if (!ByteEquals(chain.ChainElements[2].Certificate.RawData, rootDer)) return false;

            foreach (var status in chain.ChainStatus) {
                if (status.Status != X509ChainStatusFlags.NoError &&
                    status.Status != X509ChainStatusFlags.UntrustedRoot) return false;
            }
            return true;
        }
    }

    static bool VerifyLeafExtensions(X509Certificate2 cert, string expectedIdentity, string expectedIssuer) {
        bool hasDigitalSig = false;
        bool hasCodeSigning = false;
        bool hasMatchingSan = false;
        bool hasMatchingIssuer = false;

        foreach (X509Extension ext in cert.Extensions) {
            string oid = ext.Oid == null ? null : ext.Oid.Value;
            if (oid == "2.5.29.15") {
                var ku = ext as X509KeyUsageExtension;
                if (ku != null && (ku.KeyUsages & X509KeyUsageFlags.DigitalSignature) != 0) hasDigitalSig = true;
            } else if (oid == "2.5.29.37") {
                var eku = ext as X509EnhancedKeyUsageExtension;
                if (eku != null) {
                    foreach (Oid usage in eku.EnhancedKeyUsages) {
                        if (usage.Value == OidCodeSigning) hasCodeSigning = true;
                    }
                }
            } else if (oid == OidSan) {
                if (!VerifySanSingleUri(ext.RawData, expectedIdentity)) return false;
                hasMatchingSan = true;
            } else if (oid == OidFulcioIssuerV1) {
                string rawIssuer = Encoding.UTF8.GetString(ext.RawData);
                if (rawIssuer != expectedIssuer) return false;
                hasMatchingIssuer = true;
            } else if (oid == OidFulcioIssuerV2) {
                string parsed = ReadSingleAsn1Utf8String(ext.RawData);
                if (parsed != expectedIssuer) return false;
                hasMatchingIssuer = true;
            }
        }
        return hasDigitalSig && hasCodeSigning && hasMatchingSan && hasMatchingIssuer;
    }

    static bool VerifySanSingleUri(byte[] raw, string expectedUri) {
        int pos = 0;
        byte tag;
        int len;
        if (!ReadDerTlv(raw, ref pos, out tag, out len) || tag != 0x30 || pos + len != raw.Length) return false;
        int end = pos + len;
        bool found = false;
        while (pos < end) {
            byte itemTag;
            int itemLen;
            if (!ReadDerTlv(raw, ref pos, out itemTag, out itemLen) || pos + itemLen > end) return false;
            if (itemTag != 0x86) return false; // Require URI SAN only.
            string uri = Encoding.UTF8.GetString(raw, pos, itemLen);
            if (uri != expectedUri) return false;
            found = true;
            pos += itemLen;
        }
        return found;
    }

    static string ReadSingleAsn1Utf8String(byte[] raw) {
        int pos = 0;
        byte tag;
        int len;
        if (!ReadDerTlv(raw, ref pos, out tag, out len) || tag != 0x0C || pos + len != raw.Length) return null;
        return Encoding.UTF8.GetString(raw, pos, len);
    }

    static byte[] ExtractP256PointFromCert(X509Certificate2 cert) {
        if (cert.GetKeyAlgorithm() != OidEcPublicKey) return null;
        if (!ByteEquals(cert.GetKeyAlgorithmParameters(), OidPrime256v1Der)) return null;
        byte[] pub = cert.GetPublicKey();
        if (pub == null || pub.Length != 65 || pub[0] != 0x04) return null;
        return pub;
    }

    static bool VerifyEcdsaP256Sha256(byte[] uncompressedPoint65, byte[] data, byte[] derSignature) {
        if (uncompressedPoint65 == null || uncompressedPoint65.Length != 65 || uncompressedPoint65[0] != 0x04) return false;
        byte[] ieeeSig = DerEcdsaToP1363(derSignature, 32);
        if (ieeeSig == null) return false;

        // BCRYPT_ECCPUBLIC_BLOB for ECDSA P-256: Magic "ECS1" (0x31534345) + cbKey (32) + X (32) + Y (32).
        byte[] blob = new byte[72];
        blob[0] = 0x45; blob[1] = 0x43; blob[2] = 0x53; blob[3] = 0x31;
        blob[4] = 0x20; blob[5] = 0x00; blob[6] = 0x00; blob[7] = 0x00;
        Buffer.BlockCopy(uncompressedPoint65, 1, blob, 8, 64);

        using (var key = CngKey.Import(blob, CngKeyBlobFormat.EccPublicBlob))
        using (var ecdsa = new ECDsaCng(key)) {
            ecdsa.HashAlgorithm = CngAlgorithm.Sha256;
            return ecdsa.VerifyData(data, ieeeSig);
        }
    }

    static byte[] DerEcdsaToP1363(byte[] der, int coordSize) {
        if (der == null || der.Length < 8) return null;
        int pos = 0;
        byte seqTag, rTag, sTag;
        int seqLen, rLen, sLen;
        if (!ReadDerTlv(der, ref pos, out seqTag, out seqLen) || seqTag != 0x30 || pos + seqLen != der.Length) return null;
        if (!ReadDerTlv(der, ref pos, out rTag, out rLen) || rTag != 0x02 || pos + rLen > der.Length) return null;
        int rStart = pos; pos += rLen;
        if (!ReadDerTlv(der, ref pos, out sTag, out sLen) || sTag != 0x02 || pos + sLen != der.Length) return null;
        int sStart = pos;

        byte[] output = new byte[coordSize * 2];
        if (!CopyDerPositiveInt(der, rStart, rLen, output, 0, coordSize)) return null;
        if (!CopyDerPositiveInt(der, sStart, sLen, output, coordSize, coordSize)) return null;
        return output;
    }

    static bool CopyDerPositiveInt(byte[] src, int offset, int len, byte[] dst, int dstOffset, int size) {
        if (len <= 0) return false;
        if (len > 1 && src[offset] == 0x00) {
            if ((src[offset + 1] & 0x80) == 0) return false; // Non-minimal DER integer.
            offset++;
            len--;
        } else if ((src[offset] & 0x80) != 0) {
            return false; // Negative integer.
        }
        if (len > size) return false;
        Buffer.BlockCopy(src, offset, dst, dstOffset + (size - len), len);
        return true;
    }

    static bool ReadDerTlv(byte[] data, ref int pos, out byte tag, out int length) {
        tag = 0;
        length = 0;
        if (data == null || pos + 2 > data.Length) return false;
        tag = data[pos++];
        int first = data[pos++];
        if ((first & 0x80) == 0) {
            length = first;
            return pos + length <= data.Length;
        }
        int numBytes = first & 0x7F;
        if (numBytes == 0 || numBytes > 2 || pos + numBytes > data.Length) return false;
        int val = 0;
        for (int i = 0; i < numBytes; i++) val = (val << 8) | data[pos++];
        if (val < 128) return false; // Non-minimal DER length.
        length = val;
        return pos + length <= data.Length;
    }

    static byte[] DecodePemCertificate(string pem) {
        if (String.IsNullOrEmpty(pem)) return null;
        var sb = new StringBuilder();
        foreach (var rawLine in pem.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)) {
            string line = rawLine.Trim();
            if (line.StartsWith("-----", StringComparison.Ordinal)) continue;
            sb.Append(line);
        }
        return sb.Length == 0 ? null : Convert.FromBase64String(sb.ToString());
    }

    static Dictionary<string, object> GetDict(Dictionary<string, object> parent, string key) {
        object val;
        return parent != null && parent.TryGetValue(key, out val) ? val as Dictionary<string, object> : null;
    }

    static string GetString(Dictionary<string, object> parent, string key) {
        object val;
        return parent != null && parent.TryGetValue(key, out val) ? val as string : null;
    }

    static bool TryGetInt64(Dictionary<string, object> parent, string key, out long value) {
        value = 0;
        object val;
        if (parent == null || !parent.TryGetValue(key, out val) || val == null) return false;
        return Int64.TryParse(Convert.ToString(val, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }

    static string ToLowerHex(byte[] data) {
        return BitConverter.ToString(data).Replace("-", "").ToLowerInvariant();
    }

    static bool ByteEquals(byte[] a, byte[] b) {
        if (a == null || b == null || a.Length != b.Length) return false;
        int diff = 0;
        for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
        return diff == 0;
    }
}
