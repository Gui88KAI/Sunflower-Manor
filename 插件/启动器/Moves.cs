// 桌宠平时的动作：整段的片子，整个人一起动。
// 帧在 画/moves.bin（格式同 reel.bin，名字是「哪段/第几格」），每段怎么放在 画/moves.txt，怎么做的见 dev/桌宠/整段/说明.md。
// 哪段还没有，就照旧用关键姿势（Reel.cs 的 Poses）。
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;

class Moves {
  /** 一段：几格、每秒几格；From 到 To 来回转圈（两头已经接好），没有就从头放到尾；Out 是收尾从第几格起，比 From 还靠前就是把开头倒着放回去（书怎么拿出来就怎么收回去）；Soft 慢的动作两格之间叠着过渡；Speed 走路每秒走多远（单位，人高 831）；Start 从第几格起步；Via 转圈时走到这几格才去收尾，免得歪着头就换（走路那段：只在两脚并拢的这几格停）；转身那段的 Out 是转到第几格就迈开步子；Of 借另一段的画；Plant 脚不离地：画里跳起来的几格放低到贴着地 */
  public class Clip { public int Count, From, To, Out, Start; public int[] Via = new int[0]; public string Of; public bool Plant; public double Fps, Speed; public bool Soft, Loops; }
  readonly Dictionary<string, Clip> all = new Dictionary<string, Clip>(); readonly Reel reel;
  public Moves() {
    if (Assembly.GetExecutingAssembly().GetManifestResourceInfo("moves") == null) return; reel = new Reel("moves") { Room = 110L << 20 };
    foreach (var line in Face.Text("movelist").Split('\n')) { var a = line.Trim().Split(' '); if (a.Length < 8) continue; Func<int, int> n = i => int.Parse(a[i], CultureInfo.InvariantCulture); all[a[0]] = new Clip { Count = n(1), Fps = double.Parse(a[2], CultureInfo.InvariantCulture), From = n(3), To = n(4), Out = n(5), Soft = n(6) == 1, Speed = double.Parse(a[7], CultureInfo.InvariantCulture), Loops = n(4) > n(3), Start = a.Length > 8 ? n(8) : 0, Via = a.Length > 9 && a[9] != "-" ? Array.ConvertAll(a[9].Split(','), int.Parse) : new int[0], Of = a.Length > 10 && a[10] != "-" ? a[10] : a[0], Plant = a.Length > 11 && a[11] == "1" }; }
  }
  public bool Has(string name) { return name != null && all.ContainsKey(name); }
  public Clip this[string name] { get { return all[name]; } }
  /** 照她现在多大备图 */
  public void Fit(double tall) { if (reel != null) { reel.Clear(); reel.Scale = tall / reel.Figure; } }
  public void Clear() { if (reel != null) reel.Clear(); }
  public Cell Get(Stage stage, string name, int i) {
    var m = all[name]; var c = reel.Get(stage, m.Of + "/" + i); double up = -(c.Y + c.H); if (!m.Plant || up < 1) return c;
    return new Cell { Tex = c.Tex, W = c.W, H = c.H, X = c.X, Y = c.Y + up, Alpha = c.Alpha, Used = c.Used };
  }
}

