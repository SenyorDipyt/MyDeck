using System;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Media;
using System.Reflection;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("MyDeck")]
[assembly: AssemblyProduct("MyDeck")]
[assembly: AssemblyDescription("Stream deck from a second keyboard")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]

static class Native {
    public delegate IntPtr HookProc(int code, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern void mouse_event(uint flags, int dx, int dy, uint data, UIntPtr extra);
    [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint mods, uint vk);
    [DllImport("user32.dll")] public static extern IntPtr SetWindowsHookEx(int id, HookProc proc, IntPtr module, uint thread);
    [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vk);
    [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr h, uint flags);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int max);
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string name);
    [StructLayout(LayoutKind.Sequential)] public struct RawDev { public ushort Page, Usage; public uint Flags; public IntPtr Target; }
    [DllImport("user32.dll")] public static extern bool RegisterRawInputDevices(RawDev[] d, uint n, uint size);
    [DllImport("user32.dll")] public static extern uint GetRawInputData(IntPtr h, uint cmd, byte[] data, ref uint size, uint header);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern uint GetRawInputDeviceInfo(IntPtr dev, uint cmd, StringBuilder data, ref uint size);
    [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
}


public class Binding { public int position { get; set; } public int type { get; set; } public string value { get; set; } public string label { get; set; } public string icon { get; set; } public string color { get; set; } public int count { get; set; } }
public class Config {
    public string device { get; set; } public string theme { get; set; } public bool sound { get; set; } public bool osd { get; set; } public int obsPort { get; set; } public string lang { get; set; } public bool quiet { get; set; } public string obsPassword { get; set; }
    public Dictionary<string, string> points { get; set; } public string profile { get; set; }
    public Dictionary<string, Dictionary<string, Binding>> profiles { get; set; }
}

class Engine : Form {
    static readonly string Dir = AppDomain.CurrentDomain.BaseDirectory;
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    string lastPoint = "1";
    readonly JavaScriptSerializer json = new JavaScriptSerializer();
    readonly HashSet<int> held = new HashSet<int>();
    readonly NotifyIcon tray = new NotifyIcon();
    readonly string token = NewToken();
    static string NewToken() { var b = new byte[24]; using (var r = RandomNumberGenerator.Create()) r.GetBytes(b); return BitConverter.ToString(b).Replace("-", ""); }
    Config c; bool paused, detecting, showUi; int last, seq, port;
    DateTime lastAt = DateTime.MinValue, editUntil = DateTime.MinValue;
    HttpListener http;

