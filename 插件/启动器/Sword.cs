// 石中剑：换模型的时候，「Opus 5.6 … 换一个」那几个字正上方长出一堆石头，上面插着一把剑；她跳过来把剑拔走，选模型的画面就展开，
// 剑插在她脚边。点了收起，剑自己拔起来，飞回石头里。
//   · 插件在 ~/.claude/sunflower-sword.json 里叫：act 是 pull（来拔剑）、back（剑该回去了），id 是哪一次，w 是那一条多宽
//   · 这里在 sunflower-sword-pet.json 里答：say 是 here（我在）、coming（来了）、out（拔出来了，可以展开）、in（插回去了）、no（来不了）、gone（她走了）
//   · 石头长在哪儿：抓一眼 Claude 自己画的样子，从下往上找那几个金字，再从金字旁边往四边走，走到底色变了就是那一条的边；
//     金字没看到（旧插件会把字换成一道线），就从鼠标点的地方走。剑飞回去时窗口没挪过，可以用上回的地方。都不存下来
//   · 石头、剑、她拔剑的那段片子（画/pull.bin）画在另一扇窗口里，叠在她上面一层；鼠标一直点得穿
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

partial class Pet {
  [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr dc, uint how);
  /** 石头摆在屏幕的哪儿：那几个字的正中间、那一条的上边；S 是一点网页像素有几点屏幕像素 */
  public class Spot { public double X, Base, S; public string How = "金字"; public Rectangle App; }
  enum Act_ { None, Seek, Grow, Pull, Part, Kept, SeekBack, Return, Settle, Fade }
  [DllImport("user32.dll", EntryPoint = "GetCursorPos")] static extern bool HandAt(out Point p); Point hand; Spot lastSpot;      // 叫的时候鼠标在哪儿；上回石堆长在哪儿
  Act_ scene; double st, sceneT; string callId = "", heardId = ""; bool wantBack; int callW; DateTime called; Spot spot; volatile Spot found; volatile bool seeking; public static Func<Spot> Where; public static string Call, Answer;      // 后面三样检查时用
  public string Scene_ { get { return scene.ToString(); } } public Stage Yard_ { get { return ink; } } public Rectangle Seat_ { get { return seat; } } public float[] Ink { get { return dots; } } public List<int[]> InkParts { get { return runs; } } public string Said { get; private set; }