partial class Pet {
  readonly Moves moves = new Moves(); string clip; double clipT, clipRate = 1, stay; bool clipOut, clipGo, clipBack; Cell ghost; double blend = 1, blendLong = .12, gap; string source = "", after; double glanceAt;
  /** 放一段；没有这段回 false，照旧用关键姿势。from 从第几格起（不写就照这一段自己的），back 倒着放 */
  bool Run_(string name, int from = -1, bool back = false) { if (!moves.Has(name)) return false; clip = name; clipT = (from < 0 ? moves[name].Start : from) / moves[name].Fps; clipRate = 1; stay = 0; clipOut = clipGo = false; clipBack = back; pose.Snap("base"); return true; }
  int ClipAt { get { var c = moves[clip]; return Math.Max(0, Math.Min(c.Count - 1, (int)(clipT * c.Fps))); } }
  /** 该收尾了：有收尾的跳到收尾那一段（要等走到差不多的地方就记着，到了再去），没有就停 */
  void Leave() {
    if (clip == null || clipBack) return; var c = moves[clip]; bool rewind = c.Out > 0 && c.Out < c.From;
    if (!clipOut && (rewind ? ClipAt <= c.Out : clip.StartsWith("look") && ClipAt < c.From)) { clipBack = clipOut = true; return; }      // 还没做到位就要收：原路退回去
    if (rewind) { if (!clipOut) { clipBack = clipOut = true; clipT = (c.Out + .9) / c.Fps; ghost = shown; blend = 0; blendLong = .16; gap = double.NaN; } return; }
    if (c.Out > 0 && !clipOut && ClipAt < c.Out) { clipGo = !Array.Exists(c.Via, v => Math.Abs(v - ClipAt) < 2) && c.Via.Length > 0; if (clipGo) return; clipOut = true; clipT = (c.Out + .01) / c.Fps; ghost = shown; blend = 0; blendLong = .16; gap = double.NaN; } else if (c.Out <= 0) clip = null; }
  void Advance() {
    if (clip == null) return; if (clip == "sleep" && sleep <= 0 || state != Do.Stand && state != Do.Walk && state != Do.Peek && !(clip == "held" && (state == Do.Held || state == Do.Fall))) { clip = null; after = null; return; } var c = moves[clip]; clipT += dt * (clipBack ? -clipRate : clipRate); if (clipGo) Leave(); if (stay > 0 && (stay -= dt) <= 0) Leave(); if (clip == null) return;
    if (clipBack ? clipT <= 0 : false) { clip = null; clipBack = false; if (after != null) { var next = after; after = null; Play(next); } } else if (clipBack) { }
    else if (c.Loops && !clipOut) { while (clipT * c.Fps >= c.To) clipT -= (c.To - c.From) / c.Fps; } else if (clipT * c.Fps >= c.Count - .5) { clip = null; if (after != null) { var next = after; after = null; Play(next); } }
  }

  // ── 走路：转过去、走、转回来，都是整段的画 ──
  double walkWant, walkFrom; string then;      // 收好书、转回正面以后要走到哪儿；从哪儿起步的；到了以后再做什么
  bool Turning { get { return clip == "turnR" || clip == "turnL"; } }
  bool Strides(bool right) { return moves.Has(right ? "walkR" : "walkL") && moves.Has(right ? "turnR" : "turnL"); }
  /** 头在哪儿：最上面三成的正中间（离脚底中间多远，像素）。换到另一段时照着它对齐，头不左右跳 */
  static double Mid(Cell c) { double sum = 0, n = 0; for (int y = 0; y < c.H * 3 / 10; y++) for (int x = 0; x < c.W; x++) if (c.Alpha[y * c.W + x] > 128) { sum += x; n++; } return c.X + (n > 0 ? sum / n : c.W / 2.0); }
  void Slide(Cell from) { if (from != null) fx += Math.Max(-30 * k, Math.Min(30 * k, Mid(from) - Mid(moves.Get(stage, clip, ClipAt)))); }
  /** 走到哪儿停：只在两脚并拢的那几格停得下来，挑离要去的地方最近的 */
  double Stop_(double to) {
    var c = moves[clip]; double way = clip == "walkR" ? 1 : -1, per = c.Speed * k / c.Fps, far = (to - fx) * way, best = double.NaN; int long_ = c.To - c.From, now = ClipAt;
    foreach (int v in c.Via) for (int n = 0; n < 60; n++) { double d = (((v - now) % long_ + long_) % long_ + n * long_) * per; if (d > 1 && Keep(fx + way * d) == fx + way * d && (double.IsNaN(best) || Math.Abs(d - far) < Math.Abs(best - far))) best = d; }
    return double.IsNaN(best) ? to : fx + way * best;
  }
  /** 往 to 走。手里有书先收好，正往别处走先转回来 */
  void Stride(double to) {
    bool right = to > fx; string go = right ? "walkR" : "walkL", turn = right ? "turnR" : "turnL";
    if (state == Do.Walk && clip == go) { walkTo = Stop_(to); return; }
    if (Turning && clip == turn) { if (clipBack) { clipBack = false; clipRate = 1.4; Go(Do.Walk); act = after = null; } walkTo = to; return; }
    if (state == Do.Walk) Halt(); if (clip == "read" || Turning) { walkWant = to; Play("march"); return; }
    Go(Do.Walk); act = after = null; inBook = mirrored = false; looking = wanting = "base"; hopT = -1; Run_(turn); clipRate = 1.4; walkTo = to;
  }
  /** 转到能迈步的那一格，就走起来 */
  void Set_off() { var was = shown; Run_(clip == "turnR" ? "walkR" : "walkL"); Slide(was); walkFrom = fx; walkTo = Stop_(walkTo); }
  /** 停下，转回正面。半路叫停：脚的样子和转身接得上就从那儿转，不然从侧身站好的那一格转 */
  bool Face_() {
    if (!Turning && clip != "walkR" && clip != "walkL") return false; if (Turning) { if (state == Do.Walk) { clipBack = true; clipRate = 1.6; } }
    else { var c = moves[clip]; int at = ClipAt, long_ = c.To - c.From, off_ = Math.Abs(at - c.Start) % long_; var was = shown; string turn = clip == "walkR" ? "turnR" : "turnL"; if (!moves.Has(turn)) return false; var t = moves[turn]; Run_(turn, Math.Min(off_, long_ - off_) <= 3 ? t.Out : t.Count - 1, true); clipRate = 1.4; Slide(was); }
    Go(Do.Stand); act = "front"; after = null; if (then != null) { act = after = then; then = null; } quiet = Pause_(); return true;
  }