    public Engine(bool openUi, EventWaitHandle show) {
        showUi = openUi; ShowInTaskbar = false; FormBorderStyle = FormBorderStyle.FixedToolWindow;
        Environment.CurrentDirectory = Dir;
        LoadConfig(); Normalize();
        if (c.points == null) c.points = new Dictionary<string, string>();
        BuildMenu();
        try { tray.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { tray.Icon = SystemIcons.Application; }
        Icon = tray.Icon; tray.Text = "MyDeck"; tray.Visible = true;
        tray.DoubleClick += (s, e) => OpenUi();
        var h = Handle; // окно не показываем, нужен только его дескриптор
        var rd = new[] { new Native.RawDev { Page = 1, Usage = 6, Flags = 0x100, Target = h } };
        if (!Native.RegisterRawInputDevices(rd, 1, (uint)Marshal.SizeOf(typeof(Native.RawDev)))) Program.Log("RegisterRawInputDevices не сработал");
        // Ctrl+Alt + C: запомнить точку, V: вернуть курсор, R: запись кликов, S: стоп
        uint[] hot = { 'C', 'V', 'R', 'S' };
        for (int i = 0; i < hot.Length; i++) if (!Native.RegisterHotKey(h, i, 0x4003, hot[i])) Program.Log("горячая клавиша Ctrl+Alt+" + (char)hot[i] + " занята");
        var probe = new TcpListener(IPAddress.Loopback, 0); probe.Start(); port = ((IPEndPoint)probe.LocalEndpoint).Port; probe.Stop();
        http = new HttpListener(); http.Prefixes.Add("http://localhost:" + port + "/"); http.Start();
        new Thread(Serve) { IsBackground = true }.Start();
        new Thread(() => { while (true) { show.WaitOne(); BeginInvoke((Action)OpenUi); } }) { IsBackground = true }.Start();
        if (showUi) BeginInvoke((Action)OpenUi);
    }
    protected override void SetVisibleCore(bool value) { base.SetVisibleCore(false); }

    void BuildMenu() {
        var menu = new ContextMenuStrip();
        menu.Items.Add(L.T("Открыть MyDeck", "Open MyDeck", "Відкрити MyDeck"), null, (s, e) => OpenUi());
        menu.Items.Add(L.T("Пауза / продолжить", "Pause / resume", "Пауза / продовжити"), null, (s, e) => { paused = !paused; if (paused) StopAll(); tray.Text = paused ? "MyDeck ||" : "MyDeck"; });
        menu.Items.Add(L.T("Запись кликов", "Record clicks", "Запис кліків"), null, (s, e) => ToggleRecord());
        menu.Items.Add(L.T("Выход", "Exit", "Вихід"), null, (s, e) => { tray.Visible = false; Application.Exit(); });
        tray.ContextMenuStrip = menu;
    }
    void OpenUi() {
        string url = "http://localhost:" + port + "/#" + token;
        try {
            string edge = null;
            using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\msedge.exe")) if (k != null) edge = k.GetValue("") as string;
            if (edge != null) Process.Start(edge, "--app=" + url + " --window-size=1220,860"); else Process.Start(url);
        } catch (Exception ex) { Program.Fail(ex); }
    }

    // Интерфейс доступен только с этого компьютера и только со случайным ключом
    void Serve() {
        while (true) {
            var x = http.GetContext();
            var rq = x.Request;
            if (!IPAddress.IsLoopback(rq.RemoteEndPoint.Address) || rq.UserHostName != "localhost:" + port || rq.ContentLength64 > 1000000) {
                x.Response.StatusCode = 403; x.Response.Close(); continue;
            }
            try {
                if (x.Request.Url.AbsolutePath == "/api/obs" && x.Request.HttpMethod == "POST" && x.Request.Headers["X-Token"] == token) {
                    var data = Encoding.UTF8.GetBytes(json.Serialize(Obs.Lists(c)));
                    x.Response.ContentType = "application/json"; x.Response.OutputStream.Write(data, 0, data.Length); x.Response.Close();
                } else Invoke((Action)(() => Handle_(x)));
            }
            catch (Exception ex) { Program.Log("веб: " + ex.Message); try { x.Response.StatusCode = 400; x.Response.Close(); } catch (Exception) { } }
        }
    }
    void Handle_(HttpListenerContext x) {
        var rq = x.Request; var path = rq.Url.AbsolutePath; byte[] data;
        if (path == "/") {
            var m = new MemoryStream(); System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("index.html").CopyTo(m);
            data = m.ToArray(); x.Response.ContentType = "text/html; charset=utf-8";
            x.Response.Headers["Content-Security-Policy"] = "default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; img-src data:; connect-src 'self'; frame-ancestors 'none'";
            x.Response.Headers["Cache-Control"] = "no-store"; x.Response.Headers["X-Content-Type-Options"] = "nosniff";
        } else if (rq.HttpMethod == "POST" && rq.Headers["X-Token"] == token) {
            var body = json.Deserialize<Dictionary<string, object>>(new StreamReader(rq.InputStream, Encoding.UTF8).ReadToEnd());
            bool changed = true;
            if (path == "/api/move" || path == "/api/order") changed = MoveAction(path, body);
            else Api(path, body);
            var age = (DateTime.Now - lastAt).TotalMilliseconds;
            data = Encoding.UTF8.GetBytes(json.Serialize(new {
                device = c.device == "" ? "" : Short(c.device), lang = c.lang, detecting, paused, theme = c.theme, sound = c.sound, sfx = !c.quiet, points = c.points, recording, record = string.Join("\n", rec.ToArray()), cursor = Cursor.Position.X + " " + Cursor.Position.Y, osd = c.osd, obsPort = Obs.Port(c), obsSet = !string.IsNullOrEmpty(c.obsPassword),
                changed, autostart = Autostart(), profile = c.profile, profiles = c.profiles, last, seq, age = Math.Min(age, 100000) }));
            x.Response.ContentType = "application/json";
        } else { x.Response.StatusCode = 403; data = new byte[0]; }
        x.Response.OutputStream.Write(data, 0, data.Length); x.Response.Close();
    }
    // Old profiles have position zero. Match the original numeric key order.
    static List<string> OrderedKeys(Dictionary<string, Binding> map) {
        return map.Keys.OrderBy(k => map[k].position).ThenBy(k => {
            int id; return int.TryParse(k, out id) ? id : int.MaxValue;
        }).ToList();
    }
    bool MoveAction(string path, Dictionary<string, object> body) {
        string profile = (string)body["profile"], key = (string)body["key"], target = (string)body["target"];
        Dictionary<string, Binding> map;
        if (!c.profiles.TryGetValue(profile, out map) || !map.ContainsKey(key) || key == target) return false;
        var keys = OrderedKeys(map);
        var original = keys.ToDictionary(k => k, k => map[k].position);
        var binding = map[key];
        if (path == "/api/move") {
            int id;
            if (profile != c.profile || map.ContainsKey(target) || !int.TryParse(target, out id)
                || id < 4096 || id > 4607 || target != id.ToString()) return false;
            keys[keys.IndexOf(key)] = target;
            map.Remove(key);
            map[target] = binding;
        } else {
            int index = keys.IndexOf(target);
            if (index < 0) return false;
            keys.Remove(key);
            keys.Insert(index, key);
        }
        for (int i = 0; i < keys.Count; i++) map[keys[i]].position = i + 1;
        if (Save()) return true;
        if (path == "/api/move") { map.Remove(target); map[key] = binding; }
        foreach (var pair in original) map[pair.Key].position = pair.Value;
        return false;
    }
    void Api(string path, Dictionary<string, object> b) {
        object v;
        if (path == "/api/state") { if (b.TryGetValue("edit", out v) && (bool)v) editUntil = DateTime.Now.AddMilliseconds(900); return; }
        if (path == "/api/stop") { StopAll(); return; }
        if (path == "/api/record") { ToggleRecord(); return; }
        if (path == "/api/point") {
            string act = (string)b["action"], slot = (string)b["slot"];
            if (act == "go") Go(slot); else if (act == "copy" && c.points.ContainsKey(slot)) Copy(c.points[slot]);
            else if (act == "delete") { c.points.Remove(slot); Save(); }
            return;
        }
        if (path == "/api/detect") { detecting = true; return; }
        if (path == "/api/test") { Run(json.ConvertToType<Binding>(b["binding"])); return; }
        if (path == "/api/bind") {
            var map = c.profiles[c.profile];
            string key = (string)b["key"]; Binding old; map.TryGetValue(key, out old);
            if (b.ContainsKey("binding")) { var nb = json.ConvertToType<Binding>(b["binding"]); if (old != null) nb.count = old.count;
                nb.position = old != null ? old.position : map.Values.Select(item => item.position).DefaultIfEmpty().Max() + 1;
                map[key] = nb; } else map.Remove(key);
        } else if (path == "/api/profile") {
            string a = (string)b["action"], n = (string)b["name"];
            if (n == "") return;
            if (a == "add" && !c.profiles.ContainsKey(n)) c.profiles[n] = new Dictionary<string, Binding>();
            if (a == "remove" && c.profiles.Count > 1) { c.profiles.Remove(n); foreach (var k in c.profiles.Keys) { n = k; break; } }
            if (c.profiles.ContainsKey(n)) c.profile = n;
        } else if (path == "/api/settings") {
            if (b.TryGetValue("theme", out v)) c.theme = (string)v;
            if (b.TryGetValue("sound", out v)) c.sound = (bool)v;
            if (b.TryGetValue("sfx", out v)) { c.quiet = !(bool)v; Sfx.Off = c.quiet; }
            if (b.TryGetValue("obsPassword", out v)) c.obsPassword = Secret.Protect((string)v);
            if (b.TryGetValue("obsPort", out v)) c.obsPort = Convert.ToInt32(v);
            if (b.TryGetValue("lang", out v)) { c.lang = (string)v; L.Lang = c.lang; BuildMenu(); }
            if (b.TryGetValue("osd", out v)) c.osd = (bool)v;
            if (b.TryGetValue("paused", out v)) { paused = (bool)v; if (paused) StopAll(); }
            if (b.TryGetValue("autostart", out v)) SetAutostart((bool)v);
        }
        Save();
    }
    static bool Autostart() { using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && ((k.GetValue("MyDeck") as string) ?? "").Contains(Application.ExecutablePath); }
    static void SetAutostart(bool on) {
        using (var k = Registry.CurrentUser.CreateSubKey(RunKey)) {
            if (on) k.SetValue("MyDeck", "\"" + Application.ExecutablePath + "\" --tray"); else k.DeleteValue("MyDeck", false);
        }
    }

    void Normalize() {
        if (c.device == null) c.device = "";
        if (c.theme == null) c.theme = "graphite";
        if (c.lang == null) { var two = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName; c.lang = two == "ru" || two == "uk" ? two : "en"; }
        if (c.profiles == null) c.profiles = new Dictionary<string, Dictionary<string, Binding>>();
        if (c.profiles.Count == 0) c.profiles["Основной"] = new Dictionary<string, Binding>();
        if (c.profile == null || !c.profiles.ContainsKey(c.profile)) foreach (var k in c.profiles.Keys) { c.profile = k; break; }
        if (!string.IsNullOrEmpty(c.obsPassword) && !c.obsPassword.StartsWith("dpapi:")) { c.obsPassword = Secret.Protect(c.obsPassword); Save(); }
        L.Lang = c.lang; Sfx.Off = c.quiet;
    }
    void LoadConfig() {
        string file = Dir + "config.json";
        try { if (File.Exists(file)) c = json.Deserialize<Config>(File.ReadAllText(file)); }
        catch (Exception ex) { Program.Log("config.json повреждён: " + ex.Message); File.Copy(file, file + ".bad", true); }
        if (c != null) return;
        c = new Config { device = "", theme = "graphite", profile = "Основной", profiles = new Dictionary<string, Dictionary<string, Binding>>() };
        var map = c.profiles[c.profile] = new Dictionary<string, Binding>();
        if (!File.Exists(Dir + "config.txt")) return; // перенос настроек прошлой версии
        foreach (var line in File.ReadAllLines(Dir + "config.txt")) {
            var a = line.Split(new[] { '\t' }, 3); int key, t;
            if (a.Length < 3) continue;
            if (a[0] == "device") c.device = a[2];
            else if (int.TryParse(a[0], out key) && key >= 0x1000 && int.TryParse(a[1], out t)) map[a[0]] = new Binding { type = t, value = a[2], label = "", icon = "" };
        }
        Save();
    }
    bool Save() { try {
        string file = Dir + "config.json", tmp = file + ".tmp";
        File.WriteAllText(tmp, json.Serialize(c));
        if (File.Exists(file)) File.Replace(tmp, file, file + ".bak"); else File.Move(tmp, file);
        return true;
    } catch (Exception ex) { Program.Log("не сохранено: " + ex.Message); return false; } }
    static string Short(string d) { var p = d.Split('#'); return p.Length > 1 ? p[1] : d; }

    protected override void WndProc(ref Message m) {
        if (m.Msg == 0x00FF) ReadRaw(m.LParam); // WM_INPUT
        if (m.Msg == 0x0312) { // WM_HOTKEY
            int id = m.WParam.ToInt32();
            if (id == 0) lastPoint = SavePoint(""); else if (id == 1) Go(lastPoint); else if (id == 2) ToggleRecord(); else StopAll();
        }
        base.WndProc(ref m);
    }
    void ReadRaw(IntPtr handle) {
        int head = 8 + 2 * IntPtr.Size; uint size = 128; var buf = new byte[128];
        if (Native.GetRawInputData(handle, 0x10000003, buf, ref size, (uint)head) == uint.MaxValue) return;
        if (BitConverter.ToUInt32(buf, 0) != 1) return; // не клавиатура
        var dev = IntPtr.Size == 8 ? new IntPtr(BitConverter.ToInt64(buf, 8)) : new IntPtr(BitConverter.ToInt32(buf, 8));
        if (dev == IntPtr.Zero) return; // программный ввод
        int make = BitConverter.ToUInt16(buf, head), flags = BitConverter.ToUInt16(buf, head + 2), vk = BitConverter.ToUInt16(buf, head + 6);
        if (vk == 255 || (flags & 4) != 0) return;
        var name = new StringBuilder(512); uint len = 512;
        Native.GetRawInputDeviceInfo(dev, 0x20000007, name, ref len);
        string d = name.ToString(); if (d == "") return;
        int key = 0x1000 | make | ((flags & 2) != 0 ? 0x100 : 0);
        bool up = (flags & 1) != 0;
        if (detecting) {
            if (up) return;
            detecting = false; c.device = d; held.Clear(); held.Add(key); Save();
            Program.Log("определена клавиатура: " + d); Sfx.Play(660, 880, 1320); return;
        }
        if (d != c.device) return;
        if (up) held.Remove(key); else if (held.Add(key)) {
            last = key; seq++; lastAt = DateTime.Now;
            if (c.sound) Sfx.Play(520);
            Binding b;
            if (DateTime.Now > editUntil && !paused && c.profiles[c.profile].TryGetValue(key.ToString(), out b)) {
                b.count++; Save();
                if (c.osd) osd.Pop((b.icon + " " + (string.IsNullOrEmpty(b.label) ? b.value : b.label)).Trim());
                Run(b);
            }
        }
    }


    static readonly string[] Media = { "playpause", "next", "prev", "mute", "volup", "voldown" };
    static readonly byte[] MediaVk = { 0xB3, 0xB0, 0xB1, 0xAD, 0xAF, 0xAE };
    static byte Vk(string n) {
        var names = "Ctrl Shift Alt Win Enter Tab Esc Space Up Down Left Right Delete Insert Home End PageUp PageDown PrintScreen Backspace".Split(' ');
        byte[] codes = { 0x11, 0x10, 0x12, 0x5B, 13, 9, 27, 32, 38, 40, 37, 39, 46, 45, 36, 35, 33, 34, 44, 8 };
        int i = Array.IndexOf(names, n), f;
        if (i >= 0) return codes[i];
        if (n.Length == 1 && char.IsLetterOrDigit(n[0])) return (byte)char.ToUpper(n[0]);
        if (n.StartsWith("F") && int.TryParse(n.Substring(1), out f) && f >= 1 && f <= 24) return (byte)(0x6F + f);
        throw new Exception("Неизвестная клавиша в хоткее: " + n);
    }
    static void Tap(byte vk, bool up) { Native.keybd_event(vk, 0, (uint)((up ? 2 : 0) | ((vk >= 33 && vk <= 46) || vk == 0x5B || vk >= 0xAD ? 1 : 0)), UIntPtr.Zero); }
    readonly Osd osd = new Osd();
    System.Media.SoundPlayer player;
    int gen;                      // растёт при «Остановить всё», старые макросы завершаются
    System.Windows.Forms.Timer clicker;
    bool recording; IntPtr hook; Native.HookProc hookProc; DateTime recTime; Point downAt;
    readonly List<string> rec = new List<string>();
    static readonly uint[] Down = { 0x2, 0x8, 0x20 }, Up = { 0x4, 0x10, 0x40 };
    static int Button(string n) { return n == "right" ? 1 : n == "middle" ? 2 : 0; }
    static void Press(int b, bool up) { Native.mouse_event(up ? Up[b] : Down[b], 0, 0, 0, UIntPtr.Zero); }
    static void MouseClickAt(int b) { Press(b, false); Thread.Sleep(15); Press(b, true); }

    // Шаги выполняются по очереди; wait не подвешивает программу
    void Chain(string[] steps, int i, int g) {
        for (; i < steps.Length && g == gen; i++) {
            var p = steps[i].Trim().Split(new[] { ' ' }, 2); string cmd = p[0].ToLower(), arg = p.Length > 1 ? p[1] : "";
            var a = arg.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); int x, y;
            if (cmd == "wait" && int.TryParse(arg, out x)) {
                int next = i + 1; var t = new System.Windows.Forms.Timer { Interval = Math.Max(1, x) };
                t.Tick += (s, e) => { t.Dispose(); Chain(steps, next, g); }; t.Start(); return;
            }
            if (cmd == "move") { if (a.Length == 2 && int.TryParse(a[0], out x) && int.TryParse(a[1], out y)) Native.SetCursorPos(x, y); }
            else if (cmd == "point") Go(arg);
            else if (cmd == "click") {
                int n = 1; if (a.Length > 1) int.TryParse(a[1], out n);
                for (int k = 0; k < Math.Min(n, 100); k++) { if (k > 0) Thread.Sleep(30); MouseClickAt(Button(a.Length > 0 ? a[0] : "left")); }
            } else if (cmd == "down" || cmd == "up") Press(Button(arg), cmd == "up");
            else if (cmd == "scroll" && int.TryParse(arg, out x)) Native.mouse_event(0x800, 0, 0, unchecked((uint)(x * 120)), UIntPtr.Zero);
            else {
                int type = Array.IndexOf(new[] { "open", "key", "text", "cmd", "media" }, cmd);
                if (cmd == "sound") type = 7;
                if (cmd == "obs") type = 8;
                if (type >= 0 && arg != "") Run(new Binding { type = type, value = arg });
            }
        }
    }
    // "repeat N" в первой строке повторяет всю цепочку
    void StartChain(string text) {
        var lines = new List<string>(text.Trim().Split('\n')); int n = 1;
        if (lines[0].StartsWith("repeat ") && int.TryParse(lines[0].Substring(7), out n)) lines.RemoveAt(0);
        var all = new List<string>(); for (int i = 0; i < Math.Max(1, Math.Min(n, 1000)); i++) all.AddRange(lines);
        Chain(all.ToArray(), 0, gen);
    }

