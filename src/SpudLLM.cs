// SpudLLM - chay Qwen4-35B-A3B offline tren may yeu, khong can card do hoa.
// Dung llama.cpp (MIT) lam bo may. File nay: do may, chon ban model, tai + kiem tra file, bat/tat bo may.
// Giay phep: MIT. Build: build.ps1 (csc co san trong Windows, C# 5).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("SpudLLM")]
[assembly: System.Reflection.AssemblyProduct("SpudLLM")]
[assembly: System.Reflection.AssemblyVersion("0.2.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("0.2.0.0")]

namespace SpudLLM
{
    class TepTai { public string Ten, Url, Sha; public long Size; }

    class BanModel
    {
        public string Ma, Ten, MoTa, Sha1; public long Size1;
        public string File1 { get { return "Qwen4-35B-A3B-" + Ma + "-00001-of-00002.gguf"; } }
        public string File2 { get { return "Qwen4-35B-A3B-" + Ma + "-00002-of-00002.gguf"; } }
        public override string ToString() { return Ten; }
    }

    static class Kho
    {
        // Ghim dung 1 phien ban tren Hugging Face de ma SHA-256 luon khop.
        public const string Rev = "3260a77d6f04ad2a5b227b1915b6a1d148140fad";
        const string Goc = "https://huggingface.co/unsloth/Qwen4-35B-A3B-GGUF/resolve/" + Rev + "/";
        // Bang tra Engram: cac ban duoi dung chung 1 file y het nhau.
        public const long SizeBang = 11520258240;
        const string ShaBang = "419b93856e79a6f2338160d98d3b6b75042c57786af92c3010405b7b808dc4b4";

        public static readonly BanModel[] Ban = {
            new BanModel { Ma="UD-IQ2_XXS",Ten="Nhẹ (2-bit)",       MoTa="tốn ít ổ cứng nhất, trả lời kém hơn",                       Size1=11876524128, Sha1="a3279790ac5ed52479275f9d7877f473f98261620541184d51a46d4414e2cc3b" },
            new BanModel { Ma="UD-IQ3_S",  Ten="Cân bằng (3-bit), nên dùng",  MoTa="hợp với hầu hết máy",                    Size1=18288935008, Sha1="f90fbe8b2910dab37fb5302320f68282c760370834011f3b914f07641f02380b" },
            new BanModel { Ma="UD-Q4_K_M", Ten="Chất lượng (4-bit)",MoTa="cho máy 32 GB RAM trở lên",                    Size1=23664328800, Sha1="d37d19099ff3c2eebc58c0bea9e0919fb4a1a4697d61e6081660762489b5f433" },
        };

        // Mac dinh ban 3-bit cho moi may: ban duy nhat da do that, ke ca khi chi con 6 GB RAM. Hai ban kia de nguoi dung tu chon.
        public static BanModel MacDinh { get { return Ban[1]; } }

        public static TepTai[] CacTep(BanModel b)
        {
            return new[] {
                new TepTai { Ten=b.File1, Url=Goc + b.Ma + "/" + b.File1, Sha=b.Sha1, Size=b.Size1 },
                new TepTai { Ten=b.File2, Url=Goc + b.Ma + "/" + b.File2, Sha=ShaBang, Size=SizeBang },
            };
        }
    }

    static class May
    {
        [StructLayout(LayoutKind.Sequential)]
        class MEMSTAT { public uint len = 64; public uint load; public ulong tong, trong, a, b, c, d, e; }
        [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([In, Out] MEMSTAT m);
        [DllImport("kernel32.dll")] static extern bool IsProcessorFeaturePresent(uint f);
        [DllImport("kernel32.dll")] static extern uint SetThreadExecutionState(uint f);
        public static void KhongNgu(bool bat) { SetThreadExecutionState(bat ? 0x80000001 : 0x80000000); }
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool GetLogicalProcessorInformation(IntPtr buf, ref uint len);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateFile(string n, uint acc, uint share, IntPtr sec, uint disp, uint fl, IntPtr t);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll")] static extern bool DeviceIoControl(IntPtr h, uint code, byte[] inb, int inl, byte[] outb, int outl, out int ret, IntPtr ov);

        public static double RamGB() { var m = new MEMSTAT(); GlobalMemoryStatusEx(m); return m.tong / 1073741824.0; }
        public static double RamTrongGB() { var m = new MEMSTAT(); GlobalMemoryStatusEx(m); return m.trong / 1073741824.0; }
        public static bool Avx2() { return IsProcessorFeaturePresent(40); }

        public static string TenCpu()
        {
            object o = Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString", null);
            return o == null ? "Không rõ" : o.ToString().Trim();
        }

        public static int NhanThat()
        {
            uint len = 0; GetLogicalProcessorInformation(IntPtr.Zero, ref len);
            if (len == 0) return Math.Max(1, Environment.ProcessorCount / 2);
            IntPtr p = Marshal.AllocHGlobal((int)len);
            try
            {
                if (!GetLogicalProcessorInformation(p, ref len)) return Math.Max(1, Environment.ProcessorCount / 2);
                int co = IntPtr.Size == 8 ? 32 : 24, n = 0;
                for (int i = 0; i + co <= len; i += co) if (Marshal.ReadInt32(p, i + IntPtr.Size) == 0) n++;
                return Math.Max(1, n);
            }
            finally { Marshal.FreeHGlobal(p); }
        }

        // true = o co hoc (HDD), false = SSD, null = khong biet
        public static bool? LaHdd(string thuMuc)
        {
            try
            {
                string o = Path.GetPathRoot(Path.GetFullPath(thuMuc)).TrimEnd('\\');
                IntPtr h = CreateFile(@"\\.\" + o, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
                if (h == new IntPtr(-1)) return null;
                try
                {
                    var q = new byte[12]; q[0] = 7;   // StorageDeviceSeekPenaltyProperty
                    var r = new byte[12]; int n;
                    if (!DeviceIoControl(h, 0x2D1400, q, 12, r, 12, out n, IntPtr.Zero) || n < 9) return null;
                    return r[8] != 0;
                }
                finally { CloseHandle(h); }
            }
            catch { return null; }
        }
    }

    // Bo may tu tat theo phan mem, ke ca khi phan mem bi tat ngang.
    static class NhomTienTrinh
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateJobObject(IntPtr a, string n);
        [DllImport("kernel32.dll")] static extern bool SetInformationJobObject(IntPtr j, int cls, IntPtr info, uint len);
        [DllImport("kernel32.dll")] static extern bool AssignProcessToJobObject(IntPtr j, IntPtr p);
        static IntPtr job;
        public static void Gan(Process p)
        {
            if (job == IntPtr.Zero)
            {
                job = CreateJobObject(IntPtr.Zero, null);
                int co = IntPtr.Size == 8 ? 144 : 112;
                IntPtr b = Marshal.AllocHGlobal(co);
                for (int i = 0; i < co; i++) Marshal.WriteByte(b, i, 0);
                Marshal.WriteInt32(b, 16, 0x2000);    // KILL_ON_JOB_CLOSE
                SetInformationJobObject(job, 9, b, (uint)co);
                Marshal.FreeHGlobal(b);
            }
            AssignProcessToJobObject(job, p.Handle);
        }
    }

    class Tai
    {
        public volatile bool Huy;
        public Action<string, long, long, double> TienDo;   // ten, da co, tong, MB/s

        static string DauKiem(string f) { return f + ".ok"; }

        public static bool DaCo(TepTai t, string dir)
        {
            string f = Path.Combine(dir, t.Ten);
            return File.Exists(f) && new FileInfo(f).Length == t.Size && File.Exists(DauKiem(f)) && File.ReadAllText(DauKiem(f)).Trim() == t.Sha;
        }

        public void Chay(TepTai t, string dir)
        {
            string f = Path.Combine(dir, t.Ten), tam = f + ".part";
            if (DaCo(t, dir)) return;
            // Nguoi dung tu chep file vao thi chi can kiem tra, khong tai lai.
            if (File.Exists(f) && new FileInfo(f).Length == t.Size) { KiemTra(t, f, f); return; }
            int loi = 0;
            while (true)
            {
                long co = File.Exists(tam) ? new FileInfo(tam).Length : 0;
                if (co > t.Size) { File.Delete(tam); co = 0; }
                if (co == t.Size) break;
                try { TaiTiep(t, tam, co); loi = 0; }
                catch (OperationCanceledException) { throw; }
                catch (Exception e)
                {
                    if (Huy) throw new OperationCanceledException();
                    int hr = Marshal.GetHRForException(e) & 0xFFFF;
                    if (hr == 112 || hr == 39) throw new Exception("Ổ cứng đã đầy. Hãy dọn bớt rồi bấm lại, phần đã tải vẫn còn.");
                    var we = e as WebException; var hs = we == null ? null : we.Response as HttpWebResponse;
                    if (hs != null && (hs.StatusCode == HttpStatusCode.NotFound || hs.StatusCode == HttpStatusCode.Forbidden || hs.StatusCode == HttpStatusCode.Unauthorized))
                        throw new Exception("Kho model không cho tải file này (mã " + (int)hs.StatusCode + "). Hãy tải bản SpudLLM mới hơn.");
                    // Mat mang giua chung: thu lai, phan da tai van giu nguyen.
                    long moi = File.Exists(tam) ? new FileInfo(tam).Length : 0;
                    loi = moi > co ? 1 : loi + 1;
                    if (loi >= 6) throw new Exception("Mạng bị ngắt, chưa tải xong. Kiểm tra mạng rồi bấm lại, phần đã tải vẫn còn.\n\n" + e.Message);
                    Bao("Mất kết nối, đang thử lại lần " + loi, moi, t.Size, 0);
                    for (int i = 0; i < 5 * loi * 10; i++) { if (Huy) throw new OperationCanceledException(); Thread.Sleep(100); }
                }
            }
            KiemTra(t, tam, f);
        }

        void TaiTiep(TepTai t, string tam, long tu)
        {
            var rq = (HttpWebRequest)WebRequest.Create(t.Url);
            rq.UserAgent = "SpudLLM/0.2"; rq.Timeout = 30000; rq.ReadWriteTimeout = 30000;
            if (tu > 0) rq.AddRange(tu);
            using (var rs = (HttpWebResponse)rq.GetResponse())
            {
                if (tu > 0 && rs.StatusCode != HttpStatusCode.PartialContent) { File.Delete(tam); tu = 0; }
                using (var vao = rs.GetResponseStream())
                using (var ra = new FileStream(tam, tu > 0 ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.Read, 1 << 20))
                {
                    var b = new byte[1 << 18]; long co = tu, moc = tu; var w = Stopwatch.StartNew(); int n;
                    while ((n = vao.Read(b, 0, b.Length)) > 0)
                    {
                        if (Huy) throw new OperationCanceledException();
                        ra.Write(b, 0, n); co += n;
                        if (w.ElapsedMilliseconds > 700) { Bao("Đang tải " + t.Ten, co, t.Size, (co - moc) / 1048576.0 / w.Elapsed.TotalSeconds); moc = co; w.Restart(); }
                    }
                    if (co < t.Size) throw new IOException("kết nối bị ngắt");
                }
            }
        }

        void KiemTra(TepTai t, string nguon, string dich)
        {
            string ma;
            using (var s = SHA256.Create())
            using (var f = new FileStream(nguon, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20))
            {
                var b = new byte[1 << 22]; long co = 0; int n; var w = Stopwatch.StartNew(); long moc = 0;
                while ((n = f.Read(b, 0, b.Length)) > 0)
                {
                    if (Huy) throw new OperationCanceledException();
                    s.TransformBlock(b, 0, n, null, 0); co += n;
                    if (w.ElapsedMilliseconds > 700) { Bao("Đang kiểm tra " + t.Ten, co, t.Size, (co - moc) / 1048576.0 / w.Elapsed.TotalSeconds); moc = co; w.Restart(); }
                }
                s.TransformFinalBlock(b, 0, 0);
                ma = BitConverter.ToString(s.Hash).Replace("-", "").ToLowerInvariant();
            }
            if (ma != t.Sha)
            {
                if (nguon == dich)
                {
                    // File do nguoi dung tu chep vao: khong xoa, chi doi ten de lan bam sau tai ban dung.
                    string l = dich + ".loi"; if (File.Exists(l)) File.Delete(l); File.Move(dich, l);
                    throw new Exception("File " + t.Ten + " có sẵn không đúng bản, đã đổi tên thành " + Path.GetFileName(l) + " (xoá được). Bấm lại để tải bản đúng.");
                }
                File.Delete(nguon);
                throw new Exception("File " + t.Ten + " bị hỏng (sai mã kiểm tra). Bấm lại để tải lại.");
            }
            if (nguon != dich) File.Move(nguon, dich);
            File.WriteAllText(DauKiem(dich), t.Sha);
        }

        void Bao(string s, long a, long b, double v) { if (TienDo != null) TienDo(s, a, b, v); }
    }

    class BoMay
    {
        public Process P; public int Cong; public string Log;
        public string Url { get { return "http://127.0.0.1:" + Cong + "/"; } }
        static readonly string Goc = AppDomain.CurrentDomain.BaseDirectory;

        static int CongTrong()
        {
            // Uu tien 1 cong co dinh: lich su chat luu theo dia chi trang.
            try { var c = new TcpListener(IPAddress.Loopback, 17865); c.Start(); c.Stop(); return 17865; } catch (SocketException) { }
            var l = new TcpListener(IPAddress.Loopback, 0); l.Start();
            int p = ((IPEndPoint)l.LocalEndpoint).Port; l.Stop(); return p;
        }

        public static string ThamSo(string model, int cong, int luong, int ctx)
        {
            return "--model \"" + model + "\" --host 127.0.0.1 --port " + cong +
                " --path \"" + Path.Combine(Goc, "ui") + "\" --cors-origins localhost --alias qwen4-35b-a3b --jinja --reasoning off" +
                " --ctx-size " + ctx + " --parallel 1 --threads " + luong + " --cache-ram 0" +
                " --device none --load-mode mmap --lazy-mode on --no-warmup" +
                // May 8 GB: no-repack bot 2,3 GB RAM rieng, 6 GB RAM chay 5,2-6,7 thay vi 3,5-4,6 token/giay. May du RAM thi KHONG bat: 13 GB tut tu 8-9 con 5,2-5,9.
                (ctx <= 4096 ? " --no-repack --ubatch-size 128 --cache-type-k q8_0 --cache-type-v q8_0 --flash-attn on" : "") +
                " --temp 0.7 --top-p 0.8 --top-k 20 --min-p 0.01 --presence-penalty 1.5";   // thieu presence-penalty thi hay lap chu
        }

        static string Exe { get { return Path.Combine(Goc, "engine", "llama-server.exe"); } }
        // Kiem truoc khi tai model: tranh tai xong gan 30 GB moi biet thieu file.
        const string ThieuVC = "Máy thiếu thư viện Microsoft Visual C++. Cài file này của Microsoft rồi mở lại:\nhttps://aka.ms/vs/17/release/vc_redist.x64.exe";
        public static string ThieuFile()
        {
            if (File.Exists(Exe) && File.Exists(Path.Combine(Goc, "ui", "index.html")))
            {
                foreach (var d in new[] { "msvcp140.dll", "vcruntime140.dll", "vcruntime140_1.dll" })
                    if (!File.Exists(Path.Combine(Environment.SystemDirectory, d)) && !File.Exists(Path.Combine(Goc, "engine", d))) return ThieuVC;
                return null;
            }
            return "Thiếu file đi kèm. Hãy giải nén TOÀN BỘ file zip ra một thư mục rồi mở SpudLLM.exe trong đó.";
        }

        // Bo may tu thoat: doi ma loi thanh cau de hieu.
        public string LyDoThoat()
        {
            int ma = 0; try { ma = P.ExitCode; } catch { }
            if (ma == unchecked((int)0xC0000135) || ma == unchecked((int)0xC0000139))
                return ThieuVC;
            if (ma == unchecked((int)0xC000001D)) return "CPU này quá cũ, thiếu tập lệnh mà AI cần.";
            string l = CuoiLog(), t = l.ToLowerInvariant();
            if (t.Contains("alloc") || t.Contains("memory")) return "Không đủ RAM. Hãy tắt bớt trình duyệt, game rồi bấm lại.\n\n" + l;
            return "Bộ máy AI dừng đột ngột (mã " + ma.ToString("X") + ").\n\n" + l;
        }

        public void Bat(string model, int luong, int ctx)
        {
            string exe = Exe;
            Cong = CongTrong();
            Log = Path.Combine(Path.GetTempPath(), "SpudLLM.log");
            var si = new ProcessStartInfo(exe, ThamSo(model, Cong, luong, ctx));
            si.UseShellExecute = false; si.CreateNoWindow = true; si.WorkingDirectory = Path.GetDirectoryName(exe);
            si.RedirectStandardError = true; si.RedirectStandardOutput = true;
            DongLog(); TextWriter w;
            // Khong ghi duoc nhat ky thi van phai chay duoc.
            try { w = TextWriter.Synchronized(new StreamWriter(new FileStream(Log, FileMode.Create, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete), new UTF8Encoding(false)) { AutoFlush = true }); }
            catch { w = TextWriter.Null; }
            nhatKy = w;
            P = new Process { StartInfo = si };
            DataReceivedEventHandler ghi = delegate(object s, DataReceivedEventArgs e) { if (e.Data != null) try { w.WriteLine(e.Data); } catch { } };
            P.OutputDataReceived += ghi; P.ErrorDataReceived += ghi;
            P.Start(); NhomTienTrinh.Gan(P);
            try { P.PriorityClass = ProcessPriorityClass.BelowNormal; } catch { }   // may van dung viec khac duoc
            P.BeginErrorReadLine(); P.BeginOutputReadLine();
        }

        public bool SanSang()
        {
            try
            {
                var r = (HttpWebRequest)WebRequest.Create(Url + "health"); r.Timeout = 2000; r.Proxy = null;
                using (var s = (HttpWebResponse)r.GetResponse()) return s.StatusCode == HttpStatusCode.OK;
            }
            catch { return false; }
        }

        TextWriter nhatKy;
        void DongLog() { try { if (nhatKy != null) nhatKy.Dispose(); } catch { } nhatKy = null; }
        public void Tat() { try { if (P != null && !P.HasExited) { P.Kill(); P.WaitForExit(5000); } } catch { } P = null; DongLog(); }

        public string CuoiLog()
        {
            try
            {
                using (var f = new FileStream(Log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var r = new StreamReader(f))
                {
                    var d = r.ReadToEnd().TrimEnd().Split('\n');
                    return string.Join("\n", d, Math.Max(0, d.Length - 6), Math.Min(6, d.Length));
                }
            }
            catch { return ""; }
        }
    }

    class CuaSo : Form
    {
        static readonly Color Nen = Color.FromArgb(247, 248, 250), Xanh = Color.FromArgb(20, 110, 90), Chu = Color.FromArgb(31, 36, 43), Mo = Color.FromArgb(104, 112, 122);
        readonly string fileCaiDat = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SpudLLM", "thu_muc.txt");
        Label lbMay, lbCanhBao, lbTrang, lbBan; ComboBox cbBan; TextBox tbDir; Button btChay, btDung, btChon; ProgressBar pb; NotifyIcon tray;
        readonly BoMay bm = new BoMay(); Tai tai; bool dangLam; readonly double ram = May.RamGB(); readonly int nhan = May.NhanThat();

        public CuaSo()
        {
            Text = "SpudLLM"; Font = new Font("Segoe UI", 10f); BackColor = Nen; ForeColor = Chu;
            AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(520, 510); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            Them(new Label { Text = "SpudLLM", Font = new Font("Segoe UI Semibold", 20f), Location = new Point(24, 16), AutoSize = true });
            Them(new Label { Text = "Trò chuyện với AI ngay trên máy này. Miễn phí, không cần mạng sau khi tải xong.", ForeColor = Mo, Location = new Point(27, 60), Size = new Size(470, 42) });
            btChay = Them(new Button { Location = new Point(28, 112), Size = new Size(464, 52), FlatStyle = FlatStyle.Flat, BackColor = Xanh, ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 12f) });
            btChay.FlatAppearance.BorderSize = 0;
            pb = Them(new ProgressBar { Location = new Point(28, 176), Size = new Size(464, 10), Maximum = 1000, Visible = false });
            lbTrang = Them(new Label { ForeColor = Mo, Location = new Point(27, 192), Size = new Size(468, 44) });
            lbCanhBao = Them(new Label { ForeColor = Color.FromArgb(168, 74, 20), Location = new Point(27, 238), Size = new Size(468, 62) });
            btDung = Them(new Button { Text = "Dừng", Location = new Point(28, 304), Size = new Size(110, 34), FlatStyle = FlatStyle.System, Enabled = false });
            var lk = Them(new LinkLabel { Text = "Tuỳ chọn", LinkColor = Xanh, ActiveLinkColor = Xanh, LinkBehavior = LinkBehavior.HoverUnderline, Location = new Point(424, 310), AutoSize = true });
            lbMay = Them(new Label { ForeColor = Mo, Location = new Point(27, 356), Size = new Size(468, 44) });
            Them(new Label { Text = "Bản AI", Location = new Point(27, 408), AutoSize = true });
            cbBan = Them(new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(110, 404), Size = new Size(382, 28) });
            lbBan = Them(new Label { ForeColor = Mo, Location = new Point(107, 434), Size = new Size(388, 22) });
            Them(new Label { Text = "Lưu ở", Location = new Point(27, 468), AutoSize = true });
            tbDir = Them(new TextBox { ReadOnly = true, Location = new Point(110, 464), Size = new Size(286, 28), BackColor = Color.White });
            btChon = Them(new Button { Text = "Đổi…", Location = new Point(404, 462), Size = new Size(88, 30), FlatStyle = FlatStyle.System });
            int gon = 0, rong = 0;
            Load += delegate { rong = ClientSize.Height; gon = lbMay.Top - 6; ClientSize = new Size(ClientSize.Width, gon); };
            lk.LinkClicked += delegate { bool mo = ClientSize.Height < rong; ClientSize = new Size(ClientSize.Width, mo ? rong : gon); lk.Text = mo ? "Thu gọn" : "Tuỳ chọn"; };

            lbMay.Text = "Máy này: " + May.TenCpu() + "\n" + nhan + " nhân · " + Math.Round(ram) + " GB RAM";
            cbBan.Items.AddRange(Kho.Ban); cbBan.SelectedItem = Kho.MacDinh;
            string cu = null; try { cu = File.ReadAllText(fileCaiDat).Trim(); if (!Directory.Exists(Path.GetPathRoot(cu))) cu = null; } catch { cu = null; }
            tbDir.Text = string.IsNullOrEmpty(cu) ? ThuMucMacDinh() : cu;
            var canh = new System.Windows.Forms.Timer { Interval = 5000, Enabled = true }; canh.Tick += Canh;
            // Da co san 1 ban tren o thi dung ban do, khoi tai lai.
            if (ConPhaiTai() > 0) { object hop = cbBan.SelectedItem; foreach (var b in Kho.Ban) { cbBan.SelectedItem = b; if (ConPhaiTai() == 0) break; cbBan.SelectedItem = hop; } }
            cbBan.SelectedIndexChanged += delegate { CapNhat(); };
            btChon.Click += delegate { DoiThuMuc(); };
            btChay.Click += delegate { if (bm.P != null) MoChat(); else BatDau(); };
            btDung.Click += delegate { Dung(); };
            FormClosing += DongCuaSo;
            tray = new NotifyIcon { Icon = Icon, Text = "SpudLLM", Visible = false };
            tray.DoubleClick += delegate { HienLai(); };
            var mn = new ContextMenuStrip();
            mn.Items.Add("Mở khung chat", null, delegate { if (bm.P != null) MoChat(); });
            mn.Items.Add("Hiện cửa sổ", null, delegate { HienLai(); });
            mn.Items.Add("Tắt hẳn", null, delegate { Dung(); tray.Visible = false; Application.Exit(); });
            tray.ContextMenuStrip = mn;
            CapNhat();
        }

        T Them<T>(T c) where T : Control { Controls.Add(c); return c; }
        void HienLai() { Show(); WindowState = FormWindowState.Normal; Activate(); tray.Visible = false; }

        static string ThuMucMacDinh()
        {
            // O SSD con trong nhieu nhat.
            string tot = null; double diem = -1;
            foreach (var d in DriveInfo.GetDrives())
            {
                try
                {
                    if (d.DriveType != DriveType.Fixed || !d.IsReady) continue;
                    double x = d.AvailableFreeSpace / 1073741824.0; bool? hdd = May.LaHdd(d.Name);
                    if (hdd == true) x /= 100;
                    if (x > diem) { diem = x; tot = d.Name; }
                }
                catch { }
            }
            return Path.Combine(tot ?? @"C:\", "SpudLLM-Model");
        }

        BanModel Ban { get { return (BanModel)cbBan.SelectedItem; } }

        long ConPhaiTai()
        {
            long c = 0;
            foreach (var t in Kho.CacTep(Ban))
            {
                string f = Path.Combine(tbDir.Text, t.Ten);
                if (File.Exists(f) && new FileInfo(f).Length == t.Size) continue;
                c += t.Size - (File.Exists(f + ".part") ? new FileInfo(f + ".part").Length : 0);
            }
            return c;
        }

        static double Trong(string dir) { try { return new DriveInfo(Path.GetPathRoot(Path.GetFullPath(dir))).AvailableFreeSpace; } catch { return 0; } }
        static string GB(double b) { return (b / 1e9).ToString("0.0") + " GB"; }

        void CapNhat()
        {
            var b = Ban; long can = ConPhaiTai(); var cb = new List<string>();
            lbBan.Text = b.MoTa + " · chiếm " + GB(b.Size1 + Kho.SizeBang) + " ổ cứng";
            if (!May.Avx2()) cb.Add("CPU này không có AVX2, sẽ chạy rất chậm.");
            if (ram < 7) cb.Add("Máy dưới 8 GB RAM: không nên dùng.");
            else if (b.Size1 / 1073741824.0 > ram - 3) cb.Add("Bản AI này lớn hơn RAM nên sẽ trả lời chậm hơn, nhưng vẫn chạy được.");
            if (May.LaHdd(tbDir.Text) == true) cb.Add("Thư mục này nằm trên ổ HDD, hãy đổi sang ổ SSD.");
            if (can > 0 && Trong(tbDir.Text) < can + 2e9) cb.Add("Ổ này còn trống " + GB(Trong(tbDir.Text)) + ", không đủ chỗ.");
            bool fat = false; try { fat = new DriveInfo(Path.GetPathRoot(tbDir.Text)).DriveFormat.StartsWith("FAT"); } catch { }
            if (fat && can > 0) cb.Add("Ổ này định dạng FAT32, không chứa được file trên 4 GB. Hãy chọn ổ khác.");
            lbCanhBao.Text = string.Join("\n", cb.ToArray());
            if (!dangLam)
            {
                btChay.Text = bm.P != null ? "Mở khung chat" : can > 0 ? "Tải AI về máy (" + GB(can) + ")" : "Bắt đầu";
                btChay.Enabled = bm.P != null || can == 0 || (!fat && Trong(tbDir.Text) >= can + 2e9);
            }
            cbBan.Enabled = btChon.Enabled = !dangLam && bm.P == null;
            btDung.Enabled = dangLam || bm.P != null;
        }

        void DoiThuMuc()
        {
            using (var d = new FolderBrowserDialog { Description = "Chọn nơi lưu model (nên là ổ SSD)", SelectedPath = tbDir.Text })
                if (d.ShowDialog(this) == DialogResult.OK)
                {
                    tbDir.Text = d.SelectedPath;
                    try { Directory.CreateDirectory(Path.GetDirectoryName(fileCaiDat)); File.WriteAllText(fileCaiDat, tbDir.Text); } catch { }
                    CapNhat();
                }
        }

        void Ui(Action a) { try { if (IsHandleCreated && !IsDisposed) BeginInvoke(a); } catch { } }

        void BatDau()
        {
            string thieu = BoMay.ThieuFile();
            if (thieu != null) { MessageBox.Show(this, thieu, "SpudLLM", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            string dir = tbDir.Text; var b = Ban; dangLam = true; btChay.Enabled = false; pb.Visible = true; pb.Value = 0; CapNhat();
            tai = new Tai();
            tai.TienDo = delegate(string s, long a, long t, double v)
            {
                Ui(delegate
                {
                    pb.Value = (int)Math.Min(1000, a * 1000 / Math.Max(1, t));
                    string con = v > 0.05 ? " · còn khoảng " + ThoiGian((t - a) / 1048576.0 / v) : "";
                    lbTrang.Text = s + "\n" + GB(a) + " / " + GB(t) + " · " + v.ToString("0.0") + " MB/giây" + con;
                });
            };
            var th = new Thread(delegate()
            {
                try
                {
                    May.KhongNgu(true);
                    Directory.CreateDirectory(dir);
                    foreach (var t in Kho.CacTep(b)) tai.Chay(t, dir);
                    Ui(delegate { pb.Visible = false; lbTrang.Text = "Đang chuẩn bị…"; });
                    // Dung nhan that, chua lai 1 nhan khi may co tu 6 nhan de Windows khong giat.
                    int luong = nhan >= 6 ? Math.Min(8, nhan - 1) : nhan;
                    string model = Path.Combine(dir, b.File1);
                    if (tai.Huy) throw new OperationCanceledException();
                    Ui(delegate { pb.Visible = false; lbTrang.Text = "Đang mở AI…"; });
                    bm.Bat(model, luong, ram < 11 ? 4096 : ram < 22 ? 8192 : 16384);
                    var w = Stopwatch.StartNew();
                    while (!bm.SanSang())
                    {
                        if (tai.Huy) throw new OperationCanceledException();
                        var p = bm.P;
                        if (p == null) throw new OperationCanceledException();
                        if (p.HasExited) throw new Exception(bm.LyDoThoat());
                        if (w.Elapsed.TotalMinutes > 15) throw new Exception("Nạp model quá 15 phút, đã dừng.");
                        Thread.Sleep(500);
                    }
                    Ui(delegate { dangLam = false; lbTrang.Text = "AI đang chạy. Đóng cửa sổ này thì AI thu xuống góc màn hình."; CapNhat(); MoChat(); });
                }
                catch (OperationCanceledException) { bm.Tat(); Ui(delegate { Xong("Đã dừng. Phần đã tải vẫn được giữ lại."); }); }
                catch (Exception e) { bm.Tat(); Ui(delegate { Xong("Có lỗi."); MessageBox.Show(this, e.Message, "SpudLLM", MessageBoxButtons.OK, MessageBoxIcon.Warning); }); }
                finally { May.KhongNgu(false); }
            });
            th.IsBackground = true; th.Start();
        }

        static string ThoiGian(double giay)
        {
            if (giay < 90) return Math.Max(1, (int)giay) + " giây";
            if (giay < 5400) return (int)(giay / 60) + " phút";
            return (giay / 3600).ToString("0.0") + " giờ";
        }

        void Xong(string s) { dangLam = false; pb.Visible = false; lbTrang.Text = s; CapNhat(); }

        void Dung()
        {
            if (tai != null) tai.Huy = true;
            if (!dangLam) { bm.Tat(); Xong("Đã tắt AI, RAM đã được trả lại."); }
        }

        void MoChat()
        {
            foreach (var g in new[] { Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.ProgramFiles })
            {
                string e = Path.Combine(Environment.GetFolderPath(g), @"Microsoft\Edge\Application\msedge.exe");
                if (File.Exists(e)) { try { Process.Start(e, "--app=" + bm.Url + " --window-size=980,760"); return; } catch { } }
            }
            Process.Start(bm.Url);
        }

        void DongCuaSo(object s, FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing && bm.P != null && !dangLam)
            {
                e.Cancel = true; Hide(); tray.Visible = true;
                tray.ShowBalloonTip(4000, "SpudLLM", "AI vẫn đang chạy. Bấm chuột phải vào biểu tượng để tắt hẳn.", ToolTipIcon.Info);
                return;
            }
            if (tai != null) tai.Huy = true;
            bm.Tat(); tray.Visible = false;
        }

        // 5 giay 1 lan: AI chet giua chung thi bao ngay.
        void Canh(object o, EventArgs e)
        {
            var p = bm.P; if (dangLam || p == null) return;
            bool chet; try { chet = p.HasExited; } catch { chet = true; }
            if (chet)
            {
                string ly = bm.LyDoThoat(); bm.Tat(); HienLai(); Xong("AI đã dừng. Bấm nút để mở lại.");
                MessageBox.Show(this, ly, "SpudLLM", MessageBoxButtons.OK, MessageBoxIcon.Warning); return;
            }
        }
    }

    static class Program
    {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [DllImport("kernel32.dll")] static extern uint SetErrorMode(uint m);

        [STAThread]
        static void Main()
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;   // TLS 1.2
            bool moi;
            using (new Mutex(true, "SpudLLM-1-ban", out moi))
            {
                if (!moi) { MessageBox.Show("SpudLLM đang chạy rồi, xem biểu tượng ở góc phải dưới màn hình.", "SpudLLM"); return; }
                // Bo may ke thua che do nay: thieu DLL thi thoat ngay kem ma loi, khong treo o hop thoai an cua Windows.
                SetErrorMode(0x8003);
                SetProcessDPIAware();
                Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new CuaSo());
            }
        }
    }
}