  // ── 听插件叫、答它 ──
  /** 每一格都看一眼，叫了马上就动 */
  void Listen() {
    var f = Call ?? (IsTest ? "none" : Path.Combine(home, "sunflower-sword.json")); try {
      var w = File.GetLastWriteTimeUtc(f); if (w == called) return; if (w.Year < 1700) { called = w; return; } bool isFirst = called == default(DateTime); var o = ReadAll(f); if (o == null) return; called = w; object v; string act_ = o.TryGetValue("act", out v) ? v as string : null, id = o.TryGetValue("id", out v) ? Convert.ToString(v) : ""; double at = o.TryGetValue("at", out v) ? Convert.ToDouble(v) : 0;
      if (o.TryGetValue("w", out v)) callW = Convert.ToInt32(v); if (id == heardId) return; heardId = id; HandAt(out hand); if (o.TryGetValue("x", out v)) hand = new Point(Convert.ToInt32(v), Convert.ToInt32(o["y"])); if (isFirst || (DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds - at > 4000) return;      // 老早以前叫的，不算
      if (act_ == "pull") Come(id); else if (act_ == "back") GoBack(id);
    } catch (IOException) { } catch (Exception x) { Note(x.Message); }
  }
  string Reply { get { return Answer ?? Path.Combine(IsTest ? Path.GetTempPath() : home, IsTest ? "sunflower-sword-test.json" : "sunflower-sword-pet.json"); } }      // 检查的时候别写到真的那份里，插件会以为她走了
  long greetAt;
  /** 有一回答得慢了，插件会记下「她走了」，以后就不叫她了：看见了就改回来 */
  void Regreet(long now) { if (!greeted || now < greetAt || scene != Act_.None) return; greetAt = now + 3000; try { if (File.ReadAllText(Reply).Contains("gone")) { Note("still here"); Greet("here"); } } catch (Exception) { } }
  void Greet(string say) { if (Armed) try { File.WriteAllText(Reply, "{\"say\":\"" + say + "\"}"); } catch (Exception) { } }      // here：我在，可以叫；gone：走了，别等
  void Say_(string say) { Said = say; Note("sword " + say); for (int i = 0; i < 5; i++) try { File.WriteAllText(Reply, "{\"id\":\"" + callId + "\",\"say\":\"" + say + "\"}"); return; } catch (Exception) { Thread.Sleep(3); } }
  bool IsFree { get { return !hidden && !leaving && riftT < 0 && state != Do.Held && state != Do.Fall && state != Do.Portal && state != Do.Fly && !menuOpen && Armed; } }
  void Come(string id) {
    callId = id; if (scene == Act_.Kept) { Say_("out"); return; }                 // 剑已经在外面了，直接展开
    if (scene == Act_.Seek || scene == Act_.Grow || scene == Act_.Pull) { Say_("coming"); return; } if (scene != Act_.None || !IsFree) { Say_("no"); return; }
    Say_("coming"); wantBack = false; if (state == Do.Walk) Halt(); if (sleep > 0) sleep = 0; saying = 0; act = null; if (inBook || reading) { inBook = false; if (clip == "read") { Leave(); clipRate = 4; } pose.Start().Then("base", 0, 4); } Set(Act_.Seek); Find();
  }
  void GoBack(string id) {
    callId = id; if (scene == Act_.Kept) { Say_("coming"); Set(Act_.SeekBack); Find(); } else if (scene == Act_.Seek || scene == Act_.Grow || scene == Act_.Pull || scene == Act_.Part) { Say_("coming"); wantBack = true; } else Say_("no");
  }
  void Set(Act_ to) { scene = to; st = 0; Note("scene " + to); if (to == Act_.None && !IsTest) try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "sunflower-pet.log"), DateTime.Now + "\r\n" + Log); } catch (Exception) { } }

  // ── 找那几个字在哪儿 ──
  /** 那几个金字的颜色：#ffd98a，插件那边（register.tsx 的 GOLD）写死同一个，要改一起改。笔画细、鼠标停在上面时会暗一点，所以看三色的比例 */
  static bool IsGold(int c) { int r = c >> 16 & 255; return r >= 205 && Math.Abs((c >> 8 & 255) * 1000 / r - 851) < 35 && Math.Abs((c & 255) * 1000 / r - 541) < 45; }
  void Find() { found = null; if (seeking) return; seeking = true; var p = hand; var old = scene == Act_.SeekBack ? lastSpot : null; ThreadPool.QueueUserWorkItem(o => { try { found = Where != null ? Where() : Look(isApp, p, old); } catch (Exception x) { Note(x.Message); } finally { seeking = false; } }); }
  static bool Like(int a, int b) { return Math.Abs((a >> 16 & 255) - (b >> 16 & 255)) <= 3 && Math.Abs((a >> 8 & 255) - (b >> 8 & 255)) <= 3 && Math.Abs((a & 255) - (b & 255)) <= 3; }
  public static long LookMs;                                                      // 检查时看：抓画面用了多久
  /** 从 (cx,cy) 往四边走，走到底色变了的地方，就是那一条的边。点在字上也行：挑字缝里最长的那一竖来量高 */
  public static Rectangle Band(int[] px, int w, int t, int cx, int cy) {
    if (cx < 70 || cy < 30 || cx > w - 70 || cy > t - 12) return Rectangle.Empty; var hit = new Dictionary<int, int>(); int ground = 0, most = 0; for (int y = Math.Max(0, cy - 18); y <= Math.Min(t - 1, cy + 18); y += 2) for (int x = cx - 60; x <= cx + 60; x += 2) { int c = px[y * w + x] & 0xffffff, n; hit.TryGetValue(c, out n); hit[c] = ++n; if (n > most) { most = n; ground = c; } }
    int top = 0, end = -1; for (int x = cx - 60; x <= cx + 60; x++) { if (!Like(px[cy * w + x], ground)) continue; int a = cy, b = cy; while (a > 0 && cy - a < 170 && Like(px[(a - 1) * w + x], ground)) a--; while (b < t - 1 && b - cy < 170 && Like(px[(b + 1) * w + x], ground)) b++; if (b - a > end - top) { top = a; end = b; } }
    int high = end - top + 1; if (high < 40 || high > 170) return Rectangle.Empty; int row = (top + Math.Max(4, high / 11)) * w, l = cx, r = cx; Func<int, bool> on = x => Like(px[row + x], ground) || Like(px[row + Math.Max(0, x - 2)], ground) && Like(px[row + Math.Min(w - 1, x + 2)], ground);
    if (!on(cx)) return Rectangle.Empty; while (l > 1 && on(l - 1)) l--; while (r < w - 2 && on(r + 1)) r++; return r - l < high * 5 ? Rectangle.Empty : Rectangle.FromLTRB(l, top, r + 1, end + 1);
  }
  /** 那一条最左边挨着的一串东西（图标、名字、花、换一个）占着哪几列：隔开四十点以上就不算一串了。没有就回空 */
  static bool Label(int[] px, int w, Rectangle band, double s, out int from, out int to) {
    int ground = px[(band.Top + 5) * w + band.Left + band.Width / 2]; from = to = -1; int x0 = band.Left + (int)(5 * s), x1 = Math.Min(band.Right - 4, band.Left + (int)(560 * s)), y0 = band.Top + (int)(8 * s), y1 = band.Bottom - (int)(8 * s);
    for (int x = x0; x < x1; x++) { bool ink = false; for (int y = y0; y < y1 && !ink; y++) ink = !Like(px[y * w + x], ground); if (!ink) { if (to >= 0 && x - to > 40 * s) break; continue; } if (from < 0) { if (x - band.Left > 60 * s) return false; from = x; } to = x; } return from >= 0 && to - from > 90 * s;
  }
  static Spot Over(int[] px, int w, Rectangle band, string how) {
    double s = band.Height / 60.0; int a, b; bool has = Label(px, w, band, s, out a, out b); return new Spot { X = has ? (a + b + 1) / 2.0 : band.Left + 157 * s, Base = band.Top + 2 * s, S = s, How = how + (has ? "" : "，没有字") };
  }
  /** 一张 Claude 窗口自己的画（左上角是窗口的左上角）里，石头该摆在哪儿 */
  public static Spot Place_(int[] px, int w, int t, Point tip) {
    // 从下往上找金字：一行里有三点以上，往上二十四行算一处；旁边那一条得是扁长的，字挨着它左边
    for (int y = t - 4, skip = int.MaxValue; y > t / 4; y--) {
      if (y > skip) continue; int n = 0, at = -1; for (int x = 0; x < w && n < 3; x++) if (IsGold(px[y * w + x])) { if (at < 0 || x - at > 60) { at = x; n = 0; } n++; } if (n < 3) continue; int l = at, r = at, up = Math.Max(0, y - 24), all = 0; for (int v = up; v <= y; v++) for (int x = Math.Max(0, at - 260); x < Math.Min(w, at + 260); x++) if (IsGold(px[v * w + x])) { all++; if (x < l) l = x; if (x > r) r = x; }
      skip = up; if (all < 24) continue; var best = Rectangle.Empty; foreach (int dx in new[] { 14, 80, 160, 240, 330, 450 }) { var b = Band(px, w, t, r + dx, y - 8); if (b.Width > best.Width) best = b; } if (best.Width > 0 && l > best.Left && l - best.Left < best.Height * 2.6) return Over(px, w, best, "金字");
    }
    if (tip.X > 0 && tip.Y > 0 && tip.X < w && tip.Y < t) { var best = Rectangle.Empty; foreach (int dx in new[] { 0, 120, 260, 400, -120 }) { var b = Band(px, w, t, tip.X + dx, tip.Y); if (b.Width > best.Width) best = b; } if (best.Width > 0) return Over(px, w, best, "鼠标"); }
    return null;
  }
  public static Spot Look(Func<IntPtr, bool> isApp, Point tip = default(Point), Spot old = null) {
    var list = new List<IntPtr>(); var top = Win.GetForegroundWindow(); if (top != IntPtr.Zero && isApp(top)) list.Add(top); Win.EnumWindows((h, l) => { if (isApp(h) && !list.Contains(h) && Win.IsWindowVisible(h) && !Win.IsIconic(h)) list.Add(h); return true; }, IntPtr.Zero);
    foreach (var h in list) {
      Win.Box o; Win.GetWindowRect(h, out o); int w = o.R - o.L, t = o.B - o.T; if (w < 300 || t < 200) continue; var watch = Stopwatch.StartNew(); var px = new int[w * t];
      using (var b = new Bitmap(w, t, PixelFormat.Format32bppRgb)) { using (var g = Graphics.FromImage(b)) { var dc = g.GetHdc(); PrintWindow(h, dc, 2); g.ReleaseHdc(dc); } var d = b.LockBits(new Rectangle(0, 0, w, t), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb); Marshal.Copy(d.Scan0, px, 0, px.Length); b.UnlockBits(d); } LookMs = watch.ElapsedMilliseconds;
      var seat = new Rectangle(o.L, o.T, w, t); var s = Place_(px, w, t, tip.IsEmpty ? tip : new Point(tip.X - o.L, tip.Y - o.T)); if (s != null && (s.How == "金字" || old == null)) { s.X += o.L; s.Base += o.T; s.App = seat; return s; }
      if (old != null && old.App == seat) return new Spot { X = old.X, Base = old.Base, S = old.S, App = seat, How = "上回" };
    }
    return null;
  }

  // ── 尺寸，单位和她一样（人高 831）。和 dev/剑/lib.js 里的是同一组数 ──
  const double Whole = 1.95;                                                      // 石堆沉完的时候，剑也要整把沉下去：它比石堆高，得沉得快些
  const double StoneHigh = 330, StandUp = 258.5, SlotUp = 238, Deep = 205, Half = 300, Middle = 201.7, Longer = 1.093, Beside = 203.7;      // 她站的石面、缝离底边多高；剑插多深；剑长的一半；插在地上那把：正中离地多高、比石头里那把长几成、离她脚多远（画面左边）
  const double Yank = 1.117;                                                       // 片子里第几秒剑拔出来（dev/剑/片.sh 的 KEYS）
  Perch board; Stage ink; Kit kit; Film pull; Card.Tex pullTex; int pullAt; Reel arms, tape; Rectangle seat; double pullT, cross2; bool veiled, boardOn, inkStill; string worn; double keptX, keptY, rise, flash = 9, shake = 9; const int InkQuads = 120;
  readonly float[] dots = new float[InkQuads * 4 * Stage.Stride]; readonly List<int[]> runs = new List<int[]>(); int inks; readonly List<Mote> motes = new List<Mote>(); readonly List<double[]> trail = new List<double[]>();
  class Mote { public string Kind; public double X, Y, Vx, Vy, Fall, Big, Grow, Turn, Spin, Life, T, Alpha; public bool Light; }
  bool greeted; static bool armed_ = Has("stones") && Has("pull") && Has("arms"); static bool Has(string n) { return System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceInfo(n) != null; } bool Armed { get { return armed_; } }

  /** 第一回用之前就备好，叫的时候才不顿一下 */
  void Rack() {
    if (!Armed || stage == null || ink != null) return; if (board == null) board = new Perch("Claude 桌宠的剑"); if (arms == null) { arms = new Reel("arms"); tape = new Reel("pull"); } arms.Scale = k * Tallness / arms.Figure; kit = new Kit(k, small, marks);
    var order = new ushort[InkQuads * 6]; for (int n = 0; n < InkQuads; n++) for (int j = 0; j < 6; j++) order[n * 6 + j] = (ushort)(n * 4 + new[] { 0, 1, 2, 1, 3, 2 }[j]);
    ink = new Stage(); ink.Open(board.Handle, 64, 64, kit.Sheet, InkQuads * 4, order); foreach (var n in new[] { "sjump", "splant" }) arms.Get(stage, n); foreach (var n in new[] { "land", "jump", "base" }) if (reel.Has(n)) reel.Get(stage, n); Note("sword is ready"); if (!greeted) { greeted = true; Greet("here"); }
  }
  /** 换了大小、显卡掉线、要走了：都收起来 */
  void Unrack() { Unpull(); if (arms != null) arms.Clear(); if (ink != null) { ink.Dispose(); ink = null; } if (kit != null) { kit.Dispose(); kit = null; } if (board != null) board.Down(); boardOn = false; scene = Act_.None; worn = null; veiled = false; motes.Clear(); trail.Clear(); }
  void Unpull() { if (pull != null) { pull.Dispose(); pull = null; } if (pullTex != null) { Card.Free(pullTex); pullTex = null; } if (ink != null) ink.Film = null; pullAt = -1; }

  // ── 她跳过去、跳回来 ──
  double leapT, leapLong, leapHigh, leapX0, leapY0, leapX1, leapY1, cameFrom; Action leapThen; string leapPose; bool leapUp;
  void Leap(double x, double y, double wait, string air, Action then) {
    clip = null;
    leapX0 = fx; leapY0 = fy; leapX1 = x; leapY1 = y; double far = Math.Sqrt((x - fx) * (x - fx) + (y - fy) * (y - fy)); leapLong = Math.Min(.8, .36 + .0112 * Math.Sqrt(far)); leapHigh = 210 * k + far * .1; leapT = -wait; leapPose = air; leapUp = false; leapThen = then; Go(Do.Leap); hopT = -1; mirrored = false; pivotX = 0; pivotY = -400; act = null; looking = wanting = "base";
    if (worn == null && wait > 0) pose.Start().Then("land", 1e9, 1.6);              // 先蹲一下再起跳
  }
  double Leaping() {
    leapT += dt; if (leapT < 0) return 0; if (!leapUp) { leapUp = true; if (worn == null) pose.Snap(leapPose); Petals(2); } double u = leapT / leapLong;
    if (u >= 1) { fx = leapX1; fy = leapY1; pivotX = pivotY = 0; lean.V = lean.S = 0; var f = leapThen; leapThen = null; if (f != null) f(); return 0; }
    fx = leapX0 + (leapX1 - leapX0) * u; fy = leapY0 + (leapY1 - leapY0) * u - leapHigh * 4 * u * (1 - u); return Math.Max(-9, Math.Min(9, (leapX1 - leapX0) / leapLong / k * .0045)) * Math.Cos(u * Math.PI);      // 起跳往前倾，落地往回收
  }

  // ── 这一套从头到尾 ──
  static double Pop(double u) { u = u < 0 ? 0 : u > 1 ? 1 : u; double c = 1.35, v = u - 1; return 1 + (c + 1) * v * v * v + c * v * v; }      // 冒过头一点再坐稳
  double PileX { get { return spot.X; } } double PileY { get { return spot.Base; } } double SlotY { get { return spot.Base - SlotUp * k; } } double InStone { get { return SlotY + (Deep - Half) * k; } }
  void Seat_On(double l, double t, double r, double b) { seat = Rectangle.FromLTRB((int)Math.Floor(l), (int)Math.Floor(t), (int)Math.Ceiling(r), (int)Math.Ceiling(b)); boardOn = true; inkStill = false; }
  void Around() { Seat_On(PileX - Broad, PileY - 1800 * k, PileX + Broad, PileY + 60 * k); }
  double Broad { get { return Math.Max(860 * k, callW * spot.S * .5); } }          // 光要顺着整条往两边扫开
  /** 这一格该到哪一步了 */
  void Blade() {
    if (scene == Act_.None) { if (ink == null && clockT > 4 && !busy) Rack(); return; } st += dt; flash += dt; shake += dt; Blow();
    if ((hidden || leaving) && scene != Act_.Kept || state == Do.Held && scene != Act_.Kept && scene != Act_.SeekBack && scene != Act_.Return && scene != Act_.Settle && scene != Act_.Fade) { Abort(); return; }
    switch (scene) {
      case Act_.Seek:
        if (found != null) { Rack(); spot = lastSpot = found; Note("found by " + spot.How + " " + spot.X.ToString("0") + "," + spot.Base.ToString("0") + " x" + spot.S.ToString("0.00")); Unpull(); pull = new Film(tape); perch.Lift(true); board.Lift(true); cameFrom = fx; Around(); rise = 0; Set(Act_.Grow); Dust(12, 560); Leap(PileX, PileY - StandUp * k, .1, "jump", () => { pose.Snap("land"); shake = 0; Dust(5, 200); Go(Do.Pull); pullT = 0; cross2 = 0; Set(Act_.Pull); }); }
        else if (!seeking) { if (st < 1.6) Find(); else { Note("nowhere, hand " + hand.X + "," + hand.Y); Say_("no"); Set(Act_.None); } } break;
      case Act_.Grow: rise = Pop(st / .42); break;
      case Act_.Pull: {
        rise = 1; if (st > .07 && pose.At == "land" && !pose.Moving) pose.Snap("base"); if (pull == null || pull.Failed) { Say_("out"); Home(); break; }
        int at; if (pullAt < 0 && pull.Take(0, out at) == null || st < .11) break;                              // 头一帧解出来、她站稳了才开始走时间
        cross2 += dt / .09; if (cross2 >= 1) veiled = true; double was = pullT; pullT += dt; if (was < Yank - .14 && pullT >= Yank - .14) Say_("out"); if (was < Yank && pullT >= Yank) Burst(PileX, SlotY); if (pullT >= (pull.Count - 1.0) / pull.Fps) Home(); break; }
      case Act_.Part: rise = 1 - Ease(st / .34); if (st >= .34 && state != Do.Leap) Keep_(); break;
      case Act_.Kept: if (motes.Count == 0 && seat.Width > 300 * k) Seat_On(keptX - 130 * k, keptY - 700 * k, keptX + 130 * k, keptY + 6 * k); if (leaving || st > 200) { Set(Act_.Fade); break; } if (wantBack) { wantBack = false; Set(Act_.SeekBack); Find(); } break;
      case Act_.SeekBack: if (found != null) { spot = found; Note("back by " + spot.How); Fly_(); } else if (!seeking) { if (st < .9) Find(); else { Say_("in"); Set(Act_.Fade); } } break;
      case Act_.Return: rise = Pop(st / .38); if (st >= flyAt + flyLong) { Say_("in"); shake = 0; Burst(PileX, SlotY); Dust(8, 420); Set(Act_.Settle); } break;
      case Act_.Settle: rise = 1 - Ease((st - .62) / .34); if (st > .62 && st - dt <= .62) Dust(8, 520); if (st >= .98) Close(); break;
      case Act_.Fade: if (st >= .3) Close(); break;
    }
  }
  /** 拔出来了，举着跳回老地方，插在脚边 */
  void Home() {
    Unpull(); veiled = false; fade = 1; pose.Snap("base"); worn = "sjump"; Dust(8, 520); Set(Act_.Part); double x = Keep(cameFrom); ground = room.Bottom; keptX = x - Beside * k; keptY = ground; Both();
    Leap(x, ground, 0, null, () => { worn = "splant"; wornT = 0; homeX = fx; keptX = fx - Beside * k; keptY = ground; Slam(); Go(Do.Stand); act = "plant"; quiet = Roll(6, 12); Petals(3); });
  }
  double wornT;
  /** 剑从头顶抡下来，插进地里：左边划一道弧光，扬一点灰 */
  void Slam() { for (int i = 0; i < 26; i++) { double u = i / 25.0, a = -Math.PI / 2 - u * Math.PI * .92, r = (640 - 90 * u) * k; Add("glow", fx - 170 * k + Math.Cos(a) * r, ground - 560 * k + Math.Sin(a) * r * .92, 0, 0, 0, .3 + 1.15 * Math.Sin(Math.PI * Math.Pow(u, .8)), -.6, 0, .08 + .16 * u, .2 + .3 * u, true); } for (int i = 0; i < 7; i++) { double u = Roll(-1, 1); Add("dust", keptX + u * 50 * k, keptY - Roll(0, 14) * k, u * Roll(120, 280), Roll(-120, -20), 120, Roll(.25, .5), Roll(1, 2), Roll(-40, 40), Roll(.3, .55), Roll(.3, .5), false); } }
  /** 剑插好了，她松手 */
  void Keep_() { if (worn == "splant" && wornT < .16) return; rise = 0; Set(Act_.Kept); }
  /** 石堆那头、她落脚那头都盖住 */
  void Both() { Seat_On(Math.Min(PileX - Broad, keptX - 760 * k), Math.Max(Math.Min(PileY - 1800 * k, keptY - 1500 * k), room.Top - 200), Math.Max(PileX + Broad, keptX + 480 * k), Math.Max(PileY, keptY) + 60 * k); }
  double flyAt = .2, flyLong, flyWay;
  void Fly_() {
    double far = Math.Sqrt((PileX - keptX) * (PileX - keptX) + (InStone - keptY) * (InStone - keptY)); flyLong = Math.Min(1.0, .5 + .012 * Math.Sqrt(far)); flyWay = PileX < keptX ? -1 : 1; trail.Clear(); rise = 0; Dust(10, 560); Set(Act_.Return); perch.Lift(true); board.Lift(true);
    Both();
    if (state == Do.Stand && act == null) { if (Run_(PileX < fx ? "lookL" : "lookR")) stay = flyAt + flyLong + .5; else pose.Start().Then(PileX < fx ? "lookL" : "lookR", flyAt + flyLong + .25, 1.4).Then("base"); inBook = false; act = "glance"; }
  }
  /** 剑飞到哪儿了：往上拔起来，翻一个身，剑尖朝下扎进缝里 */
  void Flying(double t, out double x, out double y, out double turn) {
    double y0 = keptY - Middle * k; if (t < flyAt) { double u = t / flyAt; x = keptX + Math.Sin(t * 95) * 3.2 * k * (1 - u); y = y0 - 60 * k * u * u; turn = 0; return; }
    double q = Math.Min(1, (t - flyAt) / flyLong), s = q * (.62 + .38 * q * (.4 + .6 * q)), a = 1 - s, ax = keptX, ay = y0 - 60 * k, bx = keptX, by = ay - 620 * k, cx = PileX, cy = InStone - 760 * k, ex = PileX, ey = InStone;
    x = a * a * a * ax + 3 * a * a * s * bx + 3 * a * s * s * cx + s * s * s * ex; y = a * a * a * ay + 3 * a * a * s * by + 3 * a * s * s * cy + s * s * s * ey; turn = 360 * flyWay * Ease((s - .1) / .62);
  }
  void Close() { Unpull(); motes.Clear(); trail.Clear(); boardOn = false; if (board != null) board.Down(); perch.Lift(top); Set(Act_.None); }
  void Abort() { if (scene == Act_.Seek || scene == Act_.Grow || scene == Act_.Pull) Say_(scene == Act_.Seek ? "no" : "out"); else if (scene != Act_.Kept) Say_("in"); worn = null; veiled = false; if (state == Do.Leap || state == Do.Pull) { leapThen = null; pivotX = pivotY = 0; room = Room(new Point((int)fx, (int)fy)); ground = room.Bottom; vx = vy = 0; Go(Do.Fall); } fade = Math.Max(fade, .01); wantBack = false; Close(); }

  // ── 光、灰、火星 ──
  void Dust(int n, double wide) { for (int i = 0; i < n * 2; i++) { double u = (i + Roll(0, 1)) / n - 1; Add("dust", PileX + u * wide * k, PileY - Roll(0, 34) * k, u * Roll(60, 190), Roll(-110, -20), 90, Roll(.8, 1.5), Roll(.7, 1.4), Roll(-40, 40), Roll(.45, .85), Roll(.14, .3), false); } }
  void Burst(double x, double y) { flash = 0; for (int i = 0; i < 20; i++) { double a = Roll(-Math.PI, 0), v = Roll(380, 1150); Add("spot", x, y, Math.Cos(a) * v, Math.Sin(a) * v, 1500, Roll(.14, .3), -.3, 0, Roll(.35, .75), 1, true); } for (int i = 0; i < 7; i++) Add("petal", x + Roll(-90, 90) * k, y - Roll(0, 160) * k, Roll(-260, 260), Roll(-420, -160), 420, Roll(.5, .8), 0, Roll(-260, 260), Roll(.8, 1.4), 1, false); }
  void Add(string kind, double x, double y, double vx_, double vy_, double fall, double big, double grow, double spin, double life_, double alpha, bool light) { if (motes.Count < 70) motes.Add(new Mote { Kind = kind, X = x, Y = y, Vx = vx_, Vy = vy_, Fall = fall, Big = big, Grow = grow, Spin = spin, Turn = Roll(0, 360), Life = life_, Alpha = alpha, Light = light }); }
  void Blow() { for (int i = motes.Count - 1; i >= 0; i--) { var m = motes[i]; m.T += dt; if (m.T >= m.Life) { motes.RemoveAt(i); continue; } m.Vy += m.Fall * dt; m.Vx *= Math.Exp(-1.4 * dt); m.X += m.Vx * k * dt; m.Y += m.Vy * k * dt; m.Turn += m.Spin * dt; } }

  // ── 画 ──
  void Dot(double x, double y, double u, double v, double a) { int at = dotAt; dots[at] = (float)x; dots[at + 1] = (float)y; dots[at + 2] = (float)u; dots[at + 3] = (float)v; dots[at + 4] = dots[at + 5] = dots[at + 6] = 1; dots[at + 7] = (float)a; dotAt += Stage.Stride; }
  int dotAt; void Run(int which) { if (runs.Count > 0 && runs[runs.Count - 1][2] == which) runs[runs.Count - 1][1] += 6; else runs.Add(new[] { inks * 6, 6, which }); inks++; }
  /** 一件东西，定位点摆在屏幕的 (x,y)；light 是只加亮；cut 以下不画（只管竖着的） */
  void Ink_(string name, double x, double y, double turn, double wide_, double tall_, double alpha, bool light = false, double cut = 1e9) {
    Kit.Piece p; if (inks >= InkQuads || alpha <= .004 || !kit.All.TryGetValue(name, out p)) return; x -= seat.X; y -= seat.Y; cut -= seat.Y; double l = -p.Ax * wide_, r = (p.At.Width - p.Ax) * wide_, t = -p.Ay * tall_, b = (p.At.Height - p.Ay) * tall_, v1 = p.At.Height; if (turn == 0 && y + b > cut) { b = cut - y; v1 = (b - t) / tall_; if (b <= t) return; }
    double c = Math.Cos(turn * Math.PI / 180), s = Math.Sin(turn * Math.PI / 180), al = light ? -Math.Min(1, alpha) : Math.Min(1, alpha); for (int j = 0; j < 4; j++) { double px = j % 2 == 0 ? l : r, py = j / 2 == 0 ? t : b; Dot(x + px * c - py * s, y + px * s + py * c, p.At.X + (j % 2) * p.At.Width, p.At.Y + (j / 2) * v1, al); } Run(0);
  }
  void Trailing(double x, double y, double turn, double alpha) {      // 身后拖一道光
    trail.Add(new[] { x, y, turn }); if (trail.Count > 9) trail.RemoveAt(0); for (int i = 0; i < trail.Count - 1; i++) Ink_("sword", trail[i][0], trail[i][1], trail[i][2] == 0 ? .001 : trail[i][2], 1, 1, alpha * .3 * (i + 1) / trail.Count, true); }
  /** 她拔剑的那段片子：脚站在石面上，两边慢慢淡出去，和底下那张石头接成一片 */
  void PullMovie(double alpha) {
    int want = Math.Min(pull.Count - 1, (int)(pullT * pull.Fps)), got; var px = pull.Take(want, out got); if (pullTex == null) pullTex = ink.Make(pull.W, pull.H, 4, false); if (px != null && got != pullAt) { ink.Fill(pullTex, px); pullAt = got; } if (pullAt < 0) return; ink.Film = pullTex;
    double s = k * Tallness / pull.Figure, x0 = PileX - pull.FeetX * s - seat.X, y0 = PileY - StandUp * k - pull.FeetY * s - seat.Y, m = pull.W * .07; var xs = new[] { 0, m, pull.W - m, pull.W }; var al = new[] { 0.0, 1, 1, 0 };
    for (int i = 0; i < 3; i++) { for (int j = 0; j < 4; j++) { int c = i + j % 2; double v = (j / 2) * pull.H; Dot(x0 + xs[c] * s, y0 + v * s, xs[c], v, al[c] * alpha); } Run(2); }
  }
  void Inks() {
    inks = 0; dotAt = 0; runs.Clear(); if (kit == null) return; double jolt = shake < .3 ? Math.Sin(shake * 80) * 4 * k * (1 - shake / .3) : 0, r = Math.Max(0, rise), down = (1 - r) * StoneHigh * k, cut = PileY + (4 + 36 * Math.Max(0, Math.Min(1, (r - .8) / .2))) * k;      // 从那一条的上边后头冒出来，坐稳了才压住一点边
    bool pile = scene == Act_.Grow || scene == Act_.Pull || scene == Act_.Part || scene == Act_.Return || scene == Act_.Settle; double x = PileXs + jolt, y = pile ? PileY + down : 0; if (pile) Ink_("pile", x, y, 0, 1, 1, Math.Min(1, r * 6), false, cut);
    if (scene == Act_.Grow || scene == Act_.Pull && cross2 < 1) { double g = (st - .34) / .34; Ink_("sword", x, InStone + down * Whole, 0, 1, 1, Math.Min(1, r * 6), false, PileY); if (scene == Act_.Grow && g > 0 && g < 1) Ink_("spot", x, InStone - 180 * k + g * 330 * k, 0, 1.1, 1.1, Math.Sin(g * Math.PI) * .9, true); }
    if (scene == Act_.Return) { double sx, sy, turn, tall = Longer - (Longer - 1) * Math.Min(1, Math.Max(0, (st - flyAt) / flyLong * 1.6)); Flying(st, out sx, out sy, out turn); double lit = st < flyAt ? st / flyAt : 1; Ink_("glow", sx, sy, 0, 3.2, 3.2, .34 * lit, true); if (st > flyAt) Trailing(sx, sy, turn, 1); bool still = st < flyAt; double ground_ = turn == 0 ? keptY : 1e9, gy = still ? sy + Middle * k : sy; Ink_(still ? "rooted" : "sword", sx, gy, turn, 1, still ? 1 : tall, 1, false, ground_); Ink_(still ? "rooted" : "sword", sx, gy, turn, 1, still ? 1 : tall, .28 * lit, true, ground_); if (r > .5) Ink_("glow", PileX, SlotY, 0, 2.4, 1.1, .5 * (r - .5) * 2, true); if (st > flyAt && dice.NextDouble() < .7) Add("spot", sx + Roll(-60, 60) * k, sy + Roll(-140, 140) * k, Roll(-60, 60), Roll(-40, 90), 260, Roll(.1, .22), -.2, 0, Roll(.3, .6), .9, true); }
    if (scene == Act_.Settle) { double w = 6 * Math.Exp(-6.5 * st) * Math.Sin(st * 78), d = 16 * k * Math.Exp(-18 * st); if (st > .5) w = 0; Ink_("sword", x, InStone + down * Whole + d, w, 1, 1, 1, false, PileY); }      // 沉下去的时候剑尖不从底边露出来
    if (scene == Act_.Settle || scene == Act_.Return || scene == Act_.Grow || scene == Act_.Pull && cross2 < 1) Ink_("front", x, y, 0, 1, 1, Math.Min(1, r * 6), false, cut);
    if (scene == Act_.Pull && pull != null) PullMovie(Math.Min(1, cross2));
    if (scene == Act_.Kept || scene == Act_.SeekBack || scene == Act_.Fade) Ink_("rooted", keptX, keptY, 0, 1, 1, scene == Act_.Fade ? 1 - st / .3 : 1, false, keptY);
    foreach (var m in motes) { double u = m.T / m.Life, big = Math.Max(.02, m.Big * (1 + m.Grow * u)); Ink_(m.Kind, m.X, m.Y, m.Turn, big, big, m.Alpha * (m.Kind == "dust" ? Math.Sin(Math.PI * Math.Sqrt(u)) : 1 - u * u), m.Light); }
    if (flash < .5) { double u = flash / .5, a = (1 - u) * (1 - u); Ink_("glow", PileXs, SlotY, 0, 6 + 7 * u, 6 + 7 * u, a, true); Ink_("glow", PileXs, PileY - 90 * k, 0, 4 + (Broad / k / 75 - 4) * Ease(u), 1.5 * (1 - .5 * u), a, true); Ink_("glow", PileXs, SlotY - 420 * k, 0, .9 * (1 - u), 9, a * .8, true); }
  }
  double PileXs { get { return spot == null ? 0 : spot.X; } }
  /** 她画完以后画这一层：两扇窗口赶在同一次合成里换 */
  void InkPaint() {
    if (!boardOn || ink == null) return; if (scene == Act_.Kept && inkStill && board.On && motes.Count == 0) return; Inks(); ink.Size(seat.Width, seat.Height); board.Put(seat.X, seat.Y, seat.Width, seat.Height); ink.Paint(dots, runs, 0); inkStill = scene == Act_.Kept && motes.Count == 0;
  }
  /** 这一套正忙着：每一格都要画 */
  bool InScene { get { return scene != Act_.None && scene != Act_.Kept || motes.Count > 0; } }
}

