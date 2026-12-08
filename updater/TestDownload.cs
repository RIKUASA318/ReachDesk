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

    static void Main() {
        Check(false);
        Check(true);
        Console.WriteLine("Stalled response and user cancellation checks passed.");
    }
}