    string SavePoint(string slot) {
        if (slot == "") { int n = 1; while (c.points.ContainsKey(n.ToString())) n++; slot = n.ToString(); }
        var at = Cursor.Position; c.points[slot] = at.X + " " + at.Y; Save();
        Copy(c.points[slot]); tray.ShowBalloonTip(1200, L.T("Точка ", "Point ", "Точка ") + slot + L.T(" сохранена", " saved", " збережено"), c.points[slot] + L.T(" (скопировано)", " (copied)", " (скопійовано)"), ToolTipIcon.Info);
        return slot;
    }
    static void Copy(string text) { try { Clipboard.SetText(text); } catch (Exception ex) { Program.Log("буфер: " + ex.Message); } }
    void Go(string slot) {
        string v; if (!c.points.TryGetValue(slot, out v)) return;
        var a = v.Split(' '); Native.SetCursorPos(int.Parse(a[0]), int.Parse(a[1]));
    }

    void StopAll() { gen++; if (clicker != null) { clicker.Dispose(); clicker = null; } }
    // значение: кнопка|интервал мс|сколько раз (0 = пока не остановят)
    void AutoClick(string v) {
        if (clicker != null) { clicker.Dispose(); clicker = null; tray.ShowBalloonTip(800, "MyDeck", L.T("Автокликер выключен", "Autoclicker off", "Автоклікер вимкнено"), ToolTipIcon.Info); return; }
        var p = v.Split('|'); int ms = 100, count = 0, done = 0;
        if (p.Length > 1) int.TryParse(p[1], out ms);
        if (p.Length > 2) int.TryParse(p[2], out count);
        clicker = new System.Windows.Forms.Timer { Interval = Math.Max(20, ms) };
        clicker.Tick += (s, e) => { MouseClickAt(Button(p[0])); if (count > 0 && ++done >= count) { clicker.Dispose(); clicker = null; } };
        clicker.Start();
        tray.ShowBalloonTip(1000, L.T("Автокликер включён", "Autoclicker on", "Автоклікер увімкнено"), L.T("Стоп: та же клавиша или Ctrl+Alt+S", "Stop: same key or Ctrl+Alt+S", "Стоп: та сама клавіша або Ctrl+Alt+S"), ToolTipIcon.Info);
    }

