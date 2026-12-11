using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

internal static class TestDownload {
    static void Check(bool cancel) {
        var server = new TcpListener(IPAddress.Loopback, 0);
        server.Start();
        string file = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try {
            using (var stop = new CancellationTokenSource())
            using (var done = new ManualResetEventSlim(false)) {
                var peer = Task.Run(() => {
                    using (var client = server.AcceptTcpClient())
                    using (var stream = client.GetStream()) {
                        var reader = new StreamReader(stream, Encoding.ASCII);
                        string line;
                        do { line = reader.ReadLine(); } while (!String.IsNullOrEmpty(line));
                        var header = Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Length: 262144\r\n\r\n");
                        stream.Write(header, 0, header.Length);
                        // Send more than a Framework stream buffer so the first read completes.
                        stream.Write(new byte[131072], 0, 131072);
                        done.Wait(TimeSpan.FromSeconds(30));
                    }
                });
                var url = "http://127.0.0.1:" + ((IPEndPoint)server.LocalEndpoint).Port + "/";
                bool received = false;
                try {
                    ReachUpdate.Download(url, file, 262144, percent => {
                        received = true;
                        if (cancel) stop.CancelAfter(100);
                    }, stop.Token, cancel ? 15000 : 5000);
                    throw new Exception("Incomplete response was accepted");
                } catch (TimeoutException) {
                    if (cancel || !received) throw new Exception("Timed out before observing the partial body or user cancellation");
                } catch (OperationCanceledException) {
                    if (!cancel || !received) throw;
                } finally {
                    done.Set();
                    peer.GetAwaiter().GetResult();
                }
            }
        } finally {
            server.Stop();
            File.Delete(file);
        }
    }

    static void CheckReleaseTagParser() {
        string tag;
        int build;
        if (!ReachUpdate.TryParseReleaseTag("https://github.com/RIKUASA318/ReachDesk/releases/tag/preview-48", out tag, out build) ||
            tag != "preview-48" || build != 48)
            throw new Exception("Failed to parse valid release redirect URL");
        if (!ReachUpdate.TryParseReleaseTag("/RIKUASA318/ReachDesk/releases/tag/preview-105?ref=latest", out tag, out build) ||
            tag != "preview-105" || build != 105)
            throw new Exception("Failed to parse relative release redirect URL");
        if (ReachUpdate.TryParseReleaseTag("https://github.com/other/ReachDesk/releases/tag/preview-48", out tag, out build))
            throw new Exception("Accepted release tag from foreign repository");
        if (ReachUpdate.TryParseReleaseTag("https://github.com/RIKUASA318/ReachDesk/releases/tag/preview-0", out tag, out build))
            throw new Exception("Accepted invalid zero build number");
    }

    static void CheckOfflineSigstoreVerifier(string testdataDir) {
        string manifestPath = Path.Combine(testdataDir, "preview-48.reach-update.txt");
        string bundlePath = Path.Combine(testdataDir, "preview-48.reach-update.sigstore.json");
        byte[] manifest = File.ReadAllBytes(manifestPath);
        string bundle = File.ReadAllText(bundlePath);
        string identity = "https://github.com/RIKUASA318/ReachDesk/.github/workflows/verify.yml@refs/heads/main";
        string issuer = "https://token.actions.githubusercontent.com";

        string reason;
        if (!SigstoreVerifier.Verify(manifest, bundle, identity, issuer, out reason))
            throw new Exception("Real preview-48 Sigstore bundle failed offline verification: " + reason);

        byte[] tamperedManifest = (byte[])manifest.Clone();
        tamperedManifest[0] ^= 0x01;
        if (SigstoreVerifier.Verify(tamperedManifest, bundle, identity, issuer))
            throw new Exception("Tampered manifest unexpectedly passed verification");

        if (SigstoreVerifier.Verify(manifest, bundle, "https://github.com/RIKUASA318/ReachDesk/.github/workflows/other.yml@refs/heads/main", issuer))
            throw new Exception("Mismatched workflow identity unexpectedly passed verification");

        if (SigstoreVerifier.Verify(manifest, bundle, identity, "https://evil.example.com"))
            throw new Exception("Mismatched OIDC issuer unexpectedly passed verification");

        string tamperedSet = bundle.Replace("\"integratedTime\":\"1796910548\"", "\"integratedTime\":\"1796910549\"");
        if (tamperedSet == bundle || SigstoreVerifier.Verify(manifest, tamperedSet, identity, issuer))
            throw new Exception("Tampered Rekor integratedTime unexpectedly passed verification");
    }

    static void Main(string[] args) {
        Check(false);
        Check(true);
        CheckReleaseTagParser();
        if (args.Length > 0) CheckOfflineSigstoreVerifier(args[0]);
        Console.WriteLine("Updater download, release tag, and offline Sigstore verification checks passed.");
    }
}
