// 窗口里的半边脸：在 Claude 窗口上面贴一层，把原画直接画上去。
//   · 应用的背景只收矢量图，收不了原画，所以由这里画：显卡一格一格算（Face.cs），贴图、叠到桌面上都不经过处理器（Card.cs）
//   · 只往上加光，不盖颜色：底色变成画，字还是原来的字；鼠标点得穿，不抢焦点，不在任务栏里
//   · 紧贴在 Claude 窗口上面一层，别的窗口照样能盖住它；窗口挪到哪儿跟到哪儿
//   · 隔一会儿看一眼 Claude 自己画的样子（Page.cs）：侧栏多宽、字从哪儿开始、哪里弹了菜单、小窗口，照着调亮暗、让开
// 没有显卡的机器退回 Plain.cs：同一张原画，只眨眼，头发不飘。
// 不碰 Claude 的窗口和文件，不联网；Claude 退出，它也退出。
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

/** 透明的一扇窗口，里面的画由显卡直接交上去 */
class Pane : Form {
  [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, int key, byte alpha, int how);
  [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint cmd);
  public bool On; Rectangle seat; public bool IsOver(IntPtr under) { return GetWindow(under, 3) == Handle; }
  public Pane(string name) { Text = name; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; Bounds = new Rectangle(-32000, -32000, 8, 8); CreateHandle(); SetLayeredWindowAttributes(Handle, 0, 255, 2); }
  protected override bool ShowWithoutActivation { get { return true; } }
  protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x80000 | 0x20 | 0x80 | 0x8000000 | 0x200000; return c; } }      // 分层、点得穿、不进任务栏、不抢焦点、画面不留底
  /** 摆到这儿，紧贴在 under 上面一层 */
  public void Sit(IntPtr under, Rectangle to) {
    var up = GetWindow(under, 3); if (On && up == Handle && to == seat) return; uint how = 0x10; if (up == Handle) how |= 4; if (!On) how |= 0x40;
    Win.SetWindowPos(Handle, up == Handle ? IntPtr.Zero : up, to.X, to.Y, to.Width, to.Height, how); On = true; seat = to;
  }
  public void Down() { if (On) { Win.ShowWindow(Handle, 0); On = false; } }
}