    // Запись кликов мыши в виде цепочки
    RecBar bar; System.Windows.Forms.Timer watch; DateTime toggled = DateTime.MinValue; bool escArmed, comboArmed;
    static bool Held(int vk) { return (Native.GetAsyncKeyState(vk) & 0x8000) != 0; }
    bool Ignored(Point at) {
        if (bar != null && bar.Bounds.Contains(at)) return true;
        var title = new StringBuilder(64); Native.GetWindowText(Native.GetAncestor(Native.WindowFromPoint(at), 2), title, 64);
        return title.ToString() == "MyDeck";
    }
    // запасной путь: опрашиваем клавиши сами, если сообщение горячей клавиши не дошло
    void Watch() {
        bool esc = Held(0x1B), combo = Held(0x11) && Held(0x12) && Held('R');
        if (!esc) escArmed = true;
        if (!combo) comboArmed = true;
        if ((esc && escArmed) || (combo && comboArmed)) ToggleRecord();
    }
    void ToggleRecord() {
        if ((DateTime.Now - toggled).TotalMilliseconds < 600) return; // одно нажатие ловят оба способа
        toggled = DateTime.Now;
        Program.Log(recording ? "запись кликов: стоп" : "запись кликов: старт");
        if (recording) {
            recording = false; Native.UnhookWindowsHookEx(hook); watch.Dispose(); bar.Close(); bar = null; Sfx.Play(1320, 990, 660);
            if (rec.Count > 0) Copy(string.Join("\n", rec.ToArray()));
            tray.ShowBalloonTip(1500, L.T("Запись остановлена", "Recording stopped", "Запис зупинено"), L.T("Шаги скопированы в буфер", "Steps copied to clipboard", "Кроки скопійовано в буфер"), ToolTipIcon.Info); return;
        }
        rec.Clear(); recTime = DateTime.MinValue; hookProc = MouseHook;
        hook = Native.SetWindowsHookEx(14, hookProc, Native.GetModuleHandle(null), 0);
        recording = hook != IntPtr.Zero;
        if (recording) {
            escArmed = comboArmed = false;
            bar = new RecBar(L.T("● Запись кликов. Стоп: Esc или клик сюда", "● Recording. Stop: Esc or click here", "● Запис кліків. Стоп: Esc або клік сюди"), ToggleRecord);
            bar.Show();
            watch = new System.Windows.Forms.Timer { Interval = 40 }; watch.Tick += (s, e) => Watch(); watch.Start();
            Sfx.Play(660, 990, 1320);
        }
        tray.ShowBalloonTip(1500, recording ? L.T("Идёт запись кликов", "Recording clicks", "Триває запис кліків") : L.T("Запись не запустилась", "Recording failed", "Запис не запустився"), L.T("Стоп: Esc или Ctrl+Alt+R", "Stop: Esc or Ctrl+Alt+R", "Стоп: Esc або Ctrl+Alt+R"), ToolTipIcon.Info);
    }
    IntPtr MouseHook(int code, IntPtr w, IntPtr l) {
        int m = w.ToInt32();
        if (code >= 0 && m > 0x200 && m <= 0x20A && rec.Count < 500) {
            var at = new Point(Marshal.ReadInt32(l, 0), Marshal.ReadInt32(l, 4));
            if (Ignored(at)) return Native.CallNextHookEx(hook, code, w, l);
            int b = m <= 0x202 ? 0 : m <= 0x205 ? 1 : 2; string name = new[] { "left", "right", "middle" }[b];
            bool down = m == 0x201 || m == 0x204 || m == 0x207, up = m == 0x202 || m == 0x205 || m == 0x208;
            if (down || m == 0x20A) {
                if (recTime != DateTime.MinValue) rec.Add("wait " + (int)Math.Min(10000, (DateTime.Now - recTime).TotalMilliseconds));
                rec.Add("move " + at.X + " " + at.Y);
            }
            if (down) downAt = at;
            if (up) {
                if (Math.Abs(at.X - downAt.X) + Math.Abs(at.Y - downAt.Y) < 6) rec.Add("click " + name);
                else { rec.Add("down " + name); rec.Add("wait 100"); rec.Add("move " + at.X + " " + at.Y); rec.Add("wait 100"); rec.Add("up " + name); }
            }
            if (m == 0x20A) rec.Add("scroll " + (short)(Marshal.ReadInt32(l, 8) >> 16) / 120);
            if (up || m == 0x20A) recTime = DateTime.Now;
        }
        return Native.CallNextHookEx(hook, code, w, l);
    }

