// 桌宠：Q 版的 C02 站在任务栏上。
//   · 她自己：眨眼、头发轻轻飘、看你的鼠标；隔几秒就去任务栏上别的地方走走，要不就歪歪头、左右看看、伸个懒腰；五分钟没人碰电脑就打瞌睡
//   · 你：来回摸头，点一下，拎起来放到别处，松手她会掉下来；放在屏幕边上就露半个身子；右键有菜单
//   · Claude：在写，她就看书；写完了，挥挥手说是哪个会话；要你点头，也叫你一声。听的是插件记下的 ~/.claude/sunflower-news.json
//   · 全屏看视频、打游戏、放开屏动画时她自己躲开
//   · 换模型：跳到输入框上方那堆石头上把剑拔走，见 Sword.cs
// 动作是画好的关键姿势、主机显卡补出中间帧（Reel.cs），怎么画在 Stage.cs，窗口在 Perch.cs。不联网，不开机自启，设置在 ~/.claude/sunflower-pet.json
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

/** 弹簧：慢慢跟到要去的地方，带一点点过头 */
class Soft {
  public double V, S; readonly double f, z; public Soft(double times, double damp) { f = times * 2 * Math.PI; z = damp; }
  public double To(double goal, double dt) { int n = Math.Max(1, (int)Math.Ceiling(dt / .008)); double h = dt / n; for (int i = 0; i < n; i++) { S += (f * f * (goal - V) - 2 * z * f * S) * h; V += S * h; } return V; }
  public bool Moving(double much) { return Math.Abs(S) > much; }
}