class Side : ApplicationContext {
  delegate void Heard(IntPtr hook, uint ev, IntPtr h, int obj, int child, uint thread, uint time);
  [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
  [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint flag);
  [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint from, uint to, IntPtr module, Heard fn, uint pid, uint thread, uint flags);
  [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr hook);
  [DllImport("user32.dll")] static extern IntPtr GetDesktopWindow();
  [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr dc, uint how);
  [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
  [StructLayout(LayoutKind.Sequential)] struct Touched { public int Size; public uint At; }
  [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref Touched t);
  [DllImport("kernel32.dll")] static extern bool SetProcessWorkingSetSize(IntPtr p, IntPtr a, IntPtr b);

  readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer(); readonly Stopwatch clock = Stopwatch.StartNew();
  readonly Func<IntPtr, bool> isApp; readonly int life; readonly Heard heard; readonly List<IntPtr> hooks = new List<IntPtr>(); readonly string home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude");
  readonly Pane pane = new Pane("Claude 半边脸"); readonly Face face; readonly Trace trace; Plain plain;
  IntPtr app; Win.Box at; Page page; Scene shown; bool moving, off, wasDown; double veil = .7, gain = 1; DateTime told; int smooth = -1; uint touch;
  long looked = -9999, stable, order, asked, gone, smoothAt, beat, tidyAt = 12000; readonly List<long> dues = new List<long>();

  // ── 经过随时写在 %TEMP%\sunflower-side.log，出了问题看得到 ──
  public readonly StringBuilder Log = new StringBuilder(); bool isNews; long wrote; string lastWord = "";
  void Note(string s) { lock (Log) { if (s == lastWord) return; lastWord = s; if (Log.Length > 9000) Log.Remove(0, 3000); Log.AppendLine(clock.ElapsedMilliseconds + " " + s); isNews = true; } }
  void Jot(long t) { if (!isNews || t < wrote) return; wrote = t + 2000; isNews = false; string s; lock (Log) s = Log.ToString(); try { File.WriteAllText(Path.Combine(Path.GetTempPath(), IsTest ? "sunflower-side-test.log" : "sunflower-side.log"), DateTime.Now + "\r\n" + s); } catch (Exception) { } }

  /** isApp：哪个窗口算 Claude；life：最多活多少毫秒，检查时用，0 是一直到 Claude 退出 */
  public Side(Func<IntPtr, bool> isApp, int life) {
    this.isApp = isApp; this.life = life; var old = Face.Art("strip"); if (old != null) trace = new Trace(old);
    face = new Face(pane.Handle, Note); heard = Hear;
    timer.Interval = 60; timer.Tick += (s, e) => { try { Tick(); } catch (Exception x) { Note(x.ToString()); Away(); } };
    ThreadExit += (s, e) => { foreach (var h in hooks) UnhookWinEvent(h); face.Dispose(); pane.Dispose(); if (plain != null) plain.Dispose(); };
    timer.Start();
  }

  // ── 跟着 Claude 的窗口 ──
  /** 网页那一块在屏幕的哪儿。Claude 整个被别的窗口盖住时会把这一块收掉，只剩一块空底子：底子还在老地方，就当它没动。不然画也跟着收，切回来时要重新冒出来，又是一闪 */
  Win.Box Body(IntPtr h) {
    var r = new Win.Box(); bool isKept = false; Win.EnumChildWindows(h, (c, l) => {
      Win.Box b; var name = Win.Class(c); bool isPage = name == "Chrome_RenderWidgetHostHWND"; if (!isPage && name != "Intermediate D3D Window" || !Win.IsWindowVisible(c) || !Win.GetWindowRect(c, out b)) return true;
      if (!isPage) isKept |= at.R > at.L && Same(b, at); else if ((b.R - b.L) * (long)(b.B - b.T) > (r.R - r.L) * (long)(r.B - r.T)) r = b; return true; }, IntPtr.Zero); return r.R <= r.L && isKept ? at : r;
  }
  static bool Same(Win.Box a, Win.Box b) { return a.L == b.L && a.T == b.T && a.R == b.R && a.B == b.B; }
  void Watch(IntPtr h) {
    foreach (var k in hooks) UnhookWinEvent(k); hooks.Clear(); app = h; uint pid = Win.Pid(h);
    foreach (var r in new[] { new uint[] { 0x000A, 0x000B }, new uint[] { 0x0016, 0x0017 }, new uint[] { 0x800B, 0x800C }, new uint[] { 0x0008, 0x0009 } }) hooks.Add(SetWinEventHook(r[0], r[1], IntPtr.Zero, heard, pid, 0, 0));      // 拖动、最小化、位置和标题变了；按下、松开鼠标
    hooks.Add(SetWinEventHook(0x0003, 0x0003, IntPtr.Zero, heard, 0, 0, 0)); hooks.Add(SetWinEventHook(0x8004, 0x8004, IntPtr.Zero, heard, 0, 0, 0)); Note("found the window");      // 换了最前面的窗口、窗口叠放的次序变了
  }
  static readonly IntPtr desk = GetDesktopWindow(); long burstAt; int burst;
  void Hear(IntPtr hook, uint ev, IntPtr h, int obj, int child, uint thread, uint time) {
    try {
      // 切回 Claude：系统先说“换了最前面的窗口”，过几毫秒才把它提上来，正好把画压在下面。所以要等次序真变了再贴一回，不然画会空一百多毫秒，看着就是背景闪一下（检查/flash.cs 量的）
      if (ev == 0x8004) { if (h != desk || page == null || plain == null && (!pane.On || pane.IsOver(app))) return; long t = clock.ElapsedMilliseconds; if (t - burstAt > 1000) { burstAt = t; burst = 0; } if (burst++ < 40) Sit(); return; }      // 一秒最多四十回：别的程序也非要贴着它的话，不跟它抢
      if (ev == 0x0003) { if (page != null) Sit(); if (h == app) Plan(60, 300); return; }
      if (ev == 0x0008 || ev == 0x0009) { Poke(ev == 0x0008); return; }
      if (h != app || obj != 0) return;
      if (ev == 0x000A) moving = true; else if (ev == 0x000B) { moving = false; Plan(60, 300); } else if (ev == 0x0016) Away(); else if (ev == 0x0017) Back();
      else if (ev == 0x800B) { var b = Body(app); if (!Same(b, at)) Moved(b); } else if (ev == 0x800C) Plan(40, 160, 420, 900, 1800, 3200);      // 标题变了，多半是换了页面
    } catch (Exception x) { Note(x.Message); }
  }
  /** 窗口挪了、变大变小了：画跟着走，不等看清楚 */
  void Moved(Win.Box to) {
    bool isSize = to.R - to.L != at.R - at.L || to.B - to.T != at.B - at.T; at = to; stable = clock.ElapsedMilliseconds; if (page == null || to.R <= to.L) return;
    if (isSize) { page.Open = page.Words = null; page.Slips = new Page.Slip[0]; Plan(90, 260, 700); } Tell(); if (pane.On || plain != null) Sit();
  }
  int Wide { get { return Math.Min((int)Math.Round(648 * Place.S(at.B - at.T)) - 6, at.R - at.L); } }
  void Sit() { if (shown == null || !shown.On || Win.IsIconic(app) || !Win.IsWindowVisible(app)) return; if (plain != null) plain.Sit(app, at.L, at.T); else pane.Sit(app, new Rectangle(at.L, at.T, shown.W, shown.H)); }
  /** 马上收起来（最小化了、关了主题） */
  void Away() { pane.Down(); if (plain != null) plain.Down(); if (shown != null && shown.On) { shown = null; face.Show(null); } }

  /** 又露出来了（还原、切回这个桌面）：先照上一眼的样子马上画上，再看清楚 */
  void Back() { if (page == null || page.Kind == Page.Sort.None || off || Win.IsIconic(app) || !Win.IsWindowVisible(app)) return; var b = Body(app); if (b.R <= b.L) return; at = b; stable = clock.ElapsedMilliseconds; Tell(); Sit(); Plan(30, 150, 400); }

  void Tick() {
    long t = clock.ElapsedMilliseconds; if (life > 0 && t > life) { timer.Stop(); ExitThread(); return; } Jot(t); Beat(t);
    if (tidyAt > 0 && t > tidyAt) { tidyAt = 0; GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); try { SetProcessWorkingSetSize(Process.GetCurrentProcess().Handle, new IntPtr(-1), new IntPtr(-1)); } catch (Exception) { } }      // 开头装图用掉的内存还回去
    if (app == IntPtr.Zero || !Win.IsWindow(app)) {
      Away(); page = null; app = IntPtr.Zero; at = new Win.Box(); IntPtr best = IntPtr.Zero; long big = 0;
      Win.EnumWindows((h, l) => { if (isApp(h)) { Win.Box b; Win.GetWindowRect(h, out b); long a = (b.R - b.L) * (long)(b.B - b.T); if (a > big) { big = a; best = h; } } return true; }, IntPtr.Zero);
      if (best != IntPtr.Zero) { Watch(best); stable = t; gone = 0; smooth = -1; Plan(30, 120, 250, 400, 600, 900, 1300, 1800, 2500, 3500, 5000, 7000); }
      else if (t - asked > 5000) { asked = t; if (Running()) gone = 0; else if (gone == 0) gone = t; else if (life == 0 && t - gone > 40000) { Note("app is gone"); timer.Stop(); ExitThread(); } }      // 关了马上又开的话，还是同一份接着管，不会两头落空
      return;
    }
    if (!Win.IsWindowVisible(app) || Win.IsIconic(app) || Win.Cloaked(app)) { Away(); stable = t; return; }
    var now = Body(app); if (!Same(now, at)) { Moved(now); if (page == null) return; } if (shown == null) Back();
    if (at.R - at.L < Math.Max(700, (at.B - at.T) * .51)) { Away(); return; }
    if (face.Failed && plain == null) { pane.Down(); plain = new Plain(); Note("no card, drawing the plain way"); shown = null; Plan(0); } else if (!face.Failed && plain != null) { plain.Down(); plain.Dispose(); plain = null; Note("the card is back"); shown = null; Plan(0); }
    if (smooth < 0 && t > smoothAt) { smoothAt = t + 3000; smooth = Engine.Smooth(); if (smooth >= 0) Note(smooth == 1 ? "app draws with the card" : "app draws without the card"); }
    int cover = Cover(); if (cover == 2) { if (shown != null && !shown.Pause) { shown = shown.Copy(); shown.Pause = true; face.Show(shown); } timer.Interval = 200; return; }      // 被别的窗口盖着，反正看不见，歇着
    timer.Interval = plain != null && plain.Step(t) || IsHot ? 15 : 60; if (shown != null && shown.Pause) { shown = shown.Copy(); shown.Pause = false; face.Show(shown); Plan(0); }
    if (t > order) { order = t + 600; Sit(); } Heed(); Listen(t);
    if (moving || t - stable < 60) return; bool isDue = t - looked > (page == null || page.Kind == Page.Sort.None ? 300 : page.Dim < 1 ? 220 : page.Slips.Length > 0 ? 700 : IsBusy ? 900 : 3000); foreach (var a in new[] { dues, rests }) for (int i = a.Count - 1; i >= 0; i--) if (a[i] <= t) { isDue = true; a.RemoveAt(i); }
    if (isDue) { looked = t; Told(); if (off) Away(); else Look(); }
  }
  /** 过这么多毫秒各看一眼 */
  void Plan(params int[] after) { long t = clock.ElapsedMilliseconds; foreach (var a in after) if (dues.Count < 40) dues.Add(t + a); }
  long poked = -9999; bool IsHot { get { return clock.ElapsedMilliseconds - poked < 420; } }
  /** 点了一下，多半会弹出东西来、或者收起来：接着看几眼，越快画越早让开 */
  void Poke(bool isDown) { if (page == null) return; poked = clock.ElapsedMilliseconds; dues.RemoveAll(d => d < poked + 480); Plan(20, 65, 110, 160, 220, 300, 480, 1100); timer.Interval = 15; Drop(isDown); }
  Page.Slip[] dropped = new Page.Slip[0]; long mute; readonly List<Page.Slip> firm = new List<Page.Slip>();
  /** 点在小窗口外面，它马上就收：玻璃先退，不等看清楚，不然它没了还留着一块暗的。没收的记下来（firm），下回不这么猜 */
  void Drop(bool isDown) {
    if (!isDown) { if (dropped.Length > 0) mute = poked + 130; return; }      // 松开的时候：按下时就在的才算。有的菜单一按就弹，那时候它刚出来
    if (page.Slips.Length == 0) return; int x = Cursor.Position.X - at.L, y = Cursor.Position.Y - at.T; if (Array.Exists(page.Slips, q => x > q.X - 4 && y > q.Y - 4 && x < q.X + q.W + 4 && y < q.Y + q.H + 4)) return;      // 点在里面，不一定收
    var a = Array.FindAll(page.Slips, q => !firm.Exists(q.Is)); if (a.Length == 0) return; dropped = a; mute = poked + 500; Tell();
  }
  Point spot; long restAt; readonly List<long> rests = new List<long>();
  /** 鼠标停下来，可能冒出一张小字条，也看几眼，一动就算了。打字、滚动时慢慢看。
      弹着的时候看勤一点：鼠标一挪开它就没了，玻璃不能还留在画上 */
  void Listen(long t) {
    bool down = (GetAsyncKeyState(1) & 0x8001) != 0 || (GetAsyncKeyState(2) & 0x8001) != 0; var p = Cursor.Position; bool mine = p.X >= at.L && p.X < at.R && p.Y >= at.T && p.Y < at.B;
    if (down != wasDown) { wasDown = down; if (mine && t - poked > 90) Poke(down); }
    bool isUp = page != null && page.Slips.Length > 0; if (restAt > 0 && t >= restAt) { restAt = 0; if (isUp || mine && Win.GetForegroundWindow() == app) foreach (int a in new[] { 0, 300, 480, 760 }) rests.Add(t + a); }
    var i = new Touched { Size = 8 }; if (!GetLastInputInfo(ref i) || i.At == touch) return; touch = i.At; bool isMove = p != spot; spot = p; if (isMove) { rests.Clear(); restAt = t + 170; if (isUp && dues.Count == 0 && t - looked > (Array.Exists(page.Slips, q => q.H < 90) ? 60 : 130)) Plan(0); return; }      // 光是挪鼠标，页面不会变；看一眼要三十多毫秒，正好把跟着鼠标的金光带卡
    if (Win.GetForegroundWindow() != app) return; if (isUp) Plan(40, 130); else if (dues.Count == 0) Plan((int)Math.Max(100, 420 - (t - looked)));
  }
  /** 0 露在外面；1 被开屏盖着：照样在后面画着，开屏一收脸就在；2 被别的窗口盖着 */
  public static bool IsTest = false, IsBuried = false; public string State { get { return page == null ? "" : page.Kind + " " + page.W + "x" + page.H + " sidebar " + page.Edge + " words from " + page.Column + " floor " + string.Join(",", page.Floor) + (face.Failed ? " no card" : "") + " slips " + page.Slips.Length + " covered " + (page.Shut + page.Lids); } } public bool IsPassedOn { get { return shown != null && shown.Open != null && shown.Words != null; } }      // 检查时用
  int Cover() {
    if (IsTest) return IsBuried ? 2 : 0;
    int w = Math.Min(1100, at.R - at.L), h = at.B - at.T, mine = 0, ours = 0;
    for (int k = 0; k < 15; k++) { var p = GetAncestor(WindowFromPoint(new Point(at.L + 6 + (w - 12) * (k % 3) / 2, at.T + 70 + (h - 140) * (k / 3) / 4)), 2); if (p == app) mine++; else if (Win.Text(p).StartsWith("开屏动画") || string.Equals(Win.PathOf(Win.Pid(p)), Application.ExecutablePath, StringComparison.OrdinalIgnoreCase)) ours++; }
    return mine >= 1 ? 0 : ours > 0 ? 1 : 2;
  }
  static bool Running() { foreach (var p in Process.GetProcessesByName("claude")) if (Win.PathOf((uint)p.Id).IndexOf("\\WindowsApps\\Claude_", StringComparison.OrdinalIgnoreCase) >= 0) return true; return false; }

  // ── 看一眼：在别的线程里看。抄一次窗口要停四十毫秒，放在这边的话，正好赶上拖窗口，画就慢一拍 ──
  Bitmap shot; byte[] shotPx; bool looking;
  /** Claude 窗口自己的样子：贴在它上面的和别的窗口都不算，被开屏挡着也看得见。左上角是网页的左上角。拿不到回空 */
  byte[] Shot(IntPtr h, Win.Box to, int w, int t) {
    Win.Box b; Win.GetWindowRect(h, out b); int ox = to.L - b.L, oy = to.T - b.T; if (ox < 0 || oy < 0 || ox > 80 || oy > 160) return null;
    if (shot == null || shot.Width != ox + w || shot.Height != oy + t) { if (shot != null) shot.Dispose(); shot = new Bitmap(ox + w, oy + t, PixelFormat.Format32bppRgb); }
    bool ok; using (var g = Graphics.FromImage(shot)) { var dc = g.GetHdc(); ok = PrintWindow(h, dc, 2); g.ReleaseHdc(dc); } if (!ok) return null;
    if (shotPx == null || shotPx.Length != w * t * 4) shotPx = new byte[w * t * 4];
    var d = shot.LockBits(new Rectangle(ox, oy, w, t), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb); for (int y = 0; y < t; y++) Marshal.Copy(new IntPtr(d.Scan0.ToInt64() + (long)y * d.Stride), shotPx, y * w * 4, w * 4); shot.UnlockBits(d);
    for (int i = 0; i < shotPx.Length; i += 40004) if (shotPx[i] != 0) return shotPx; return null;
  }
  void Look() {
    if (looking) { Plan(40); return; } int h = at.B - at.T, w = Wide; if (h < 200 || w < 200) return; looking = true; var box = at; var win = app; var last = page; var kept = under; double g = gain; int turned = turnedAt;
    ThreadPool.QueueUserWorkItem(_ => {
      Page p = null; byte[] u = null; string said = null; Thread.CurrentThread.Priority = ThreadPriority.BelowNormal;      // 让着画画的那边
      try { var px = Shot(win, box, w, h); if (px != null) { if (trace != null) trace.Gain = g; p = Page.Look(px, w, h, box.R - box.L, trace, last, turned); if (p.Kind == Page.Sort.Traced) u = Keep(px, w, h, p, kept); } } catch (Exception x) { said = x.ToString(); }
      Thread.CurrentThread.Priority = ThreadPriority.Normal;
      try { pane.BeginInvoke((Action)(() => { looking = false; if (said != null) Note(said); if (p != null && win == app) Seen(p, u, box); })); } catch (Exception) { }
    });
  }
  /** 看清楚了。看的这一会儿窗口变了大小，就不算，重看 */
  void Seen(Page p, byte[] u, Win.Box box) {
    if (box.R - box.L != at.R - at.L || box.B - box.T != at.B - at.T) { Plan(20); return; } if (off) return; var was = page;
    // 正赶上应用画到一半，会抄到半新半旧的样子：不认得了、侧栏忽然没了这样的大变化，马上再看，还是这样才算数
    if (was != null && was.Kind != Page.Sort.None && !p.IsLight && doubt < 2 && (p.Kind == Page.Sort.None || was.Edge > 0 && p.Edge == 0)) { doubt++; Plan(30); return; } doubt = 0; page = p; under = u; if (p.Maybe) Plan(40);
    if (dropped.Length > 0 && clock.ElapsedMilliseconds > mute) { foreach (var q in dropped) if (firm.Count < 12 && Array.Exists(p.Slips, q.Is)) firm.Add(q); dropped = new Page.Slip[0]; }
    if (was != null && (was.Kind != p.Kind || was.Edge != p.Edge || Math.Abs(was.Column - p.Column) > 4 || Math.Abs(was.Dim - p.Dim) > .02)) Plan(130, 450);      // 变了，过一会儿再对一眼
    if (p.Kind == Page.Sort.Traced && smooth == 1) p.Kind = Page.Sort.None;      // 旧版插件、应用又用显卡：背景自己会动，换不了，等新版插件
    if (was == null || was.Kind != p.Kind || was.Edge != p.Edge || Math.Abs(was.Column - p.Column) > 4 || was.Dim != p.Dim || was.HeadY != p.HeadY || was.TopY != p.TopY || was.LowY != p.LowY) Note(p.Kind == Page.Sort.None ? "page is something else, " + p.Why : p.Kind + " " + p.W + "x" + p.H + " sidebar " + p.Edge + " words from " + p.Column + " floor " + string.Join(",", p.Floor) + " lines " + p.HeadY + "," + p.TopY + "," + p.LowY + (p.Dim < 1 ? " dim " + p.Dim.ToString("0.00") : "")); if (was != null && p.Shut != was.Shut) Note("covered " + p.Shut); if (p.Waits > 0) Note("waiting to see what " + p.Waits + " new ones are"); if (was != null && !Alike(was.Slips, p.Slips)) Note("slips" + string.Concat(Array.ConvertAll(p.Slips, x => " [" + x + "]")));
    Tell(); Sit(); Mark_();
  }
  static bool Alike(Page.Slip[] a, Page.Slip[] b) { if (a == b) return true; if (a == null || b == null || a.Length != b.Length) return false; for (int i = 0; i < a.Length; i++) if (!a[i].Is(b[i])) return false; return true; }
  /** 告诉桌宠字和输入框从哪儿开始，她歇脚时好躲开 */
  string marked; void Mark_() { if (IsTest || page.Kind == Page.Sort.None || page.Column <= 0) return; var s = at.L + page.Column + " " + at.T + " " + at.R + " " + at.B; if (s == marked) return; marked = s; try { File.WriteAllText(Pet.WordsFile, s); } catch (Exception) { } }
  byte[] under; int doubt;
  /** 底下那张矢量的画现在什么样。和上次一样就不换，省得再传一遍 */
  byte[] Keep(byte[] px, int w, int h, Page p, byte[] kept) {
    bool isSame = kept != null && kept.Length == w * h * 4; int to = Math.Min(w, p.Column); if (isSame) for (int y = 0; y < h && isSame; y += 3) for (int i = (y * w + p.Edge) * 4, z = (y * w + to) * 4; i < z; i += 12) if (px[i] != kept[i] || px[i + 1] != kept[i + 1]) { isSame = false; break; }
    return isSame ? kept : trace.Copy(px, w, p.Edge, w);
  }
  /** 把看到的告诉画画的那边。处理器画的那张（plain）不会从字后面让开，整片暗一点 */
  void Tell() {
    var s = new Scene { On = page.Kind != Page.Sort.None && !off, W = Wide, H = at.B - at.T, L = at.L, T = at.T, Full = at.R - at.L, Edge = page.Edge, Seam = page.Seam, Floor = page.Floor, Ground = page.Ground, Head = page.Head, Rule = page.Rule, Top = page.Top, Low = page.Low, HeadY = page.HeadY, TopY = page.TopY, LowY = page.LowY, Column = page.Column, Dim = (float)page.Dim, Text = (float)Math.Min(.86, (1 - veil) * gain * 1.70 + .02), Middle = (float)((gain > 1 ? 1 + (gain - 1) * .25 : 1 - (veil - .7) * 2) * 1.08) };
    s.Side = (float)Math.Min(.88, s.Text - .03); if (plain != null) { s.Text *= .68f; s.Side *= .68f; } if (page.W == s.W && page.H == s.H) { s.Open = page.Open; s.Words = page.Words; s.Slips = dropped.Length > 0 && clock.ElapsedMilliseconds <= mute ? Array.FindAll(page.Slips, q => !Array.Exists(dropped, q.Is)) : page.Slips; s.Across = page.Across; s.Down = page.Down; s.Under = under; } if (s.Under == null && page.Kind == Page.Sort.Traced) s.On = false;
    if (shown != null && shown.Open != null && s.Open != null && shown.Open.Length == s.Open.Length) { bool isSame = true; for (int i = 0; i < s.Open.Length; i++) if (s.Open[i] != shown.Open[i]) { isSame = false; break; } if (isSame) s.Open = shown.Open; }
    if (shown != null && shown.Words != null && s.Words != null && shown.Words.Length == s.Words.Length) { bool isSame = true; for (int i = 0; i < s.Words.Length; i++) if (s.Words[i] != shown.Words[i]) { isSame = false; break; } if (isSame) s.Words = shown.Words; } if (shown != null && Alike(shown.Slips, s.Slips)) s.Slips = shown.Slips;
    shown = s; if (plain != null) plain.Show(s); else face.Show(s);
  }

  // ── 插件说的话 ──
  /** 插件可能正在写：别拦着它；读到一半是空的，下一眼再读 */
  static string Read(string f) { using (var s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (var r = new StreamReader(s)) return r.ReadToEnd().Trim(); }
  /** 亮暗：{"veil":0.7,"gain":1}；/face off 以后是 {"off":true}，什么都不画 */
  void Told() {
    var f = Path.Combine(home, "sunflower-theme.json"); try {
      var w = File.GetLastWriteTimeUtc(f); if (w == told) return; var s = Read(f); if (s == "") return; told = w; off = Regex.IsMatch(s, "\"off\"\\s*:\\s*true"); if (off) return;
      Func<string, double, double, double, double> n = (k, d, lo, hi) => { var m = Regex.Match(s, "\"" + k + "\"\\s*:\\s*([0-9.]+)"); double v; return m.Success && double.TryParse(m.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v) ? Math.Max(lo, Math.Min(hi, v)) : d; }; veil = n("veil", .7, .3, 1); gain = n("gain", 1, .5, 3);
    } catch (Exception) { }
  }
  /** 她在写：字一直往下长，看窗口看勤一点 */
  bool IsBusy { get { string was; return acts.TryGetValue(showing, out was) && was == "work"; } }
  readonly Dictionary<string, string> acts = new Dictionary<string, string>(); DateTime acted; string showing = ""; int turnedAt;      // 眼前是哪个会话；什么时候换的：刚换上来的那页，里面的东西不是弹出来的
  void Do(string act) { face.Act(act); if (plain != null) plain.Act(act); }
  /** 刚发生了什么：{"title":会话,"act":"work"|"done"|"rest"|"mark","at":毫秒}。几个会话都在跑的话，只听眼前这个的 */
  void Heed() {
    var title = Win.Text(app); int cut = title.LastIndexOf(" — "); if (cut > 0) title = title.Substring(0, cut); if (title.EndsWith(" - Claude")) title = title.Substring(0, title.Length - 9);
    if (title != showing) { showing = title; turnedAt = Environment.TickCount; Note("another session"); Plan(20, 200, 1000); string was; Do(acts.TryGetValue(title, out was) && was == "work" ? "work" : "rest"); }
    var f = Path.Combine(home, "sunflower-act.json"); try {
      var w = File.GetLastWriteTimeUtc(f); if (w == acted) return; var o = new JavaScriptSerializer().DeserializeObject(Read(f)) as Dictionary<string, object>; if (o == null) return; acted = w;
      object who, what, when; o.TryGetValue("title", out who); if (!o.TryGetValue("act", out what)) return; o.TryGetValue("at", out when);
      var act = what as string; var name = who as string ?? ""; double age = (DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds - Convert.ToDouble(when ?? 0);
      if (act == "dawn") { if (age < 15e3) Plan(20, 80, 160, 260, 400, 600, 900, 1300); return; }      // 主题马上就到，底色要变
      Plan(80, 350, 1000, 2000);                               // 开始写、写完，页面多半要变；插件换背景时也会说一声
      if (act != "mark") acts[name] = act; if (age > (act == "work" ? 3600e3 : 15e3)) return; if (name == "" || name == showing) { Do(act); Note(act); }
    } catch (Exception) { }
  }
  /** 隔一会儿告诉插件：整张脸由这里画着，它不用放那张矢量的 */
  void Beat(long t) { if (t < beat || IsTest) return; beat = t + 20000; try { File.WriteAllText(Path.Combine(home, "sunflower-side.json"), "{\"draws\":true,\"at\":" + (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds + "}"); } catch (Exception) { } }
}