    void Run(Binding b) {
        try {
            string v = b.value;
            if (b.type == 0) Process.Start(v);
            else if (b.type == 1) {
                if (v.IndexOfAny(new[] { '^', '%', '{' }) >= 0 || v.StartsWith("+")) { SendKeys.SendWait(v); return; } // старый формат
                var keys = new List<byte>(); foreach (var n in v.Split('+')) keys.Add(Vk(n.Trim()));
                foreach (var k in keys) Tap(k, false);
                Thread.Sleep(60); // OBS и игры не замечают мгновенное нажатие
                keys.Reverse(); foreach (var k in keys) Tap(k, true);
            } else if (b.type == 2) {
                var sb = new StringBuilder();
                foreach (char ch in v) sb.Append("+^%~(){}[]".IndexOf(ch) >= 0 ? "{" + ch + "}" : ch.ToString());
                SendKeys.SendWait(sb.ToString());
            } else if (b.type == 3) Process.Start(new ProcessStartInfo("cmd.exe", "/c " + v) { CreateNoWindow = true, UseShellExecute = false });
            else if (b.type == 4) { int i = Array.IndexOf(Media, v); if (i >= 0) { Tap(MediaVk[i], false); Tap(MediaVk[i], true); } }
            else if (b.type == 6) StartChain(v);
            else if (b.type == 9) {
                var p = v.Split('|'); if (p.Length < 2) return;
                if (p[0] == "save") lastPoint = SavePoint(p[1]); else { Go(p[1]); if (p[0] == "goclick") MouseClickAt(0); }
            } else if (b.type == 10) AutoClick(v);
            else if (b.type == 7) { if (player != null) player.Stop(); player = new System.Media.SoundPlayer(v.Trim('"')); player.Play(); }
            else if (b.type == 8) {
                var p = v.Split(new[] { '|', ':' }, 2); string req = p[0].Trim(), arg = p.Length > 1 ? p[1] : "";
                ThreadPool.QueueUserWorkItem(_ => {
                    try { Obs.Do(c, req, arg); }
                    catch (Exception ex) { Program.Log("OBS: " + ex.GetBaseException().Message); BeginInvoke((Action)(() => tray.ShowBalloonTip(3000, L.T("OBS не выполнил команду", "OBS command failed", "OBS не виконав команду"), ex.GetBaseException().Message, ToolTipIcon.Error))); }
                });
            }
            else if (b.type == 5 && c.profiles.ContainsKey(v)) { c.profile = v; Save(); tray.ShowBalloonTip(1500, "MyDeck", L.T("Профиль: ", "Profile: ", "Профіль: ") + v, ToolTipIcon.Info); }
        } catch (Exception ex) { Program.Log("действие: " + ex.Message); tray.ShowBalloonTip(3000, L.T("MyDeck: не получилось", "MyDeck: action failed", "MyDeck: не вийшло"), ex.Message, ToolTipIcon.Error); }
    }
}