  /** 这一刻画哪张。整段的动作慢的时候，这一格和下一格叠着过渡；换到别的动作，也叠着过渡一小下，不突然跳：两张的头本来不在一处，就从脚底起顺着斜过去，头一直只有一个 */
  void Choose(out Cell a, out Cell b, out double u) {
    b = null; u = 0; string src = "";
    if (worn != null && arms != null && arms.Has(worn)) { src = "!" + worn; a = arms.Get(stage, worn); }
    else if (clip != null) { src = clip; var c = moves[clip]; int i = ClipAt; a = moves.Get(stage, clip, i); if (c.Soft) { int n = i + 1; if (c.Loops && !clipOut && n >= c.To) n = c.From; if (n < c.Count && n != i) { b = moves.Get(stage, clip, n); u = Math.Max(0, Math.Min(1, clipT * c.Fps - i)); } } }
    else a = reel.Get(stage, pose.Frame());
    if (src != source) { if (!src.StartsWith("!") && !source.StartsWith("!") && shown != null && (state == Do.Stand || state == Do.Walk || state == Do.Held || state == Do.Peek) && scene != Act_.Pull && !(ghost != null && blend < .3)) { ghost = shown; blend = 0; blendLong = source == "sleep" ? .28 : .12; } source = src; gap = double.NaN; }      // 刚开始过渡又换了一段：看得见的还是原来那张，接着从它化过去，不跳
    if (ghost != null && double.IsNaN(gap)) { gap = state == Do.Held ? 0 : Math.Max(-60 * k, Math.Min(60 * k, Mid(ghost) - Mid(a))); blendLong = Math.Max(blendLong, .12 + .08 * Math.Min(1, Math.Abs(gap) / (45 * k))); }
    if (blend < 1) { blend = Math.Min(1, blend + dt / blendLong); if (blend >= 1) ghost = null; }
  }
  /** 她的一张画，摆在脚底中间；slot 是交给显卡的第几张；over 是头那么高的地方往旁边挪多少，脚不动 */
  void Put_(Cell c, double alpha, int slot, double over = 0) {
    if (c == null || quads >= Quads || alpha <= .003) return; int at = quads * 4 * Stage.Stride; for (int j = 0; j < 4; j++) { double lx = c.X + (j % 2) * c.W, ly = c.Y + (j / 2) * c.H, x, y; Place(lx + over * -ly / (710 * k), ly, out x, out y); Vertex(at + j * Stage.Stride, x, y, (j % 2) * c.W, (j / 2) * c.H, alpha); } parts.Add(new[] { quads * 6, 6, slot }); quads++;
  }
}