/** 石头、剑、光、灰：从 画/stones.png 照现在的大小缩好，装成一张拼图。表在 画/stonemap.txt：名字、在图里的位置、定位点、一个单位几个像素 */
class Kit : IDisposable {
  public class Piece { public RectangleF At; public double Ax, Ay; }                // 在拼图里的位置；定位点离左上角多远（都是缩好以后的像素）
  public readonly Dictionary<string, Piece> All = new Dictionary<string, Piece>(); public Bitmap Sheet;
  public Kit(double k, Bitmap more, Dictionary<string, RectangleF> marks) {
    var from = new List<double[]>(); var names = new List<string>(); foreach (var line in Face.Text("stonemap").Split('\n')) { var a = line.Trim().Split(' '); if (a.Length < 8) continue; names.Add(a[0]); var v = new double[7]; for (int i = 0; i < 7; i++) v[i] = double.Parse(a[i + 1], CultureInfo.InvariantCulture); from.Add(v); }
    int w = 0, y = 2; var put = new List<Rectangle>(); foreach (var v in from) { double z = k / v[6]; int pw = (int)Math.Ceiling(v[2] * z) + 4, ph = (int)Math.Ceiling(v[3] * z) + 4; put.Add(new Rectangle(2, y, pw, ph)); w = Math.Max(w, pw + 4); y += ph + 2; }
    int puff = Math.Max(16, (int)(150 * k)); w = Math.Max(w, puff * 3 + 12); Sheet = new Bitmap(w, y + puff + 6 + (int)(120 * k), PixelFormat.Format32bppPArgb);
    using (var src = Face.Art("stones")) using (var g = Graphics.FromImage(Sheet)) {
      g.CompositingMode = CompositingMode.SourceCopy; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
      for (int i = 0; i < from.Count; i++) { var v = from[i]; double z = k / v[6]; var r = put[i]; g.DrawImage(src, new RectangleF(r.X + 2, r.Y + 2, (float)(v[2] * z), (float)(v[3] * z)), new RectangleF((float)v[0], (float)v[1], (float)v[2], (float)v[3]), GraphicsUnit.Pixel); All[names[i]] = new Piece { At = new RectangleF(r.X, r.Y, r.Width, r.Height), Ax = v[4] * z + 2, Ay = v[5] * z + 2 }; }
      // 三团软的：光（暖白）、灰（土色）、火星
      Soft_(g, "glow", 2, y, puff, Color.FromArgb(255, 255, 226, 160), 1.6); Soft_(g, "dust", 4 + puff, y, puff, Color.FromArgb(255, 188, 172, 150), 1.1); Soft_(g, "spot", 6 + puff * 2, y, puff, Color.FromArgb(255, 255, 246, 214), 4.5);
      RectangleF q; if (marks.TryGetValue("petal", out q)) { g.DrawImage(more, new RectangleF(2, y + puff + 2, q.Width, q.Height), q, GraphicsUnit.Pixel); All["petal"] = new Piece { At = new RectangleF(2, y + puff + 2, q.Width, q.Height), Ax = q.Width / 2, Ay = q.Height / 2 }; }
    }
  }
  void Soft_(Graphics g, string name, int x, int y, int size, Color c, double sharp) {
    using (var b = new Bitmap(size, size, PixelFormat.Format32bppPArgb)) {
      var d = b.LockBits(new Rectangle(0, 0, size, size), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb); var px = new byte[size * size * 4]; for (int v = 0; v < size; v++) for (int u = 0; u < size; u++) { double dx = (u + .5) / size * 2 - 1, dy = (v + .5) / size * 2 - 1, r = Math.Sqrt(dx * dx + dy * dy), a = r >= 1 ? 0 : Math.Pow(1 - r, sharp) * (1 - r * r); int i = (v * size + u) * 4; px[i] = (byte)(c.B * a); px[i + 1] = (byte)(c.G * a); px[i + 2] = (byte)(c.R * a); px[i + 3] = (byte)(255 * a); }
      Marshal.Copy(px, 0, d.Scan0, px.Length); b.UnlockBits(d); g.DrawImage(b, new Rectangle(x, y, size, size), new Rectangle(0, 0, size, size), GraphicsUnit.Pixel);
    }
    All[name] = new Piece { At = new RectangleF(x, y, size, size), Ax = size / 2.0, Ay = size / 2.0 };
  }
  public void Dispose() { if (Sheet != null) Sheet.Dispose(); Sheet = null; }
}