// Клиент obs-websocket 5 (встроен в OBS 28+)
class Obs : IDisposable {
    readonly ClientWebSocket ws = new ClientWebSocket();
    readonly CancellationTokenSource cts = new CancellationTokenSource(4000);
    readonly JavaScriptSerializer json = new JavaScriptSerializer();
    public static int Port(Config c) { return c.obsPort > 0 ? c.obsPort : 4455; }
    static string Hash(string s) { using (var h = SHA256.Create()) return Convert.ToBase64String(h.ComputeHash(Encoding.UTF8.GetBytes(s))); }

    Obs(Config c) {
        ws.ConnectAsync(new Uri("ws://127.0.0.1:" + Port(c)), cts.Token).Wait();
        var hello = (Dictionary<string, object>)Receive()["d"];
        var id = new Dictionary<string, object> { { "rpcVersion", 1 }, { "eventSubscriptions", 0 } };
        if (hello.ContainsKey("authentication")) {
            var a = (Dictionary<string, object>)hello["authentication"];
            id["authentication"] = Hash(Hash(Secret.Open(c.obsPassword) + (string)a["salt"]) + (string)a["challenge"]);
        }
        Send(1, id);
        if (Convert.ToInt32(Receive()["op"]) != 2) throw new Exception("OBS не принял подключение");
    }
    void Send(int op, object d) {
        var bytes = Encoding.UTF8.GetBytes(json.Serialize(new { op, d }));
        ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, cts.Token).Wait();
    }
    Dictionary<string, object> Receive() {
        var buf = new byte[8192]; var all = new MemoryStream();
        while (true) {
            var t = ws.ReceiveAsync(new ArraySegment<byte>(buf), cts.Token); t.Wait();
            if (t.Result.MessageType == WebSocketMessageType.Close) throw new Exception("OBS закрыл соединение, проверьте пароль");
            all.Write(buf, 0, t.Result.Count);
            if (t.Result.EndOfMessage) return json.Deserialize<Dictionary<string, object>>(Encoding.UTF8.GetString(all.ToArray()));
        }
    }
    Dictionary<string, object> Request(string type, object data) {
        Send(6, new { requestType = type, requestId = "1", requestData = data });
        var d = (Dictionary<string, object>)Receive()["d"];
        var st = (Dictionary<string, object>)d["requestStatus"];
        if (!(bool)st["result"]) throw new Exception(st.ContainsKey("comment") ? (string)st["comment"] : "код " + st["code"]);
        return d.ContainsKey("responseData") ? (Dictionary<string, object>)d["responseData"] : null;
    }
    public static void Do(Config c, string req, string arg) {
        using (var o = new Obs(c))
            o.Request(req, req == "SetCurrentProgramScene" ? (object)new { sceneName = arg } : req == "ToggleInputMute" ? (object)new { inputName = arg } : new { });
    }
    static List<string> Names(Dictionary<string, object> r, string list, string field) {
        var res = new List<string>();
        foreach (Dictionary<string, object> item in (System.Collections.IEnumerable)r[list]) res.Add((string)item[field]);
        return res;
    }
    public static object Lists(Config c) {
        try {
            using (var o = new Obs(c)) {
                var scenes = Names(o.Request("GetSceneList", new { }), "scenes", "sceneName"); scenes.Reverse();
                return new { scenes, inputs = Names(o.Request("GetInputList", new { }), "inputs", "inputName"), error = "" };
            }
        } catch (Exception ex) { return new { scenes = new string[0], inputs = new string[0], error = ex.GetBaseException().Message }; }
    }
    public void Dispose() {
        try { ws.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", cts.Token).Wait(); } catch (Exception) { }
        ws.Dispose(); cts.Dispose();
    }
}