partial class Pet : ApplicationContext {
  [StructLayout(LayoutKind.Sequential)] struct Touched { public int Size; public uint At; }
  [StructLayout(LayoutKind.Sequential)] struct Msg { public IntPtr H; public uint M; public IntPtr W, L; public uint T; public Point P; public uint X; }
  [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref Touched t);
  [DllImport("user32.dll")] static extern bool PeekMessage(out Msg m, IntPtr h, uint a, uint b, uint how);
  [DllImport("user32.dll")] static extern uint MsgWaitForMultipleObjectsEx(uint n, IntPtr list, uint ms, uint what, uint how);
  [DllImport("user32.dll")] static extern bool GetCursorPos(out Point p);
  [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
  [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
  [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
  [DllImport("user32.dll")] static extern bool SystemParametersInfo(int what, int a, out bool on, int c);
  [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
  [DllImport("kernel32.dll")] static extern bool SetProcessWorkingSetSize(IntPtr p, IntPtr a, IntPtr b);

  // ── 设置 ──
  static readonly double[] Tall = { 240, 320, 430 }; static readonly string[] TallName = { "小", "中", "大" };
  int size = 1; bool top = true, stroll = true, link = true, with = true; double homeX = double.NaN;
  readonly string home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude"); static string Kept { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude", "sunflower-pet.json"); } }
  static Dictionary<string, object> ReadAll(string f) { using (var s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (var r = new StreamReader(s)) return new JavaScriptSerializer().DeserializeObject(r.ReadToEnd()) as Dictionary<string, object>; }
  /** 开屏动画是不是正在放：放的时候她不加载、不露面 */
  public static bool SplashOn() { Mutex m; try { if (!Mutex.TryOpenExisting("sunflower-startup-launcher", out m)) return false; } catch (Exception) { return false; } m.Dispose(); return true; }
  /** 要不要和 Claude 一起出来 */
  public static bool ComesAlong { get { try { object v; var d = ReadAll(Kept); return d == null || !d.TryGetValue("with", out v) || !(v is bool) || (bool)v; } catch (Exception) { return true; } } }
  void Load() {
    try { var d = ReadAll(Kept); if (d == null) return; object v; if (d.TryGetValue("size", out v)) size = Math.Max(0, Math.Min(2, Convert.ToInt32(v))); if (d.TryGetValue("top", out v)) top = (bool)v; if (d.TryGetValue("stroll", out v)) stroll = (bool)v; if (d.TryGetValue("link", out v)) link = (bool)v; if (d.TryGetValue("with", out v)) with = (bool)v; if (d.TryGetValue("x", out v) && v != null) homeX = Convert.ToDouble(v); } catch (Exception) { }
  }
  void Save() { if (IsTest) return; try { File.WriteAllText(Kept, new JavaScriptSerializer().Serialize(new Dictionary<string, object> { { "size", size }, { "top", top }, { "stroll", stroll }, { "link", link }, { "with", with }, { "x", double.IsNaN(homeX) ? null : (object)Math.Round(homeX) } })); } catch (Exception) { } }

  // ── 台子 ──
  const double Left_ = 452, Right_ = 452, Up_ = 1500, Down_ = 26, Tallness = 831;      // 脚底中间到窗口四边多少个单位（人高 831）：拎起来晃、跳起来、把剑举过头顶都够
  readonly Perch perch = new Perch("Claude 桌宠"); readonly Word word; readonly double dpi; Stage stage; readonly Reel reel = new Reel(); readonly Poses pose; double k; int wide, high;
  readonly Stopwatch clock = Stopwatch.StartNew(); readonly Random dice = new Random(); readonly EventWaitHandle off, here; readonly Func<IntPtr, bool> isApp; bool over, hidden; long last; readonly int life;
  public static bool IsTest; public static Func<Point> Hand; public static Action<Pet> Peek; public static Rectangle Yard; public static string Ear; public readonly StringBuilder Log = new StringBuilder();      // 检查时用：假的鼠标、每一格叫一声、假的屏幕、假的那份记录
  void Note(string s) { if (Log.Length > 12000) Log.Remove(0, 5000); Log.AppendLine(clock.ElapsedMilliseconds + " " + s); }

  /** isApp：哪个窗口算 Claude；life：最多活多少毫秒，检查时用 */
  public Pet(Func<IntPtr, bool> isApp, EventWaitHandle off, EventWaitHandle here, int life) {
    this.isApp = isApp; this.off = off; this.here = here; this.life = life; pose = new Poses(reel); using (var g = Graphics.FromHwnd(IntPtr.Zero)) dpi = g.DpiX / 96; word = new Word(dpi); if (!IsTest) Load(); SystemParametersInfo(0x1042, 0, out calm, 0); calm = !calm;
    Dress(); var main = Screen.PrimaryScreen.WorkingArea; var a = Room(new Point(double.IsNaN(homeX) ? main.Right - 10 : (int)homeX, main.Bottom - 10)); room = a; if (double.IsNaN(homeX)) homeX = a.Right - 330 * k; if (homeX > a.Left + 88 * k && homeX < a.Right - 88 * k || homeX < a.Left - 8 || homeX > a.Right + 8) homeX = Keep(homeX); fx = homeX;      // 上回放在屏幕边上的，这回还在边上
     ground = a.Bottom; fy = ground - 46 * k; vy = 0; state = Do.Fall; hello = true;
    TakePortal(); word.Hit = () => { Bring(asker); saying = -1; }; perch.Told += Hear; perch.Veto = () => menuOpen && OnMenu(Cur()); Application.Idle += Idle; ThreadExit += (s, e) => { over = true; timer.Stop(); Application.Idle -= Idle; reel.Clear(); Unfilm(); if (greeted) Greet("gone"); Unrack(); if (board != null) board.Dispose(); if (stage != null) stage.Dispose(); word.Dispose(); perch.Dispose(); };
    timer.Interval = 400; timer.Tick += (s, e) => { if (hidden || menuOpen) Frame(); }; timer.Start(); Wake();
  }
  readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer(); bool calm, menuOpen;
  void Wake() { perch.BeginInvoke((Action)(() => { })); }
  void Idle(object s, EventArgs e) { Msg m; while (!over && !PeekMessage(out m, IntPtr.Zero, 0, 0, 0)) { try { Frame(); } catch (Card.Fault x) { Note(x.Message); Unstage(); if (++falls > 6) { Quit(); return; } Rest(600); } catch (Exception x) { Note(x.ToString()); if (++falls > 6) { Quit(); return; } Rest(300); } } }
  int falls; static void Rest(int ms) { if (ms > 0) MsgWaitForMultipleObjectsEx(0, IntPtr.Zero, (uint)ms, 0x4FF, 4); }
  void Quit() { over = true; timer.Stop(); ExitThread(); }
  void Unstage() { Unrack(); moves.Clear(); ghost = shown = null; blend = 1; if (filmTex != null) { Card.Free(filmTex); filmTex = null; filmAt = -1; } reel.Clear(); if (stage != null) { stage.Dispose(); stage = null; } }
  // 小东西（花瓣、星、z、影子）：四样，跟着大小缩好装在一张拼图里
  Bitmap small; readonly Dictionary<string, RectangleF> marks = new Dictionary<string, RectangleF>();
  /** 照现在的大小把图备好 */
  void Dress() {
    k = Tall[size] * dpi / Tallness; reel.Scale = k * Tallness / reel.Figure; moves.Fit(k * Tallness); ghost = shown = null; blend = 1; wide = (int)Math.Ceiling((Left_ + Right_) * k); high = (int)Math.Ceiling((Up_ + Down_) * k); Unstage();
    var from = new Dictionary<string, RectangleF>(); foreach (var line in Face.Text("spritemap").Split('\n')) { var a = line.Trim().Split(' '); if (a.Length < 5) continue; Func<int, float> n = i => float.Parse(a[i], CultureInfo.InvariantCulture); from[a[0]] = new RectangleF(n(1), n(2), n(3), n(4)); }
    double z = k / 1.3; using (var src = Face.Art("sprites")) { if (small != null) small.Dispose(); int w = (int)Math.Ceiling(src.Width * z) + 8, h = (int)Math.Ceiling(src.Height * z) + 8; small = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb); marks.Clear(); using (var g = Graphics.FromImage(small)) { g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy; g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality; g.DrawImage(src, new RectangleF(0, 0, (float)(src.Width * z), (float)(src.Height * z)), new RectangleF(0, 0, src.Width, src.Height), GraphicsUnit.Pixel); } foreach (var kv in from) marks[kv.Key] = new RectangleF((float)(kv.Value.X * z), (float)(kv.Value.Y * z), (float)(kv.Value.Width * z), (float)(kv.Value.Height * z)); }
  }
  const int Quads = 32;
  void Seat() {
    if (stage != null) return; var order = new ushort[Quads * 6]; for (int n = 0; n < Quads; n++) for (int j = 0; j < 6; j++) order[n * 6 + j] = (ushort)(n * 4 + new[] { 0, 1, 2, 1, 3, 2 }[j]);
    stage = new Stage(); stage.Open(perch.Handle, wide, high, small, Quads * 4, order); Note("card " + stage.Name + " " + wide + "x" + high);
    GC.Collect(); GC.WaitForPendingFinalizers(); try { SetProcessWorkingSetSize(Process.GetCurrentProcess().Handle, new IntPtr(-1), new IntPtr(-1)); } catch (Exception) { }
  }

  // ── 她在哪儿、在干什么 ──
  enum Do { Stand, Walk, Held, Fall, Peek, Portal, Fly, Leap, Pull }
  Do state; double clockT, since, fx, fy, vx, vy, ground, walkTo; Rectangle room; string act; bool hello, reading, inBook, mirrored; double sleep, fade, quiet = 6;      // fx,fy 脚底中间在屏幕的哪儿
  // 出场：放“爬出裂隙”那段视频（Film.cs），脚落在任务栏上。riftT 是放了几秒，-1 是没在出场；出场时窗口铺满整块屏幕
  double riftT = -1, flyVx, flyVy, waveAt = -1, cross, filmScale; Rectangle full; Film film; Card.Tex filmTex; int filmAt = -1; DateTime portalSeen; public static string PortalFile = Path.Combine(Path.GetTempPath(), "sunflower-portal.txt");
  public double RiftT { get { return riftT; } } public int FilmAt { get { return filmAt; } }
  readonly Soft lean = new Soft(1.5, .34); double pivotX, pivotY, hopT = -1, hopHigh, hopY, hops, blinkAt = 1.6, swayAt = 8, bitAt, pageAt = 5; string looking = "base", wanting = "base"; double wantingFor; Cell shown;
  readonly List<Bit> bits = new List<Bit>(); readonly Dictionary<Bit, double[]> flying = new Dictionary<Bit, double[]>();
  public string State { get { return state + (act == null ? "" : " " + act) + (reading ? " reading" : "") + (sleep > 0 ? " asleep" : "") + (hidden ? " hidden" : ""); } } public double AtX { get { return fx; } } public double AtY { get { return fy; } } public double Ground { get { return ground; } } public Stage Board { get { return stage; } } public double K { get { return k; } } public bool Reads { get { return inBook && (pose.At == "book1" || clip == "read"); } } public string Words { get { return word.Now; } } public Perch Pane { get { return perch; } }
  public string Clip_ { get { return clip; } } public string Frame_ { get { return clip != null ? clip + "/" + ClipAt : pose.Frame(); } } public float[] Points { get { return points; } } public List<int[]> Parts { get { return parts; } } public double Lean { get { return lean.V; } } public double PivotX { get { return pivotX; } } public double PivotY { get { return pivotY; } } public int Bits { get { return bits.Count; } } public Reel Frames { get { return reel; } }

  static Rectangle Room(Point p) { return Yard.Width > 0 ? Yard : Screen.FromPoint(p).WorkingArea; }
  double Keep(double x) { double m = 150 * k; return Math.Max(room.Left + m, Math.Min(room.Right - m, x)); }
  static double Ease(double t) { t = t < 0 ? 0 : t > 1 ? 1 : t; return t * t * (3 - 2 * t); }
  double Roll(double a, double b) { return a + dice.NextDouble() * (b - a); }
  void Go(Do to) { state = to; since = 0; }
  /** 要做一个动作。姿势图会顺着路走过去，做到一半换别的也是原路退回来 */
  public void Play(string name) {
    if (clip == "read" && state == Do.Stand) { act = after = name; inBook = false; looking = wanting = "base"; if (!clipOut) Leave(); clipRate = asked || name == "pat" || name == "march" ? 4 : 1.7; return; }      // 手里有书：先合上收好，再做别的
    if (Turning && clipBack && state == Do.Stand) { act = after = name; clipRate = asked || name == "pat" ? 3 : 1.8; return; }      // 正转回来：转正了再做
    if (clip == name && state == Do.Stand && !clipOut && ClipAt < moves[name].Count * .6) { act = name; after = null; asked = clipGo = false; return; }      // 正在做的就是这个，不从头再来
    act = name; after = null; bool now_ = asked; asked = false; quiet = Pause_(); inBook = false; looking = wanting = "base"; if (clip == name) source = ""; clip = null; if (Run_(name == "call" && !moves.Has("call") ? "wave" : name)) { if (now_ && clip == "stretch") clipT = 5 / moves[clip].Fps; if (name == "call" && clip == "wave") { hops = 2; hopT = 0; hopHigh = 26; } return; }
    switch (name) {
      case "march": act = null; asked = false; March(walkWant); break;
      case "wave": pose.Start().Then("wave1").Then("wave2", .04).Then("wave3", .03).Then("wave2", .03).Then("wave3", .03).Then("wave2", .04).Then("wave1").Then("base"); break;
      case "call": pose.Start().Then("wave1", 0, 1.3).Then("wave2", 0, 1.3).Then("wave3", 0, 1.3).Then("wave2", 0, 1.3).Then("wave3", 0, 1.3).Then("wave2", 0, 1.3).Then("wave3", 0, 1.3).Then("wave2", 0, 1.3).Then("wave1").Then("base"); hops = 2; hopT = 0; hopHigh = 26; break;
      case "hop": pose.Start().Then("land", .02).Then("jump", .16).Then("land", .02).Then("base"); hops = 1; hopT = -.09; hopHigh = 34; break;
      case "stretch": pose.Start().Then("base", 0, 3).Then("stretch", 1.0).Then("base"); break;      // 从打瞌睡里醒来先快点抬头
      case "tilt": if (Run_(dice.NextDouble() < .5 && moves.Has("lookR") ? "lookR" : "lookL")) { stay = 1.6; break; } pose.Start().Then(dice.NextDouble() < .5 ? "lookL" : "lookR", 1.3).Then("base"); break;
      case "right": if (Run_("lookR")) stay = 1.6; else act = null; break;
      case "around": if (Run_("lookL")) { stay = 1.6; if (moves.Has("lookR")) after = "right"; break; } pose.Start().Then("lookL", .7).Then("base", .1).Then("lookR", .7).Then("base"); break;
      case "shake": pose.Start().Then("shut", .3).Then("base", .14).Then("shut", .18).Then("base"); break;
      case "glance": pose.Start().Then("base", 1.2); break;
      case "pat": pose.Start().Then("happy", 1e9); break;
      default: act = null; break;
    }
  }

  // ── 鼠标 ──
  bool pressed; Point downAt, mouse, mouseWas; double mvx, mvy, movedAt = -99, rubAt = -99, rubbed; int rubs, rubWay; string over_;
  long shutAt = -9999; Rectangle menuAt;
  /** 菜单开着、刚关的那一下，点的都算点菜单，不算点她：落在哪一项上就做哪一项 */
  bool ForMenu(string what) {
    if (!menuOpen && clock.ElapsedMilliseconds - shutAt > 160 || what == "menu") return false; pressed = false;
    if (what == "down" && menu != null && menuAt.Contains(Cur())) { var c = Cur(); foreach (ToolStripItem i in menu.Items) { var it = i as ToolStripMenuItem; if (it != null && !it.HasDropDownItems && it.Bounds.Contains(c.X - menuAt.X, c.Y - menuAt.Y)) { if (menu.Visible) menu.Close(); it.PerformClick(); break; } } }
    return true;
  }
  /** 她听见了什么，记下来：出了毛病看得到 */
  void Jot(string s) { Note(s + " | " + State + " " + Frame_); if (!IsTest) try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "sunflower-pet.log"), DateTime.Now + "\r\n" + Log); } catch (Exception) { } }
  void Hear(string what) {
    if (what == "elsewhere" || what == "esc") { if (menuOpen && (what == "esc" || !OnMenu(Cur()))) menu.Close(what == "esc" ? ToolStripDropDownCloseReason.Keyboard : ToolStripDropDownCloseReason.AppClicked); return; }
    Jot("mouse " + what + (menuOpen ? " (menu open)" : "")); if (ForMenu(what)) return;
    if (riftT >= 0 || state == Do.Leap || state == Do.Pull) return; if (what == "down") { pressed = true; downAt = mouse = Cur(); } else if (what == "twice") { pressed = false; Bring(null); }
    else if (what == "up") { if (!pressed) return; pressed = false; if (state == Do.Held) Drop(); else Poke(); } else if (what == "menu") Menu();
  }
  static Point Cur() { if (Hand != null) return Hand(); Point p; GetCursorPos(out p); return p; }
  /** 点了一下 */
  void Poke() {
    if (sleep > 0) { Rouse(); return; } var on = over_ ?? ""; quiet = Pause_(); if (state == Do.Peek) { Out(); return; } if (state == Do.Walk) Halt();
    if (on == "head") { rubAt = clockT + .55; Petals(3); if (act != "pat") Play("pat"); } else { asked = true; Play("wave"); }      // 点一下就挥手，不先跳；看书时先飞快收好书
  }
  void Lift() {
    if (state == Do.Peek || sleep > 0) sleep = 0; Go(Do.Held); act = after = then = null; inBook = false; perch.Grab = true; pivotX = Math.Max(-120, Math.Min(150, (downAt.X - fx) / k)); pivotY = Math.Max(-816, Math.Min(-60, (downAt.Y - fy) / k)); mvx = mvy = 0; bits.Clear(); flying.Clear(); if (!Run_("held")) pose.Start().Then("held", 1e9, 1.5); hopT = -1; mirrored = false;
  }
  /** 松手：绕着刚才捏的地方歪着的，换成绕着脚，人不能跳一下 */
  void Drop() {
    perch.Grab = false; double a = lean.V * Math.PI / 180; fx += (pivotX - (pivotX * Math.Cos(a) - pivotY * Math.Sin(a))) * k; fy += (pivotY - (pivotX * Math.Sin(a) + pivotY * Math.Cos(a))) * k; pivotX = 0; pivotY = 0;
    vx = Math.Max(-1500, Math.Min(1500, mvx)); vy = Math.Max(-1100, Math.Min(1300, mvy)); room = Room(new Point((int)fx, (int)Math.Min(fy - 300 * k, fy))); ground = room.Bottom; Go(Do.Fall); quiet = Pause_();
  }
  /** 从屏幕边上出来 */
  void Out() { homeX = fx < room.Left + room.Width / 2 ? room.Left + 260 * k : room.Right - 260 * k; Save(); March(homeX); }
  void Rouse() { if (sleep <= 0) return; sleep = 0; Play("stretch"); }
  static bool IsSideways(string p) { return p == "side" || p == "walkA1" || p == "walkA" || p == "walkB" || p == "sideR" || p == "walkAR1" || p == "walkAR" || p == "walkBR"; }
  void March(double to) {
    walkTo = Keep(to); if (Math.Abs(walkTo - fx) < 20) { Halt(); return; } if (Strides(walkTo > fx)) { Stride(walkTo); return; } Go(Do.Walk); clip = null; act = null; inBook = false; looking = wanting = "base";
    bool right = walkTo > fx, own = reel.Has("sideR"); mirrored = right && !own; if (!moves.Has("walkR")) { hops = 1; hopT = 0; hopHigh = 12; }      // 只有关键姿势的时候，转身带个小跳盖过去
    if (right && own) pose.Loop("walkAR", "sideR", "walkBR", "sideR"); else pose.Loop("walkA", "side", "walkB", "side");
  }
  void Halt() { if (Face_()) return; if (state == Do.Walk && !moves.Has("walkR")) { hops = 1; hopT = 0; hopHigh = 12; } if (clip == "walkR" || clip == "walkL") { pose.Snap(clip == "walkR" && !mirrored ? "sideR" : "side"); clip = null; source = ""; mirrored = false; } Go(Do.Stand); pose.Start().Then("base"); quiet = Pause_(); }

  // ── 从裂隙里出来 ──
  /** 开屏点了“进入”以后，启动器把点的地方记在一个小文件里；二十秒内算数，只认一次 */
  void TakePortal() {
    try { if (!File.Exists(PortalFile)) return; var w = File.GetLastWriteTimeUtc(PortalFile); if (w == portalSeen || (DateTime.UtcNow - w).TotalSeconds > 20) return; portalSeen = w; var a = File.ReadAllText(PortalFile).Trim().Split(' '); Enter(int.Parse(a[0]), int.Parse(a[1])); } catch (Exception) { }
  }
  /** 在屏幕的 px 那一列放出场视频：裂隙撕开、她爬出来落到任务栏上，然后蹦回老位置。没有视频就照平常落下来 */
  public void Enter(int px, int py) {
    if (!Film.Exists || riftT >= 0) return; var sc = Yard.Width > 0 ? Yard : Screen.FromPoint(new Point(px, py)).Bounds; full = sc; room = Room(new Point(px, py)); ground = room.Bottom;
    Unfilm(); film = new Film(); filmScale = k * Tallness / film.Figure; double big = Math.Max(filmScale, Math.Min(filmScale * 2, 1.15)); fx = Math.Max(sc.Left + film.FeetX * big * .8, Math.Min(sc.Right - (film.W - film.FeetX) * big * .8, px));      // 出场是平常的两倍大，超过原视频太多会糊，封顶 fy = ground;
    if (double.IsNaN(homeX)) homeX = room.Right - 330 * k; homeX = Keep(homeX);
    riftT = 0; cross = 0; filmAt = -1; Go(Do.Portal); act = null; reading = false; inBook = false; sleep = 0; hopT = -1; mirrored = false; hello = false; pivotX = pivotY = 0; bits.Clear(); flying.Clear(); waveAt = -1; fade = 1; pose.Snap("base"); perch.Lift(true); quiet = 9;
  }
  void Unfilm() { if (film != null) { film.Dispose(); film = null; } if (filmTex != null) { Card.Free(filmTex); filmTex = null; } if (stage != null) stage.Film = null; }
  /** 出场这一段走到哪儿了 */
  void Rift() {
    if (riftT < 0) return;
    if (state == Do.Portal) {
      if (film == null || film.Failed) { Stand_(); return; }
      int at; if (filmAt < 0 && film.Take(0, out at) == null) return;      // 头一帧解出来才开始走时间
      riftT += dt; if (riftT >= (film.Count - 1.0) / film.Fps) { cross += dt / .18; if (cross >= 1) Stand_(); }
    } else if (state == Do.Fly) {
      double g = 2700 * k / .385; flyVy += g * dt; fy += flyVy * dt; fx += flyVx * dt;
      if (fy >= ground && flyVy > 0) { fy = ground; fx = homeX; Go(Do.Stand); pose.Start().Then("land", .12).Then("base"); act = "land"; waveAt = clockT + .42; Petals(4); for (int i = 0; i < 6; i++) Fly("spark", Roll(-200, 200), Roll(-120, -10), 0, Roll(-30, -8), Roll(.3, .6), Roll(.5, .9)); }
    } else { riftT = -1; perch.Lift(top); }
  }
  /** 视频放完，换成她本人：离老位置远就蹦回去，近就原地挥手 */
  void Stand_() {
    cross = 1; Unfilm();
    if (Math.Abs(fx - homeX) > 90 * k) { double g = 2700 * k / .385; flyVy = -Math.Sqrt(2 * g * 230 * k); double time = -2 * flyVy / g; flyVx = (homeX - fx) / time; Go(Do.Fly); pose.Snap("jump"); Petals(3); }
    else { homeX = fx; Go(Do.Stand); waveAt = clockT + .3; }
  }

  // ── 飘着的小东西 ──
  void Petals(int n) { for (int i = 0; i < n; i++) Fly("petal", Roll(-130, 140), Roll(-816, -716), Roll(-46, 46), Roll(-74, -24), Roll(.34, .52), Roll(1.3, 2)); }
  void Fly(string kind, double x, double y, double sx, double sy, double big, double lives) { if (bits.Count > 18) return; var b = new Bit { Kind = kind, X = x, Y = y, Size = big, Turn = kind == "petal" ? Roll(0, 360) : kind == "zed" ? -8 : Roll(-10, 10) }; bits.Add(b); flying[b] = new[] { sx, sy, 0, lives, big, Roll(-90, 90), Roll(0, 6) }; }
  void Drift(double dt) {
    for (int i = bits.Count - 1; i >= 0; i--) {
      var b = bits[i]; var m = flying[b]; m[2] += dt; double u = m[2] / m[3]; if (u >= 1) { bits.RemoveAt(i); flying.Remove(b); continue; }
      if (b.Kind == "petal") { m[1] += 60 * dt; b.X += (m[0] + Math.Sin(m[2] * 3 + m[6]) * 30) * dt; b.Y += m[1] * dt; b.Turn += m[5] * dt; b.Alpha = Math.Min(1, m[2] / .15) * (1 - Ease((u - .6) / .4)); }
      else if (b.Kind == "zed") { b.X += (m[0] + Math.Sin(m[2] * 1.6 + m[6]) * 10) * dt; b.Y += m[1] * dt; b.Size = m[4] * (.6 + .5 * u); b.Alpha = Math.Min(1, m[2] / .4) * (1 - Ease((u - .55) / .45)); }
      else { double s = Math.Sin(Math.PI * u); b.X += m[0] * dt; b.Y += m[1] * dt; b.Size = m[4] * (.3 + .8 * s); b.Turn += 26 * dt; b.Alpha = s; }
    }
  }

  // ── 画一格 ──
  double dt = 1 / 60.0; bool busy; long chore; double smooth = 1 / 60.0; readonly float[] points = new float[Quads * 4 * Stage.Stride]; readonly List<int[]> parts = new List<int[]>(); int quads;
  void Vertex(int at, double x, double y, double u, double v, double a) { points[at] = (float)x; points[at + 1] = (float)y; points[at + 2] = (float)u; points[at + 3] = (float)v; points[at + 4] = points[at + 5] = points[at + 6] = 1; points[at + 7] = (float)a; }
  /** 一张小图，摆在离脚底中间 (x,y)（单位），不跟着身子转 */
  void Sprite(string kind, double x, double y, double size, double turn, double alpha, double foot, double base_) {
    RectangleF q; if (quads >= Quads || alpha <= .003 || !marks.TryGetValue(kind, out q)) return; int at = quads * 4 * Stage.Stride; double half = q.Width / 2 * size, tall = q.Height / 2 * size, c = Math.Cos(turn * Math.PI / 180), s = Math.Sin(turn * Math.PI / 180);
    for (int j = 0; j < 4; j++) { double u = j % 2 * 2 - 1, v = j / 2 * 2 - 1, px = u * half, py = v * tall; Vertex(at + j * Stage.Stride, foot + x * k + px * c - py * s, base_ + y * k + px * s + py * c, q.X + (u + 1) / 2 * q.Width, q.Y + (v + 1) / 2 * q.Height, alpha); }
    parts.Add(new[] { quads * 6, 6, 0 }); quads++;
  }
  /** 她这张画摆在窗口里：局部坐标（离脚底多远，像素）→ 窗口坐标；hop 往上、绕 pivot 歪 lean 度 */
  void Place(double lx, double ly, out double x, out double y) {
    if (mirrored) lx = -lx; double a = lean.V * Math.PI / 180, px = pivotX * k, py = pivotY * k, c = Math.Cos(a), s = Math.Sin(a), dx = lx - px, dy = ly - py;
    x = footX + px + dx * c - dy * s; y = footY + py + dx * s + dy * c + hopY * k;
  }
  double footX, footY;
  void Draw() {
    bool wide_ = riftT >= 0, playing = wide_ && state == Do.Portal; footX = wide_ ? fx - full.X : Math.Round(Left_ * k); footY = wide_ ? fy - full.Y : Math.Round(Up_ * k); quads = 0; parts.Clear(); double high_ = Math.Max(Math.Max(0, -hopY), clip == "hop" && shown != null ? -(shown.Y + shown.H) / k : 0), shade = state == Do.Held || state == Do.Pull ? 0 : Math.Max(0, 1 - (ground - fy) / (150 * k)), me = playing ? cross : veiled ? 0 : 1;
    Sprite("shade", 0, 2, 1 - .3 * Math.Min(1, high_ / 60), 0, shade * me * (1 - .75 * Math.Min(1, high_ / 90)), footX, footY);
    if (playing && film != null) Movie(1 - cross);
    Cell a_, b_; double u_; Choose(out a_, out b_, out u_); double in_ = Ease(blend), off_ = ghost != null ? gap * (1 - in_) : 0; if (ghost != null && blend < 1) { stage.Ghost = ghost.Tex; Put_(ghost, me, 4, -gap * in_); } stage.Figure = a_.Tex; Put_(a_, me * (ghost != null ? in_ : 1), 1, off_); if (b_ != null) { stage.Next = b_.Tex; Put_(b_, me * u_ * (ghost != null ? in_ : 1), 3, off_); } shown = a_;
    foreach (var b in bits) Sprite(b.Kind, b.X, b.Y, b.Size, b.Turn, b.Alpha, footX, footY);
  }
  /** 出场视频现在放多大（屏幕像素对视频像素）：先是两倍大；她从裂隙里出来落地的那半秒多（约第 3 秒起）绕着脚底缩回平常大小 */
  public double FilmScale { get { double big = Math.Max(filmScale, Math.Min(filmScale * 2, 1.15)); return big + (filmScale - big) * Ease((riftT - 2.85) / .65); } }
  public double RestScale { get { return filmScale; } }
  /** 出场视频的这一帧：脚底对在 (footX, footY)；头 0.18 秒从裂隙中心张开，不是凭空出现 */
  void Movie(double alpha) {
    int want = Math.Min(film.Count - 1, (int)(riftT * film.Fps)), got; var px = film.Take(want, out got); if (filmTex == null) { filmTex = stage.Make(film.W, film.H, 4, false); if (px == null) return; }
    if (px != null && got != filmAt) { stage.Fill(filmTex, px); filmAt = got; } if (filmAt < 0 || quads >= Quads) return; stage.Film = filmTex;
    double s = FilmScale, open = Ease(riftT / .18), cx = film.W * .5, cy = film.H * .46; int at = quads * 4 * Stage.Stride;
    for (int j = 0; j < 4; j++) { double u = (j % 2) * film.W, v = (j / 2) * film.H, x = cx + (u - cx) * open, y = cy + (v - cy) * Math.Min(1, open * 1.6 + .2); Vertex(at + j * Stage.Stride, footX + (x - film.FeetX) * s, footY + (y - film.FeetY) * s, u, v, alpha); }
    parts.Add(new[] { quads * 6, 6, 2 }); quads++;
  }
  /** 鼠标点在她身上哪儿："head"、"body"，点空了回 null。x,y 是窗口里的坐标 */
  public string Hit(double x, double y) {
    if (shown == null) return null; double a = -lean.V * Math.PI / 180, px = pivotX * k, py = pivotY * k, c = Math.Cos(a), s = Math.Sin(a), dx = x - footX - px, dy = y - footY - hopY * k - py, lx = px + dx * c - dy * s, ly = py + dx * s + dy * c; double sx = mirrored ? -lx : lx;
    int u = (int)Math.Floor(sx - shown.X), v = (int)Math.Floor(ly - shown.Y); if (u < 0 || v < 0 || u >= shown.W || v >= shown.H || shown.Alpha[v * shown.W + u] <= 60) return null; return ly < -470 * k ? "head" : "body";
  }
  void Frame() {
    long now = clock.ElapsedMilliseconds; if (life > 0 && now > life) { Quit(); return; } double took = Math.Min(.05, Math.Max(.001, (now - last) / 1000.0)); last = now; smooth += (took - smooth) * .08; dt = Math.Abs(took - smooth) < .006 ? smooth : took;
    if (now > chore) { chore = now + 180; Chores(now); } if (over) return; Listen(); if (hidden) { if (InScene) Abort(); if (board != null && board.On) { board.Down(); inkStill = false; } if (perch.On) { perch.Down(); word.Follow(0, 0, room, 0, 1); } Rest(350); return; }
    Seat(); Step(); Blade(); Draw(); fade = Math.Min(1, Math.Max(0, fade + (leaving ? -dt / .22 : dt / .28))); stage.Fade = Ease(fade); if (leaving && fade <= 0) { Quit(); return; }
    bool all = riftT >= 0; int ww = all ? full.Width : wide, hh_ = all ? full.Height : high, x = all ? full.X : (int)Math.Round(fx - footX), y = all ? full.Y : (int)Math.Round(fy - footY); stage.Size(ww, hh_); perch.Put(x, y, ww, hh_); stage.Paint(points, parts, 1); InkPaint(); falls = 0;
    var m = Cur(); over_ = pressed || state == Do.Held ? over_ : !all && state != Do.Leap && state != Do.Pull && m.X >= x && m.Y >= y && m.X < x + wide && m.Y < y + high && !leaving ? Hit(m.X - x, m.Y - y) : null; perch.Solid = pressed || over_ != null; if (menuOpen && ((GetAsyncKeyState(1) | GetAsyncKeyState(2) | GetAsyncKeyState(4)) & 0x8000) != 0) Hear("elsewhere"); if (Peek != null) Peek(this); if (over) return;
    double tip = fy + (Math.Min(0, hopY) - Tallness + 2) * k; word.Follow((int)(fx + 10 * k), (int)tip, Room(new Point((int)fx, (int)fy - 40)), saying > 0 && state != Do.Held && !leaving ? 1 : 0, dt); if (saying > 0) saying -= dt;
    if (!busy) Rest((int)Math.Max(1, (sleep > 0 ? 90 : 33) - (clock.ElapsedMilliseconds - now)));
  }

  void Step() {
    clockT += dt; since += dt; double before = fx;
    var m = Cur(); mouseWas = mouse; mouse = m; double far = Math.Abs(m.X - mouseWas.X) + Math.Abs(m.Y - mouseWas.Y); if (far > 0) movedAt = clockT; double q = 1 - Math.Exp(-dt / .05); mvx += ((m.X - mouseWas.X) / dt - mvx) * q; mvy += ((m.Y - mouseWas.Y) / dt - mvy) * q;
    if (pressed && state != Do.Held && Math.Abs(m.X - downAt.X) + Math.Abs(m.Y - downAt.Y) > 6 * dpi) Lift();
    Rub(m); Rift(); if (waveAt > 0 && clockT > waveAt && state == Do.Stand) { waveAt = -1; Play("wave"); }
    double ln = 0;
    if (state == Do.Held) { fx = m.X - pivotX * k; fy = m.Y - pivotY * k; ln = Math.Max(-15, Math.Min(15, mvx / k * .0085)); }
    else if (state == Do.Fall) {
      vy += 2700 * k / .385 * dt; fy += vy * dt; fx += vx * dt; vx *= Math.Exp(-1.5 * dt); double lo = room.Left - 4 * k, hi = room.Right + 4 * k; if (fx < lo && vx < 0) { fx = lo; vx *= -.25; } if (fx > hi && vx > 0) { fx = hi; vx *= -.25; }
      if (fy >= ground && vy >= 0) Land();
    } else if (state == Do.Leap) ln = Leaping();
    else if (state != Do.Portal && state != Do.Fly && state != Do.Pull) { double near = ground - fy; fy = Math.Abs(near) < .6 ? ground : fy + near * (1 - Math.Exp(-dt / .07)); }
    if (state == Do.Walk && Turning) { if (ClipAt >= moves[clip].Out) Set_off(); }
    else if (state == Do.Walk) {
      double way = walkTo < fx ? -1 : 1, rest = Math.Abs(walkTo - fx), slow = Math.Min(1, .35 + rest / (60 * k)); if (Strides(way > 0)) { slow = Math.Min(1, Math.Min(.6 + rest / (90 * k), .6 + Math.Abs(fx - walkFrom) / (90 * k))); if (clip == null) { Run_(way > 0 ? "walkR" : "walkL"); walkFrom = fx; } } double speed = 130 * k * slow; string go = way > 0 || !moves.Has("walkL") ? "walkR" : "walkL"; if (moves.Has(go) && clip != go && IsSideways(pose.At) && (!pose.Moving || IsSideways(pose.From))) { clip = go; clipT = 0; clipOut = false; mirrored = way < 0 && go == "walkR"; source = go; pose.Snap(way > 0 ? "sideR" : "side"); }
      if (clip == go) { clipRate = slow; fx += way * moves[go].Speed * k * slow * dt; } else if (IsSideways(pose.From) && IsSideways(pose.To) || !pose.Moving && IsSideways(pose.At)) fx += way * speed * dt;
      if (rest < 2 || (walkTo - fx) * way < 0) { Halt(); homeX = fx; }
    }
    if (state == Do.Peek) { double w = fx < room.Left + room.Width / 2 ? 1 : -1, edge = w > 0 ? room.Left - 4 * k : room.Right + 4 * k; fx += (edge - fx) * (1 - Math.Exp(-dt / .12)); ln = 9 * w; }

    // 小跳：脚离地画一道弧线
    if (hopT > -1) { hopT += dt; if (hopT >= .36) { if (hops > 1) { hops--; hopT = -.22; } else hopT = -1; } }
    hopY = hopT >= 0 && hopT < .36 ? -hopHigh * 4 * (hopT / .36) * (1 - hopT / .36) : 0;
    lean.To(ln, dt);

    // 摸头：松手一秒后收回
    if (act == "pat") { bitAt -= dt; if (bitAt < 0 && clockT - rubbed < .35) { bitAt = Roll(.28, .55); Petals(1); } if (clockT > rubAt + .9) { act = "unpat"; if (clip == "pat") Leave(); else pose.Start().Then("base"); } }
    // 看书：Claude 在写就捧起来读，隔一会儿翻一页
    bool wantRead = reading && state == Do.Stand && scene != Act_.Seek && sleep <= 0 && (act == null || act == "glance" || act == "pat");
    if (wantRead && act == "pat") { } else if (wantRead) {
      if (!inBook) { inBook = true; if (!Run_("read")) pose.Start().Then("book0").Then("book1", 1e9); pageAt = clockT + Roll(4, 8); }
      else if (clip == null && pageAt < clockT && pose.At == "book1" && !pose.Moving) { pageAt = clockT + Roll(5, 10); pose.Start().Then("book2", .12).Then("book1", 1e9); }
    } else if (inBook && act == null) { inBook = false; if (clip == "read") Leave(); else pose.Start().Then("base"); }
    // 打瞌睡：头慢慢低下去
    if (sleep > 0) { if (sleep < .002 && !Run_("sleep")) pose.Start().Then("sleep", 1e9); sleep += dt; bitAt -= dt; if (sleep > 3 && bitAt < 0) { bitAt = 1.9; Fly("zed", 120, -766, 17, -34, .62, 3); } }

    // 一个动作做完了
    if (worn == "splant") { wornT += dt; if (wornT > .24 && scene != Act_.Part) { worn = null; pose.Snap("land"); pose.Start().Then("base"); act = "land"; } }      // 剑插稳了，松手站起来
    if (act != null && act != "pat" && act != "plant" && pose.Idle && (clip == null || clip == "idle")) act = null;
    // 看鼠标：鼠标在远处左右动，她就扭头看过去
    bool isStill = (state == Do.Stand || state == Do.Peek) && act == null && !inBook && sleep <= 0 && !pressed;
    if (isStill) {
      bool lives = moves.Has("idle") && !calm; var want = "base"; if (lives ? clockT - movedAt < .6 && clockT > glanceAt || looking != "base" && clockT < glanceAt - 7 : clockT - movedAt < 4) { double dx = (m.X - fx) / k; want = dx < -260 ? "lookL" : dx > 260 ? "lookR" : "base"; }
      if (want != wanting) { wanting = want; wantingFor = 0; } wantingFor += dt;
      if (wanting != looking && wantingFor > .25 && moves.Has(looking)) { if (clip == looking) Leave(); looking = "base"; }      // 整段的：先转回正面
      else if (wanting != looking && wantingFor > .25 && moves.Has(wanting) && (clip == null || clip == "idle") && pose.Idle && pose.At == "base") { looking = wanting; glanceAt = clockT + 9; Run_(looking); }
      else if (wanting != looking && wantingFor > .25 && (pose.Idle || pose.At.StartsWith("look"))) { looking = wanting; if (looking != "base") glanceAt = clockT + 9; if (clip == "idle") clip = null; pose.Start().Then(looking, looking == "base" ? 0 : 1e9); }
      if (lives && clip == null && looking == "base" && pose.Idle && pose.At == "base") Run_("idle");
      // 眨眼、头发轻轻飘
      if (clip == null && pose.Idle && pose.At == "base") { if (clockT > blinkAt) { blinkAt = clockT + Roll(2.2, 6.4); pose.Start().Then("shut", .03).Then("base"); } else if (!calm && clockT > swayAt) { swayAt = clockT + Roll(7, 12); pose.Start().Then("sway", .05).Then("base"); } }
    } else { if (act == null && looking != "base" && clip == looking) Leave(); looking = wanting = "base"; if (clip == "idle") clip = null; }
    pose.Step(dt); Advance(); Drift(dt);

    if (state == Do.Stand && !leaving && riftT < 0) Think();
    busy = riftT >= 0 || state != Do.Stand && state != Do.Peek || act != null || blend < 1 || pose.Moving || hopT > -1 || bits.Count > 0 && sleep <= 0 || Math.Abs(lean.S) > .5 || clockT - movedAt < .5 && Math.Abs(m.X - fx) < 700 * k || fade < 1 || leaving || InScene;
  }
  double way_ = 1;
  /** 在她头上来回蹭 */
  void Rub(Point m) {
    if (pressed || over_ != "head" || state == Do.Held || state == Do.Walk) { rubs = 0; return; }
    int step = m.X - mouseWas.X; if (Math.Abs(step) >= 2) { int way = Math.Sign(step); if (way != rubWay) { rubWay = way; if (clockT - rubbed > .7) rubs = 0; rubs++; rubbed = clockT; } } if (rubs < 3 || clockT - rubbed > .7) return;
    rubAt = clockT; if (sleep > 0) sleep = 0; if (act != "pat") Play("pat");
  }
  void Land() {
    double hard = vy / k; fy = ground; if (hard > 1500) { vy = -hard * .13 * k; vx *= .4; return; } vy = 0; if (clip == "held") clip = null;
    double lo = room.Left + 88 * k, hi = room.Right - 88 * k; if (fx < lo || fx > hi) { Go(Do.Peek); homeX = fx; pose.Start().Then("base"); if (hello) { hello = false; Play("wave"); } else Save(); return; }
    bool isFirst = hello; Go(Do.Stand); homeX = fx; if (isFirst) { hello = false; Play("wave"); } else { Save(); pose.Start().Then("land", .12).Then("base"); if (hard > 700) pose.Then("shut", .3).Then("base"); act = "land"; }
  }
  /** 没事的时候想起来做点什么 */
  void Think() {
    var t = new Touched { Size = 8 }; if (GetLastInputInfo(ref t) && !IsTest) { uint idle = (uint)Environment.TickCount - t.At; if (sleep <= 0 && !reading && act == null && idle > 300000) { sleep = .001; bitAt = 2; } else if (sleep > 0 && (idle < 1500 || reading)) Rouse(); }
    if (sleep > 0 || act != null || saying > 0 || pressed || over_ != null || menuOpen || scene != Act_.None || (reading || inBook) && (!stroll || clip != "read")) return; quiet -= dt; if (quiet > 0) return; quiet = Pause_(); double r = dice.NextDouble();
    if (stroll && (r < .6 || idled || reading || inBook)) { idled = false; double to = Somewhere(); March(to); if (clip == "read") clipRate = 1.9; Note("strolls " + (int)fx + " to " + (int)to); }      // 看着书也一样：不慌不忙收好书，换个地方接着看
    else { idled = true; r = dice.NextDouble(); Play(r < .36 ? "tilt" : r < .7 ? "around" : r < .86 ? "hop" : "stretch"); }
  }
  bool idled;                                                      // 刚在原地做过一样：下一样一定是去走走
  /** 歇多久再动。看书的时候歇得久些 */
  double Pause_() { return reading ? Roll(14, 26) : Roll(4, 9); }
  /** 去哪儿：整条任务栏随便挑一处。不停在鼠标跟前，也不停在输入框前面挡字：从它前面走过去可以，三回里最多一回，你正打字就不过去。哪儿都不合适（窗口窄，输入框占满了）才随便停 */
  double Somewhere() {
    double lo = room.Left + 150 * k, wide_ = Math.Max(1, room.Width - 300 * k), body = 300 * k, spare = double.NaN, to = fx; var desk = Desk(); var t = new Touched { Size = 8 }; bool types = !IsTest && GetLastInputInfo(ref t) && (uint)Environment.TickCount - t.At < 2500 && clockT - movedAt > 2.5;
    for (int i = 0; i < 60; i++) {
      to = lo + dice.NextDouble() * wide_; double far = Math.Abs(to - fx); if (far < wide_ * .07 || far > wide_ * .8 || mouse.Y > ground - Tallness * k * 1.3 && Math.Abs(mouse.X - to) < 260 * k) continue;
      if (double.IsNaN(spare)) spare = to; if (desk.Width > 0 && (to > desk.Left - body && to < desk.Right + body || Math.Min(to, fx) < desk.Left && Math.Max(to, fx) > desk.Right && (types || dice.NextDouble() > .33))) continue; return to;
    }
    return double.IsNaN(spare) ? to : spare;
  }
  public static string WordsFile = Path.Combine(Path.GetTempPath(), "sunflower-words.txt"); public static Rectangle Lines;      // 后一样检查时用：假的输入框
  /** 输入框占着哪一段：Side.cs 看页面时顺手记下了左边，它最宽 1052（网页像素）。Claude 没开着、窗口够不着她，就是空的 */
  Rectangle Desk() {
    if (IsTest) return Lines; try {
      bool shows = false; Win.EnumWindows((h, l) => { shows = isApp(h) && !Win.IsIconic(h); return !shows; }, IntPtr.Zero); if (!shows) return Rectangle.Empty; var a = Array.ConvertAll(File.ReadAllText(WordsFile).Split(' '), int.Parse);
      return a[3] < ground - Tallness * k || a[1] > ground ? Rectangle.Empty : Rectangle.FromLTRB(a[0], a[1], Math.Min(a[0] + (int)(1052 * dpi), a[2]), a[3]);
    } catch (Exception) { return Rectangle.Empty; }
  }

  // ── 隔一会儿看一眼 ──
  DateTime acted; readonly Dictionary<string, string> jobs = new Dictionary<string, string>(); readonly Dictionary<string, double> jobAt = new Dictionary<string, double>(); double saying; string asker; long looked, lifted; bool leaving;
  void Chores(long now) {
    if (off != null && off.WaitOne(0)) leaving = true; if (leaving && hidden) { Quit(); return; } if (here != null && here.WaitOne(0) && !hidden && state != Do.Held && state != Do.Fall) { if (perch.On) perch.Lift(top); Ask("wave"); }
    if (now > looked) { looked = now + 600; bool was = hidden; hidden = IsFull() || !IsTest && SplashOn(); if (was != hidden) { Note(hidden ? "out of the way" : "back"); if (!hidden) fade = 0; } if (state != Do.Held) { room = Room(new Point((int)Math.Round(fx), (int)Math.Round(fy) - 60)); ground = room.Bottom; if (state == Do.Stand && (fx < room.Left || fx > room.Right)) fx = Keep(fx); } }
    if (now > lifted) { lifted = now + 2500; if (perch.On && Win.Pinned(perch.Handle) != top) perch.Lift(top); }
    if (!hidden && riftT < 0 && state != Do.Held) TakePortal(); Heed(); Regreet(now); if (menuOpen) { var f = Win.GetForegroundWindow(); if (f != front && f != IntPtr.Zero && f != menu.Handle && f != perch.Handle) menu.Close(ToolStripDropDownCloseReason.AppFocusChange); }
  }
  /** 有别的程序占满了整个屏幕 */
  bool IsFull() {
    if (IsTest) return false; var h = Win.GetForegroundWindow(); if (h == IntPtr.Zero || h == perch.Handle) return hidden && h == IntPtr.Zero; var c = Win.Class(h); if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "XamlExplorerHostIslandWindow" || c == "ForegroundStaging" || Win.Cloaked(h) || !Win.IsWindowVisible(h)) return false; if (IsZoomed(h) && (GetWindowLong(h, -16) & 0xC00000) == 0xC00000) return false;      // 只是最大化，任务栏自动藏着时也会铺满
    Win.Box b; Win.GetWindowRect(h, out b); var s = Screen.FromPoint(new Point((int)fx, (int)fy - 60)).Bounds; return b.L <= s.Left && b.T <= s.Top && b.R >= s.Right && b.B >= s.Bottom;
  }
  /** Claude 那边怎么了 */
  void Heed() {
    var f = Ear ?? Path.Combine(home, "sunflower-news.json"); try {
      var w = File.GetLastWriteTimeUtc(f); if (w != acted) {
        var o = ReadAll(f); if (o == null) return; bool isFirst = acted == default(DateTime); acted = w; object who, what, when, id; o.TryGetValue("title", out who); o.TryGetValue("id", out id); if (!o.TryGetValue("act", out what)) return; o.TryGetValue("at", out when); var act_ = what as string; var name = who as string ?? ""; var key = id as string ?? name; double age = (DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds - Convert.ToDouble(when ?? 0);
        if (act_ == "work" && age < (isFirst ? 600e3 : 3600e3)) { jobs[key] = act_; jobAt[key] = clockT; } else if (act_ == "rest") jobs.Remove(key); else if (act_ == "done") { jobs.Remove(key); if (link && !isFirst && age < 15e3) Tell(name, "写好了", "wave"); } else if (act_ == "ask" && link && !isFirst && age < 15e3) Tell(name, "等你点头", "call");
      }
    } catch (Exception) { }
    foreach (var n in new List<string>(jobs.Keys)) if (clockT - jobAt[n] > 3600) jobs.Remove(n); if (saying > 0 && Sees(asker)) saying = Math.Min(saying, .4); if (jobs.Count > 0 && clockT > alive) { alive = clockT + 20; if (!IsTest && !Open()) jobs.Clear(); } bool want = link && jobs.Count > 0; if (want != reading) { reading = want; Note(want ? "reading" : "book away"); if (want) { quiet = Pause_(); if (state == Do.Walk) Halt(); if (sleep > 0) sleep = 0; } }
  }
  double alive; bool Open() { bool yes = false; Win.EnumWindows((h, l) => { if (isApp(h)) { yes = true; return false; } return true; }, IntPtr.Zero); return yes; }
  /** 你正看着那个会话 */
  bool Sees(string who) { var f = Win.GetForegroundWindow(); return !IsTest && f != IntPtr.Zero && isApp(f) && (string.IsNullOrEmpty(who) || Win.Text(f).StartsWith(who)); }
  /** 你正看着那个会话，就只挥手，不说话 */
  void Tell(string who, string what, string how) {
    if (state == Do.Walk) Halt(); if (sleep > 0) sleep = 0; if (state == Do.Stand) Play(how); for (int i = 0; i < 4; i++) Fly("spark", Roll(-190, 210), Roll(-836, -606), 0, Roll(-20, -4), Roll(.45, .8), Roll(.7, 1.3));
    if (Sees(who)) return; asker = who; word.Set(who, what); saying = what == "写好了" ? 14 : 30;
  }
  /** 把 Claude 的窗口拿到前面来：只在你点了纸条、双击她的时候 */
  void Bring(string who) {
    IntPtr best = IntPtr.Zero; Win.EnumWindows((h, l) => { if (isApp(h)) { if (best == IntPtr.Zero) best = h; if (!string.IsNullOrEmpty(who) && Win.Text(h).StartsWith(who)) { best = h; return false; } } return true; }, IntPtr.Zero); if (best == IntPtr.Zero) return; if (Win.IsIconic(best)) Win.ShowWindow(best, 9); Win.Focus(best);
  }

  // ── 右键菜单 ──
  // 焦点一直留在你原来的窗口。以前是拿过来、关了菜单再还回去：Claude 的窗口一还回去就被系统提到画的上面，背景闪一下。
  // 没有焦点的菜单不会自己关，所以点了别处、按了 Esc、换了窗口，都由这里来关
  ContextMenuStrip menu; IntPtr front;
  void Menu() {
    if (menu != null) menu.Dispose(); menu = Make(); front = Win.GetForegroundWindow(); menuOpen = true; menu.Closed += (s, e) => { menuOpen = false; perch.Alert = false; shutAt = clock.ElapsedMilliseconds; Jot("menu closed " + e.CloseReason); quiet = Pause_(); };
    if (IsTest) menu.Opacity = .01; pressed = false; perch.Capture = false; menu.Show(Cur(), ToolStripDropDownDirection.AboveRight); menuAt = menu.Bounds; Win.SetWindowPos(menu.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13); perch.Alert = true;      // 菜单总在她上面
  }
  bool OnMenu(Point p) { if (menu == null || !menuOpen) return false; if (menu.Bounds.Contains(p)) return true; foreach (ToolStripItem i in menu.Items) { var it = i as ToolStripMenuItem; if (it != null && it.HasDropDownItems && it.DropDown.Visible && it.DropDown.Bounds.Contains(p)) return true; } return false; }
  ContextMenuStrip Make() {
    var menu = new ContextMenuStrip { Renderer = new Dark(), Font = Fonts(10.5f), ShowImageMargin = true, Padding = new Padding(3, 6, 3, 6) }; Perch.NoFocus(menu); Action<ToolStripItemCollection, string, Action> add = (to, s, f) => { var i = new ToolStripMenuItem(s) { Padding = new Padding(2, 3, 2, 3) }; bool done = false; Action once = () => { if (done) return; done = true; f(); }; i.MouseDown += (a, b) => { if (b.Button != MouseButtons.Left || done) return; once(); menu.Close(ToolStripDropDownCloseReason.ItemClicked); }; i.Click += (a, b) => once(); to.Add(i); /* 按下去就算，不等松开 */ }; Action<ToolStripItemCollection, string, bool, Action> flag = (to, s, on, f) => { add(to, s, f); ((ToolStripMenuItem)to[to.Count - 1]).Checked = on; };
    add(menu.Items, "挥挥手", () => Ask("wave")); add(menu.Items, "伸个懒腰", () => Ask("stretch")); add(menu.Items, "走一走", () => { Free(); March(Somewhere()); Jot("asked walk"); }); menu.Items.Add(new ToolStripSeparator());
    var big = new ToolStripMenuItem("大小") { Padding = new Padding(2, 3, 2, 3) }; big.DropDown = new ContextMenuStrip { Renderer = new Dark(), Font = menu.Font, ShowImageMargin = true, Padding = new Padding(3, 6, 3, 6) }; Perch.NoFocus(big.DropDown); for (int i = 0; i < 3; i++) { int n = i; flag(big.DropDownItems, TallName[i], size == i, () => { if (size == n) return; size = n; Save(); Dress(); }); } menu.Items.Add(big);
    flag(menu.Items, "总在最前", top, () => { top = !top; perch.Lift(top); Save(); }); flag(menu.Items, "自己走动", stroll, () => { stroll = !stroll; Save(); }); flag(menu.Items, "陪着 Claude 干活", link, () => { link = !link; Save(); }); flag(menu.Items, "和 Claude 一起出来", with, () => { with = !with; Save(); }); menu.Items.Add(new ToolStripSeparator());
    add(menu.Items, "打开 Claude", () => Bring(null)); add(menu.Items, "收起来", () => leaving = true);
    menu.Opened += (s, e) => { int round = 2; try { DwmSetWindowAttribute(menu.Handle, 33, ref round, 4); } catch (Exception) { } }; return menu;
  }
  static Font Fonts(float pt) { foreach (var n in new[] { "Noto Serif SC", "Source Han Serif SC", "Microsoft YaHei UI" }) { var f = new Font(n, pt); if (f.Name == n) return f; f.Dispose(); } return SystemFonts.MenuFont; }
  void Free() { if (state == Do.Peek) { homeX = fx; } sleep = 0; act = null; }
  bool asked;                                                      // 是人在菜单里点的：一点就要动，书收得快些，动作开头那几格不大动的跳过去
  void Ask(string what) { if (state == Do.Peek) { then = what; Out(); Jot("asked " + what); return; } if (state == Do.Walk) Halt(); sleep = 0; asked = true; Play(what); Jot("asked " + what); }
}
