// Thu phan tai file voi may chu gia gay loi. Chay: test\chay_thu.ps1
using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace SpudLLM
{
    static class ThuTai
    {
        static byte[] du = new byte[24 << 20]; static string kieu; static int lan, dat, hong;

        static void PhucVu(object o)
        {
            try
            {
                using (var c = (TcpClient)o) using (var s = c.GetStream())
                {
                    var b = new byte[8192]; int n = s.Read(b, 0, b.Length); string rq = Encoding.ASCII.GetString(b, 0, n); long tu = 0;
                    int i = rq.IndexOf("bytes="); if (i > 0) tu = long.Parse(rq.Substring(i + 6, rq.IndexOf('-', i) - i - 6));
                    lan++;
                    if (kieu == "404") { Gui(s, "HTTP/1.1 404 Not Found\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"); return; }
                    if (kieu == "503" && lan == 1) { Gui(s, "HTTP/1.1 503 Busy\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"); return; }
                    if (kieu == "khongrange") tu = 0;
                    Gui(s, (tu > 0 ? "HTTP/1.1 206 Partial Content\r\nContent-Range: bytes " + tu + "-" + (du.Length - 1) + "/" + du.Length : "HTTP/1.1 200 OK") +
                        "\r\nContent-Length: " + (du.Length - tu) + "\r\nConnection: close\r\n\r\n");
                    long het = du.Length;
                    if (kieu == "rot" && lan <= 3) het = Math.Min(het, tu + (5 << 20));   // rot mang giua chung 3 lan
                    var x = kieu == "hong" ? new byte[du.Length] : du;
                    for (long p = tu; p < het; p += 65536) { s.Write(x, (int)p, (int)Math.Min(65536, het - p)); if (kieu == "cham") Thread.Sleep(20); }
                }
            }
            catch { }
        }
        static void Gui(NetworkStream s, string h) { var b = Encoding.ASCII.GetBytes(h); s.Write(b, 0, b.Length); }
        static void Kiem(string ten, bool ok, string them) { if (ok) dat++; else hong++; Console.WriteLine((ok ? "DAT   " : "HONG  ") + ten + (them == "" ? "" : "  | " + them.Replace("\n", " "))); }

        static int Main()
        {
            new Random(5).NextBytes(du); string sha; using (var h = SHA256.Create()) sha = BitConverter.ToString(h.ComputeHash(du)).Replace("-", "").ToLowerInvariant();
            var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); int cong = ((IPEndPoint)l.LocalEndpoint).Port;
            var th = new Thread(delegate() { while (true) { var c = l.AcceptTcpClient(); ThreadPool.QueueUserWorkItem(PhucVu, c); } }); th.IsBackground = true; th.Start();
            string goc = Path.Combine(Path.GetTempPath(), "SpudLLM thử tải"); if (Directory.Exists(goc)) Directory.Delete(goc, true);
            foreach (var k in new[] { "thuong", "rot", "503", "khongrange", "404", "hong", "cham", "chepsan", "chepsanhong", "duoidai" })
            {
                kieu = k; lan = 0; string dir = Path.Combine(goc, k); Directory.CreateDirectory(dir);
                var t = new TepTai { Ten = "a.gguf", Url = "http://127.0.0.1:" + cong + "/a", Sha = sha, Size = du.Length }; string f = Path.Combine(dir, t.Ten), loi = "";
                if (k == "khongrange") File.WriteAllBytes(f + ".part", new byte[1 << 20]);
                if (k == "chepsan") File.WriteAllBytes(f, du);
                if (k == "chepsanhong") File.WriteAllBytes(f, new byte[du.Length]);
                if (k == "duoidai") File.WriteAllBytes(f + ".part", new byte[du.Length + 9]);
                var x = new Tai(); if (k == "cham") new Timer(delegate { x.Huy = true; }, null, 1500, -1);
                try { x.Chay(t, dir); } catch (OperationCanceledException) { loi = "HUY"; } catch (Exception e) { loi = e.Message; }
                bool co = Tai.DaCo(t, dir);
                if (k == "404") Kiem(k, !co && lan == 1 && loi.Contains("404"), loi);
                else if (k == "hong") Kiem(k, !co && loi.Contains("hỏng") && !File.Exists(f + ".part"), loi);
                else if (k == "cham")
                {
                    long giu = File.Exists(f + ".part") ? new FileInfo(f + ".part").Length : 0; kieu = "thuong"; string l2 = "";
                    try { new Tai().Chay(t, dir); } catch (Exception e) { l2 = e.Message; }
                    Kiem("bam dung roi tai tiep", loi == "HUY" && giu > 0 && Tai.DaCo(t, dir), "giu " + giu / 1024 + " KB " + l2);
                }
                else if (k == "chepsan") Kiem(k, co && lan == 0, loi);
                else if (k == "chepsanhong") { string l2 = ""; try { new Tai().Chay(t, dir); } catch (Exception e) { l2 = e.Message; } Kiem(k, !co && File.Exists(f + ".loi") && Tai.DaCo(t, dir), loi + l2); }
                else Kiem(k, co, loi + " | " + lan + " lan ket noi");
            }
            Directory.Delete(goc, true);
            Console.WriteLine("Dat " + dat + ", hong " + hong); return hong;
        }
    }
}