// Всплывающая подсказка, не забирающая фокус у игры
class Osd : Form {
    readonly Label text = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.White, Font = new Font("Segoe UI", 15), AutoEllipsis = true };
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 1300 };
    public Osd() {
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; TopMost = true;
        BackColor = Color.FromArgb(34, 20, 72); Opacity = 0.92; Size = new Size(320, 60); Controls.Add(text);
        timer.Tick += (s, e) => { timer.Stop(); Hide(); };
    }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x08000000 | 0x80 | 0x20 | 0x8; return p; } }
    public void Pop(string s) {
        var a = Screen.PrimaryScreen.WorkingArea; Location = new Point(a.X + (a.Width - Width) / 2, a.Bottom - Height - 40);
        text.Text = s; timer.Stop(); Show(); timer.Start();
    }
}

// Короткие сигналы генерируются в памяти, файлы не нужны
static class Sfx {
    public static bool Off;
    static SoundPlayer player;
    public static void Play(params int[] notes) {
        if (Off) return;
        const int rate = 22050; int len = rate * 7 / 100, bytes = len * notes.Length * 2;
        var m = new MemoryStream(); var w = new BinaryWriter(m);
        w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16);
        w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
        w.Write(Encoding.ASCII.GetBytes("data")); w.Write(bytes);
        foreach (var f in notes) for (int i = 0; i < len; i++) w.Write((short)(Math.Sin(2 * Math.PI * f * i / rate) * 6000 * Math.Min(1.0, Math.Min(i, len - i) / 200.0)));
        m.Position = 0; player = new SoundPlayer(m); player.Play();
    }
}
// Плашка записи поверх окон, не забирает фокус
class RecBar : Form {
    public RecBar(string text, Action stop) {
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; Size = new Size(440, 44);
        var a = Screen.PrimaryScreen.WorkingArea; Location = new Point(a.X + (a.Width - Width) / 2, a.Top + 8);
        var b = new Label { Dock = DockStyle.Fill, Text = text, TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.FromArgb(200, 30, 50), ForeColor = Color.White, Cursor = Cursors.Hand };
        b.Click += (s, e) => stop(); Controls.Add(b);
    }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x08000000 | 0x80 | 0x8; return p; } }
}
static class L {
    public static string Lang = "ru";
    public static string T(string ru, string en, string uk) { return Lang == "ru" ? ru : Lang == "uk" ? uk : en; }
}
static class Secret {
    public static string Protect(string s) { return "dpapi:" + Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(s), null, DataProtectionScope.CurrentUser)); }
    public static string Open(string s) {
        if (string.IsNullOrEmpty(s)) return "";
        try { return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(s.Substring(6)), null, DataProtectionScope.CurrentUser)); }
        catch (Exception) { return ""; } // конфиг перенесён с другого ПК: пароль нужно ввести заново
    }
}
static class Program {
    static readonly string LogFile = AppDomain.CurrentDomain.BaseDirectory + "log.txt";
    public static void Log(string t) { try {
        if (File.Exists(LogFile) && new FileInfo(LogFile).Length > 1000000) File.Delete(LogFile); File.AppendAllText(LogFile, DateTime.Now.ToString("s") + " " + t + Environment.NewLine); } catch (Exception) { } }
    public static void Fail(object e) { Log("ОШИБКА: " + e); MessageBox.Show(e.ToString(), "MyDeck: ошибка"); }
    [STAThread] static void Main(string[] args) {
        try {
            bool first, created;
            using (var m = new Mutex(true, "MyDeck2", out first)) {
                var show = new EventWaitHandle(false, EventResetMode.AutoReset, "MyDeck2Show", out created);
                if (!first) { show.Set(); return; }
                Log("старт");
                Native.SetProcessDPIAware(); // иначе координаты мыши врут при масштабе 125-150%
                Application.EnableVisualStyles();
                Application.ThreadException += (s, e) => Fail(e.Exception);
                new Engine(Array.IndexOf(args, "--tray") < 0, show);
                Application.Run();
            }
        } catch (Exception ex) { Fail(ex); }
    }
}
