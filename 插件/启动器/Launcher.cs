// 开屏启动器：点它，动画先出来，Claude 在后面加载，动画完了再露出来。不改 Claude 的任何文件，不开机自启。
// 动画放完它就退；另外在后面留一小份，管窗口里的半边脸（见 Side.cs），Claude 退出它也退出；桌宠（见 Pet.cs）也跟着出来，在她的右键菜单里可以关掉。
//   1 立刻铺一层和动画开头一样深的底（盖住桌面和 Claude 窗口）
//   2 用 Edge 打开 play.html，标题栏和边框推到屏幕外，正好铺满；页面说“画好了”才露出来，一直压在最上面
//     （不用 Edge 自己的全屏：全屏的 Edge 不让别人把它置顶，Claude 的窗口一出来就会盖住动画）
//   3 同时打开 Claude；动画关掉、Claude 的窗口也出来了，深色底才淡出去
// 套餐：从 ~/.claude.json 里只看套餐名、额度开没开、哪些模型算额度，写在页面网址的 # 后面，不联网、不存下来。
// 出任何岔子（没有 Edge、页面打不开、太久没动静）都直接打开 Claude，不会卡住。
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Claude 开屏")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]

static class Win {
  public delegate bool Each(IntPtr h, IntPtr l);
  [StructLayout(LayoutKind.Sequential)] public struct Box { public int L, T, R, B; }
  [DllImport("user32.dll")] public static extern bool EnumWindows(Each cb, IntPtr l);
  [DllImport("user32.dll")] public static extern bool EnumChildWindows(IntPtr h, Each cb, IntPtr l);
  [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
  [DllImport("user32.dll")] public static extern bool IsHungAppWindow(IntPtr h);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out Box b);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll", SetLastError = true)] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int t, uint f);
  [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
  public static bool Pinned(IntPtr h) { return (GetWindowLong(h, -20) & 8) != 0; }                  // 是不是“始终置顶”
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool AttachThreadInput(uint a, uint b, bool on);
  [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
  [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();
  [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint a, bool i, uint pid);
  [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
  [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int f, StringBuilder s, ref int n);
  [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int n);
  public static string Text(IntPtr h) { var s = new StringBuilder(300); GetWindowText(h, s, 300); return s.ToString(); }
  public static string Class(IntPtr h) { var s = new StringBuilder(200); GetClassName(h, s, 200); return s.ToString(); }
  public static uint Pid(IntPtr h) { uint p; GetWindowThreadProcessId(h, out p); return p; }
  public static bool Cloaked(IntPtr h) { int v; return DwmGetWindowAttribute(h, 14, out v, 4) == 0 && v != 0; }
  static readonly Dictionary<uint, string> paths = new Dictionary<uint, string>();
  public static string PathOf(uint pid) {
    string p; if (paths.TryGetValue(pid, out p)) return p;
    p = ""; var h = OpenProcess(0x1000, false, pid);
    if (h != IntPtr.Zero) { var s = new StringBuilder(1024); int n = 1024; if (QueryFullProcessImageName(h, 0, s, ref n)) p = s.ToString(); CloseHandle(h); }
    paths[pid] = p; return p;
  }
  public static void Focus(IntPtr h) {
    var f = GetForegroundWindow(); if (f == h || h == IntPtr.Zero) return;
    uint a = f == IntPtr.Zero ? 0 : GetWindowThreadProcessId(f, IntPtr.Zero), me = GetCurrentThreadId();
    if (a != 0 && a != me) AttachThreadInput(me, a, true);
    SetForegroundWindow(h);
    if (a != 0 && a != me) AttachThreadInput(me, a, false);
  }
  [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, IntPtr zero);
}

/** Claude 的窗口是不是用显卡画的。电脑里有显卡不等于它在用：它内置的浏览器不认的显卡（虚拟机里的就是），照样只用处理器画，背景里的动画会定住、侧栏是实心的 */
static class Engine {
  [DllImport("ntdll.dll")] static extern int NtQueryInformationProcess(IntPtr h, int what, IntPtr to, int size, out int need);
  [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint a, bool i, uint pid);
  [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
  /** 某个程序是带着什么参数开起来的 */
  static string Args(uint pid) {
    var h = OpenProcess(0x1000, false, pid); if (h == IntPtr.Zero) return ""; int need = 0; var to = IntPtr.Zero;
    try { NtQueryInformationProcess(h, 60, IntPtr.Zero, 0, out need); if (need <= 0 || need > 1 << 20) return ""; to = Marshal.AllocHGlobal(need); if (NtQueryInformationProcess(h, 60, to, need, out need) != 0) return ""; return Marshal.PtrToStringUni(Marshal.ReadIntPtr(to, IntPtr.Size), Marshal.ReadInt16(to) / 2) ?? ""; }
    finally { if (to != IntPtr.Zero) Marshal.FreeHGlobal(to); CloseHandle(h); }
  }
  /** 1 用显卡，0 没用，-1 还没开起来 */
  public static int Smooth() {
    bool seen = false; foreach (var p in Process.GetProcessesByName("claude")) { if (Win.PathOf((uint)p.Id).IndexOf("\\WindowsApps\\Claude_", StringComparison.OrdinalIgnoreCase) < 0) continue; var s = Args((uint)p.Id); if (s.IndexOf("--type=renderer") < 0) continue; seen = true; if (s.IndexOf("--disable-gpu-compositing") >= 0) return 0; }
    return seen ? 1 : -1;
  }
}

[ComImport, Guid("2e941141-7f97-4756-ba1d-9decde894a3d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IActivate { [PreserveSig] int ActivateApplication([MarshalAs(UnmanagedType.LPWStr)] string id, [MarshalAs(UnmanagedType.LPWStr)] string args, int options, out uint pid); }
[ComImport, Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C")] class Activator_ { }

class Splash : Form {
  const string AppId = "Claude_pzs8sxrjxfjjc!Claude", Title = "开屏动画", Ready = "播放中";
  static readonly IntPtr Above = new IntPtr(-1);
  static bool again;                                          // 只重播，不去开 Claude
  static string fake;                                          // 检查时用别的程序顶替 Claude
  static readonly StringBuilder log = new StringBuilder();
  static readonly Stopwatch clock = Stopwatch.StartNew();
  readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
  readonly Label say = new Label();
  string zoned = "";                                         // 在海报上改过的时区
  string pick; bool sure;                                     // 在半边脸那页点过的模型；sure：套餐里没有，但确认过要用
  IntPtr page, app; Process edge; int step; long doneAt = -1, appAt = -1, fadeAt = -1, startAt = 4000, stuck; bool started;

  public static bool Entered; public static Point Entry;      // 动画最后点了“进入”：点在哪儿（桌宠从那儿开一道裂隙出来）
  static void Note(string s) { log.AppendLine(clock.ElapsedMilliseconds + " " + s); }
  static bool IsApp(IntPtr h) {
    if (!Win.IsWindowVisible(h) || Win.Cloaked(h)) return false;
    Win.Box b; Win.GetWindowRect(h, out b);
    if (!Win.IsIconic(h) && (b.R - b.L < 400 || b.B - b.T < 300)) return false;
    var p = Win.PathOf(Win.Pid(h));
    return fake != null ? string.Equals(p, fake, StringComparison.OrdinalIgnoreCase) : p.IndexOf("\\WindowsApps\\Claude_", StringComparison.OrdinalIgnoreCase) >= 0;
  }
  static IntPtr Find(Predicate<IntPtr> ok) { var r = IntPtr.Zero; Win.EnumWindows((h, l) => { if (ok(h)) { r = h; return false; } return true; }, IntPtr.Zero); return r; }
  /** 让网页那一块正好铺满屏幕：标题栏推到屏幕上面去，左右下各多出一点，圆角和边框就看不见了 */
  bool placed;
  void Place() {
    var body = IntPtr.Zero; Win.EnumChildWindows(page, (h, l) => { if (Win.Class(h) == "Chrome_RenderWidgetHostHWND") { body = h; return false; } return true; }, IntPtr.Zero);
    Win.Box w, c; if (body == IntPtr.Zero || !Win.GetWindowRect(page, out w) || !Win.GetWindowRect(body, out c) || c.R - c.L < 200) return;
    const int m = 12; var b = Bounds; int left = c.L - w.L + m, top = c.T - w.T, right = w.R - c.R + m, bottom = w.B - c.B + m;
    Win.SetWindowPos(page, IntPtr.Zero, b.X - left, b.Y - top, b.Width + left + right, b.Height + top + bottom, 0x414);
    placed = true; Note("placed, title bar " + top + "px off screen");
  }
  /** 从上到下必须是 动画、深色底、Claude */
  int raised;
  bool InOrder() {
    if (!Win.Pinned(page) || !Win.Pinned(Handle)) return false;
    var first = IntPtr.Zero; var me = Handle; Win.EnumWindows((h, l) => { if (h == page || h == me) { first = h; return false; } return true; }, IntPtr.Zero); return first == page;
  }
  void Raise() {
    if (InOrder()) return;
    Win.SetWindowPos(Handle, Above, 0, 0, 0, 0, 0x13); Win.SetWindowPos(page, Above, 0, 0, 0, 0, 0x13);
    if (++raised < 6) Note("raised, order ok=" + InOrder());
  }
  static bool IsPage(IntPtr h) { return Win.IsWindowVisible(h) && Win.Class(h) == "Chrome_WidgetWin_1" && Win.Text(h).StartsWith(Title); }

  static void OpenApp() {
    if (again) return;
    if (fake != null) { Process.Start(fake); return; }
    try { Process.Start(new ProcessStartInfo(Application.ExecutablePath, "/side") { UseShellExecute = false }); } catch (Exception) { }      // 半边脸：开屏还盖着的时候就在后面准备好，一收就在
    var t = new Thread(() => {
      int hr = -1;
      try { uint pid; hr = ((IActivate)new Activator_()).ActivateApplication(AppId, null, 0, out pid); } catch (Exception) { }
      if (hr != 0) try { Process.Start("explorer.exe", "shell:AppsFolder\\" + AppId); } catch (Exception) { }
    });
    t.SetApartmentState(ApartmentState.STA); t.Start();
  }

  Splash() {
    Text = "Claude"; FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual; ShowInTaskbar = false; TopMost = true;
    BackColor = Color.FromArgb(11, 12, 21); Bounds = Screen.FromPoint(Cursor.Position).Bounds; Opacity = 0.999; KeyPreview = true;
    say.Text = "正在打开 Claude…"; say.ForeColor = Color.FromArgb(214, 178, 120); say.Font = new Font("Microsoft YaHei UI", 12f); say.AutoSize = true; say.Visible = false;
    Controls.Add(say);
    KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) { if (!started) { started = true; OpenApp(); } step = 2; if (doneAt < 0) doneAt = clock.ElapsedMilliseconds; fadeAt = fadeAt < 0 ? clock.ElapsedMilliseconds : fadeAt; } };
    timer.Interval = 50; timer.Tick += (s, e) => Tick();
    Shown += (s, e) => { Note("dark screen"); say.Location = new Point((Width - say.Width) / 2, (int)(Height * .62)); OpenPage(); timer.Start(); };
  }
  protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x80; return c; } }      // 不在任务栏里占位置

  static readonly string[] Models = { "haiku", "sonnet", "opus", "fable" };
  static object Get(object o, string k) { var d = o as Dictionary<string, object>; object v; return d != null && d.TryGetValue(k, out v) ? v : null; }
  /** 套餐里没有的模型，写成 #plan=Pro&no=fable。和插件里 plan.ts 是同一套规矩；读不到就什么都不标 */
  static string PlanHash() {
    try {
      var file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude.json");
      var all = new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 200 }.DeserializeObject(File.ReadAllText(file, Encoding.UTF8));
      var who = Get(all, "oauthAccount"); var type = Get(who, "organizationType") as string; if (type == null) return "";
      var kind = type.StartsWith("claude_") ? type.Substring(7) : type; object flags = null;
      var slots = Get(all, "clientDataCacheSlots") as Dictionary<string, object>;
      if (slots != null) foreach (var s in slots.Values) { flags = Get(Get(s, "data"), "cedar_lagoon"); if (flags != null) break; }
      var extra = new List<string>();
      foreach (var m in Models) if (flags != null ? true.Equals(Get(flags, "claude-" + m)) : m == "fable" && (kind == "pro" || kind == "free")) extra.Add(m);
      if (extra.Count == 0) return "";
      return "#plan=" + Uri.EscapeDataString(kind.Length > 0 ? char.ToUpperInvariant(kind[0]) + kind.Substring(1) : "") + (true.Equals(Get(who, "hasExtraUsageEnabled")) ? "&paid=" : "&no=") + string.Join(",", extra.ToArray());
    } catch (Exception) { return ""; }
  }

  void OpenPage() {
    var here = AppDomain.CurrentDomain.BaseDirectory; var html = Path.Combine(here, "play.html"); string exe = null;
    foreach (var root in new[] { "ProgramFiles(x86)", "ProgramFiles", "LOCALAPPDATA" }) { var p = Path.Combine(Environment.GetEnvironmentVariable(root) ?? "", @"Microsoft\Edge\Application\msedge.exe"); if (exe == null && File.Exists(p)) exe = p; }
    if (exe == null || !File.Exists(html)) { Note("no edge or no page"); GiveUp(); return; }
    var b = Bounds;
    var hash = PlanHash(); if (hash != "") Note("plan " + hash); hash += (hash == "" ? "#tz=" : "&tz=") + Clock.Text;      // 天色按哪个时区走
    var args = "--app=\"" + new Uri(html).AbsoluteUri + hash + "\" --window-position=" + b.X + "," + b.Y + " --window-size=" + b.Width + "," + b.Height
      + " --user-data-dir=\"" + Path.Combine(Path.GetTempPath(), "sunflower-startup-edge") + "\" --no-first-run --no-default-browser-check --disable-sync --disable-extensions --hide-crash-restore-bubble"
      + " --disable-features=CalculateNativeWinOcclusion,Translate,msEdgeWelcomePage --disable-background-timer-throttling --disable-renderer-backgrounding --ignore-gpu-blocklist";      // 最后这个：Edge 平时不认虚拟机的显卡，只用处理器画，一秒二十来格；认了是五十多格
    try { edge = Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = false }); } catch (Exception e) { Note("edge failed " + e.Message); GiveUp(); }
  }
  /** 把选的模型写下来，插件在打开后的第一个会话里用它 */
  void Hand() {
    if (pick == null || again) return;
    var file = fake != null ? Path.Combine(Path.GetTempPath(), "sunflower-startup-pick.json") : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude", "sunflower-startup.json");
    try { File.WriteAllText(file, "{\"model\":\"" + pick + "\",\"at\":" + (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds + (sure ? ",\"sure\":true}" : "}")); Note("picked " + pick); } catch (Exception e) { Note("pick not saved " + e.Message); }
  }
  void GiveUp() { if (!started) { started = true; OpenApp(); Note("open app (no animation)"); } step = 2; doneAt = clock.ElapsedMilliseconds; }

  void Tick() {
    long t = clock.ElapsedMilliseconds;
    if (!started && t >= startAt) { started = true; Note("open app"); OpenApp(); }
    if (app == IntPtr.Zero || !Win.IsWindow(app)) { app = Find(IsApp); if (app != IntPtr.Zero) { appAt = t; Note("app window is there"); } }

    if (step == 0) {                                            // 等页面画好第一帧，这时候深色底还盖着
      if (page == IntPtr.Zero) page = Find(IsPage);
      if (page != IntPtr.Zero && !placed) Place();
      if (page != IntPtr.Zero && placed && Win.Text(page).EndsWith(Ready)) {
        Raise(); Win.Focus(page); step = 1; if (!started) startAt = Math.Min(startAt, t + 400); Note("animation on screen");
      } else if (t > 15000) { Note("page never got ready"); try { if (edge != null && !edge.HasExited) edge.Kill(); } catch (Exception) { } GiveUp(); }
    } else if (step == 1) {                                     // 正在放：Claude 的窗口冒出来也压在下面
      if (!Win.IsWindow(page) || !Win.IsWindowVisible(page)) { Entry = Cursor.Position; Entered = true; Note("animation closed"); Hand(); step = 2; doneAt = t; TopMost = true; Win.SetWindowPos(Handle, Above, 0, 0, 0, 0, 0x13); Activate(); }
      else {
        Raise();
        var part = Win.Text(page).Split(new[] { " · " }, StringSplitOptions.None); if (part.Length == 3 && Array.IndexOf(Models, part[1].TrimEnd('!')) >= 0) { pick = part[1].TrimEnd('!'); sure = part[1].EndsWith("!"); }
        double tz; if (part.Length == 3 && part[1].StartsWith("tz=") && part[1] != zoned && double.TryParse(part[1].Substring(3), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out tz)) { zoned = part[1]; Clock.Zone = tz; Note("zone " + Clock.Text); }
        var f = Win.GetForegroundWindow(); if (f != page && f != IntPtr.Zero && f == app) { Win.Focus(page); Note("kept focus"); }
        if (!Win.IsHungAppWindow(page)) stuck = t; else if (t - stuck > 20000) { stuck = t; Note("page stopped answering"); try { edge.Kill(); } catch (Exception) { } }      // 不限时：只有点「Claude」才往下走。真卡死二十秒才收
      }
    } else {                                                    // 收场：Claude 的窗口出来了，深色底才淡出去
      if (fadeAt < 0) {
        if (again || app != IntPtr.Zero && t - appAt > 700 || t - doneAt > 30000) { fadeAt = t; say.Visible = false; Note("reveal"); }
        else if (t - doneAt > 600) say.Visible = true;
      } else {
        timer.Interval = 15; var k = (t - fadeAt) / 420.0;
        if (k >= 1) { timer.Stop(); Hide(); if (app != IntPtr.Zero) Win.Focus(app); Note("done"); Close(); } else Opacity = 0.999 * (1 - k * k * (3 - 2 * k));
      }
    }
  }

  /** 侧栏那一条（见 Side.cs）：/side 马上回来，自己在后面留一份；已经有一份就不再开 */
  static int SideMain(string[] a) {
    int done = 0; try { if (a.Length > 1 && a[1] == "full") done = 4; else if (a[0] == "/side" && Engine.Smooth() == 1) done = 3; } catch (Exception) { }      // full 是新版插件问的：整张脸都由这里画
    bool first; using (var one = new Mutex(false, "sunflower-side")) {
      try { first = one.WaitOne(0); } catch (AbandonedMutexException) { first = true; }
      if (!first) return done;
      if (a[0] == "/side") { one.ReleaseMutex(); try { Process.Start(new ProcessStartInfo(Application.ExecutablePath, "/side-run") { UseShellExecute = true }); if (Pet.ComesAlong) Process.Start(new ProcessStartInfo(Application.ExecutablePath, "/pet-run") { UseShellExecute = true }); } catch (Exception) { return 1; } return done; }      // 走系统外壳：不带走插件那边的管道，插件不用等它
      try { Environment.CurrentDirectory = AppDomain.CurrentDomain.BaseDirectory; } catch (Exception) { }      // 插件开它时在会话的文件夹里，一直占着的话，那个文件夹就删不掉、改不了名
      Win.SetProcessDPIAware(); int life = 0; if (a.Length > 1) int.TryParse(a[1], out life);
      Side side = null; try { side = new Side(IsApp, life); Application.Run(side); } catch (Exception e) { if (side != null) side.Log.AppendLine(e.ToString()); }
      try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "sunflower-side.log"), DateTime.Now + "\r\n" + (side == null ? "" : side.Log.ToString())); } catch (Exception) { }
      one.ReleaseMutex(); return 0;
    }
  }

  /** 桌宠（见 Pet.cs）：/pet 叫她出来，/pet auto 是跟着 Claude 出来（她设成不跟就不来），/pet off 收起来。已经在的话不再开一个，/pet 她会挥挥手答应 */
  static int PetMain(string[] a) {
    string how = a.Length > 1 ? a[1] : ""; bool made; if (how == "auto" && !Pet.ComesAlong) return 0;
    using (var off = new EventWaitHandle(false, EventResetMode.AutoReset, "sunflower-pet-off", out made)) using (var here = new EventWaitHandle(false, EventResetMode.AutoReset, "sunflower-pet-here", out made)) using (var one = new Mutex(false, "sunflower-pet")) {
      bool first; try { first = one.WaitOne(0); } catch (AbandonedMutexException) { first = true; } if (!first) { if (how == "off") off.Set(); else if (a[0] == "/pet" && how == "") here.Set(); return 0; } if (how == "off") { one.ReleaseMutex(); return 0; }
      if (a[0] == "/pet") { one.ReleaseMutex(); try { Process.Start(new ProcessStartInfo(Application.ExecutablePath, "/pet-run") { UseShellExecute = true }); } catch (Exception) { return 1; } return 0; }
      try { Environment.CurrentDirectory = AppDomain.CurrentDomain.BaseDirectory; } catch (Exception) { } off.Reset(); here.Reset();
      while (Pet.SplashOn()) if (off.WaitOne(300)) { one.ReleaseMutex(); return 0; }      // 开屏动画还在放：等它放完、进了对话窗口才出来，免得抢它的处理器
      Win.SetProcessDPIAware(); Application.EnableVisualStyles(); int life = 0; if (a.Length > 1) int.TryParse(a[1], out life); Pet pet = null; string said = ""; try { pet = new Pet(IsApp, off, here, life); Application.Run(pet); } catch (Exception e) { said = e.ToString(); }
      try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "sunflower-pet.log"), DateTime.Now + "\r\n" + (pet == null ? "" : pet.Log.ToString()) + said); } catch (Exception) { }
      one.ReleaseMutex(); return 0;
    }
  }

  /** /gpu：Claude 的窗口是用显卡画的退 0，不是退 3。/side：把后面那一份开起来；背景里的动作归它放退 0，归应用自己放退 3 */
  [STAThread] static int Main(string[] a) {
    if (a.Length > 0 && a[0] == "/gpu") { try { return Engine.Smooth() == 1 ? 0 : 3; } catch (Exception) { return 3; } }
    if (a.Length > 0 && a[0].StartsWith("/side")) return SideMain(a);
    if (a.Length > 0 && a[0].StartsWith("/pet")) return PetMain(a);
    Run(a); return 0;
  }
  static void Run(string[] a) {
    if (a.Length > 1 && a[0] == "/test") { fake = Path.GetFullPath(a[1]); Clock.Kept = Path.Combine(Path.GetTempPath(), "sunflower-clock-test.json"); }
    again = a.Length > 0 && a[0] == "/now"; bool come = false;
    bool first; using (new Mutex(true, fake != null ? "sunflower-startup-test" : "sunflower-startup-launcher", out first)) {
      if (!first) return;
      Win.SetProcessDPIAware(); Application.EnableVisualStyles();
      come = !again && fake == null;
      if (!again && Find(IsApp) != IntPtr.Zero) { OpenApp(); Thread.Sleep(1500); }      // Claude 已经开着：直接切过去，不放
      else try { Application.Run(new Splash()); } catch (Exception e) { Note(e.ToString()); OpenApp(); }
      if (come && Splash.Entered) try { File.WriteAllText(Pet.PortalFile, Splash.Entry.X + " " + Splash.Entry.Y); } catch (Exception) { }      // 先记下，再放开那把锁：等着的桌宠一醒就看得到
      try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "sunflower-startup.log"), DateTime.Now + "\r\n" + log); } catch (Exception) { }
    }
    // 桌宠：从桌面图标进来的，动画放完、进了对话窗口才叫她（已经在的话这一下什么也不做）
    if (come && Pet.ComesAlong) try { Process.Start(new ProcessStartInfo(Application.ExecutablePath, "/pet-run") { UseShellExecute = true }); } catch (Exception) { }
  }
}
