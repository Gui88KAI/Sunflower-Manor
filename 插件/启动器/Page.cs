// 看懂 Claude 的窗口这一眼：侧栏多宽、底色是什么、字从哪儿开始、弹出来的菜单和小窗口四边在哪儿、哪些小格子上盖着别的东西（图片、网页、开着的大窗口）。
// 只看颜色，不读字、不存下来。给它的是 Claude 自己画的样子，不含我们贴上去的光。颜色一律按 蓝、绿、红 排。
using System;
using System.Collections.Generic;

class Page {
  public const int Cell = 12;                                  // 一小格多大，和 Face.cs 里着色那段的 12 是同一个数
  public enum Sort { None, Plain, Traced }                     // 看不懂；底是一个颜色；底下是应用自己那张矢量的画（旧版插件的会话）
  public Sort Kind; public int W, H, Full, Edge, Column; public double Dim = 1; public string Why = "";
  public readonly int[] Ground = new int[3], Floor = new int[3];       // 侧栏、侧栏右边的底色
  public bool IsLight { get { return Math.Max(Ground[0], Math.Max(Ground[1], Ground[2])) > 90; } }      // 浅色的页面：一眼就能认定
  int[] plain;                                                 // 没压暗的时候，侧栏的底色
  public int[] Seam;                                           // 侧栏右边那条细线的颜色，没有是空
  public int[] Head, Rule, Top, Low; public int HeadY = -1, TopY = -1, LowY = -1;      // 标题栏的底色、它下面那条横线；侧栏里顶上和底下的横线；各在第几行，没有是 -1
  public byte[] Open; public int Across, Down, Shut;           // 每一小格：255 露在外面，0 盖着；盖着的有几格
  public bool Maybe; bool odds; int oddAt;                      // 好像盖上来一块，还没看准，要马上再看一眼；已经知道有这么一块，从什么时候起
  public byte[] Words;                                         // 每一小格：字的后面是 255，离字越远越小，0 是没有字
  /** 应用弹出来的一块：菜单、小窗口、鼠标停着冒出来的小字条。四边连最外面那圈细线都算在里面，Round 是圆角多大，Fill 是它的底色，Since 是头一回看见它的时候 */
  public class Slip { public int X, Y, W, H, Round, Since; public int[] Fill; public bool Is(Slip o) { return X == o.X && Y == o.Y && W == o.W && H == o.H && Round == o.Round; } public override string ToString() { return X + "," + Y + " " + W + "x" + H + " r" + Round; } }
  public Slip[] Slips = new Slip[0]; readonly List<Slip> stay = new List<Slip>(), wait = new List<Slip>(); public static int Young = 900; byte[] lid; bool[] ink, inked; public int Lids; bool hasText;      // 弹着的；这一页自己的；还要再等等看的；每一小格：2 在它们底下，1 在影子里、不算正文；底下的有几格；哪些小格子里有字（原样的；被挡住的照上一眼）
  public int Waits { get { return wait.Count; } }
  int now = Environment.TickCount, born = Environment.TickCount, stir = Environment.TickCount - 100000;      // 这一眼是什么时候；这一页什么时候换上来的；字什么时候一下子变了一大半

  /** 深色界面的底色：暗、差不多是灰的。应用自己的是 25、31，我们的主题偏蓝 */
  static bool Dark(int[] c) { int hi = Math.Max(c[0], Math.Max(c[1], c[2])), lo = Math.Min(c[0], Math.Min(c[1], c[2])); return hi >= 8 && hi <= 46 && hi - lo <= 16; }
  static bool Near(byte[] px, int i, int[] c, int by) { return Math.Abs(px[i] - c[0]) <= by && Math.Abs(px[i + 1] - c[1]) <= by && Math.Abs(px[i + 2] - c[2]) <= by; }
  /** 这几列里最多的那个颜色，占多少 */
  static double Most(byte[] px, int w, int h, int x0, int x1, int dx, int dy, int[] to) {
    var hit = new Dictionary<int, int>(); int n = 0, top = 0, best = 0;
    for (int y = 66; y < h - 10; y += dy) for (int x = x0; x < x1 && x < w; x += dx) { int i = (y * w + x) * 4, k = px[i] | px[i + 1] << 8 | px[i + 2] << 16, v; n++; hit.TryGetValue(k, out v); hit[k] = ++v; if (v > top) { top = v; best = k; } }
    if (n == 0) return 0; to[0] = best & 255; to[1] = best >> 8 & 255; to[2] = best >> 16; int near = 0; foreach (var k in hit) if (Math.Abs((k.Key & 255) - to[0]) <= 2 && Math.Abs((k.Key >> 8 & 255) - to[1]) <= 2 && Math.Abs((k.Key >> 16) - to[2]) <= 2) near += k.Value; return near / (double)n;
  }
  /** 侧栏右边有一道线，那一列一个底色都没有。没有侧栏回 0 */
  int FindEdge(byte[] px) {
    for (int x = 140; x < Math.Min(W - 2, 620); x++) { int m = 0, n = 0; for (int y = 60; y < H - 8; y += 5) { n++; if (Near(px, (y * W + x) * 4, Ground, 2)) m++; } if (m < n * .03) return x; }
    return 0;
  }

  static int usual = 266;
  /** 有的页面侧栏和右边一个颜色，中间也没有线：左边还是一行一行的字、到老地方留着一道空，侧栏就还在 */
  bool HasList(byte[] px, int edge) {
    int rows = 0, busy = 0, gap = 0, clean = 0; for (int y = 66; y < H - 70; y += 6) {
      rows++; for (int x = 14; x < edge - 16; x += 3) if (!Near(px, (y * W + x) * 4, Ground, 40)) { busy++; break; }
      for (int x = edge - 8; x <= edge + 12; x += 4) { gap++; if (Near(px, (y * W + x) * 4, Ground, 6)) clean++; }
    } return busy > rows * .12 && clean > gap * .93;
  }

  /** full 是整个窗口多宽（px 只有左边一块）；trace 认得旧版插件那张矢量的画，没有就是空；last 是上一眼；turned 是什么时候换的会话（Environment.TickCount），0 是不知道 */
  public static Page Look(byte[] px, int w, int h, int full, Trace trace, Page last, int turned = 0) {
    var p = new Page { W = w, H = h, Full = full, Across = w / Cell + 1, Down = h / Cell + 1 }; p.Open = new byte[p.Across * p.Down]; for (int i = 0; i < p.Open.Length; i++) p.Open[i] = 255;
    double even = Most(px, w, h, 3, 4, 1, 3, p.Ground); bool same = last != null && last.Kind != Sort.None && last.H == h && last.Full == full;
    // 贴着左边弹一个大菜单，它的影子会把最左边染暗一截；底色还是上一眼那个，就还是它
    bool flat = even >= .82 || even >= .4 && same && last.Dim == 1 && last.plain != null && Math.Abs(p.Ground[0] - last.plain[0]) <= 2 && Math.Abs(p.Ground[1] - last.plain[1]) <= 2 && Math.Abs(p.Ground[2] - last.plain[2]) <= 2;
    // 底色整个按比例暗下去：上面弹了东西、点开了大图，应用把后面压暗了，有时压得只剩一两成。照没压暗时的底色比，画跟着一起暗，不收走。侧栏收起来时最左边也会暗一点（八成），那不算
    if (flat && same) { double hi = 0, lo = 9; for (int c = 0; c < 3; c++) { double r = (p.Ground[c] + .5) / Math.Max(1, last.plain[c] + .5); hi = Math.Max(hi, r); lo = Math.Min(lo, r); } if (hi < .72 && hi - lo < .16) p.Dim = Math.Max(.08, (hi + lo) / 2); }
    flat = flat && (Dark(p.Ground) || p.Dim < 1); p.plain = p.Dim < 1 ? last.plain : p.Ground;
    p.Edge = flat ? p.FindEdge(px) : 0; if (p.Dim < 1 && (p.Edge == 0 || p.Dim < .3)) p.Edge = last.Edge; else if (flat && p.Edge == 0 && usual < w - 60 && p.HasList(px, usual)) p.Edge = usual; if (p.Edge > 0 && p.Dim == 1) usual = p.Edge;
    int gap = Math.Min(26, Math.Max(12, w - p.Edge - 6)); double share = Most(px, w, h, p.Edge + 5, p.Edge + gap, 3, 3, p.Floor);
    if (share >= .5 && (Dark(p.Floor) || p.Dim < 1 && last.Kind == Sort.Plain)) p.Kind = Sort.Plain;
    else if (trace != null && (p.Column = trace.Look(px, w, h, p.Edge)) > 0) { p.Kind = Sort.Traced; Array.Copy(trace.Ground, p.Floor, 3); }
    else if (same && last.Kind == Sort.Traced && last.Miss < 4) { p.Miss = last.Miss + 1; p.Kind = Sort.Traced; p.Edge = last.Edge; p.Column = last.Column; Array.Copy(last.Floor, p.Floor, 3); }      // 偶尔一眼没看准，先照旧
    else if (Most(px, w, h, p.Edge + 8, w, 11, 9, p.Floor) >= .3 && Dark(p.Floor)) p.Kind = Sort.Plain;
    else if (p.Dim < 1 && last.Kind == Sort.Plain) { p.Kind = Sort.Plain; for (int c = 0; c < 3; c++) p.Floor[c] = (int)(last.Floor[c] * p.Dim / last.Dim); }      // 弹出来的东西把侧栏右边都盖住了
    else { p.Why = "ground " + string.Join(",", p.Ground) + " floor " + string.Join(",", p.Floor) + " " + share.ToString("0.00"); return p; }
    if (!flat && p.Kind == Sort.Plain && p.Edge == 0 && !Dark(p.Ground)) { p.Kind = Sort.None; p.Why = "not a dark page"; return p; }
    if (p.Kind == Sort.Plain && p.Edge > 0) { var line = new int[3]; double all = Most(px, w, h, p.Edge, p.Edge + 1, 1, 4, line); if ((all > .7 || all > .25 && same && last.Edge == p.Edge && last.Seam != null && !Far(line, last.Seam)) && (Math.Abs(line[0] - p.Floor[0]) > 3 || Math.Abs(line[2] - p.Floor[2]) > 3)) p.Seam = line; }
    p.ink = p.Ink(px); p.lid = new byte[p.Open.Length]; bool goesOn = same && last.Edge == p.Edge, isPage = goesOn && !Far(last.Floor, p.Floor); int col = p.Kind == Sort.Traced ? p.Column : goesOn ? last.Column : p.FindColumn(px); if (col <= 0) col = p.Guess();
    p.FindSlips(px, isPage ? last : null, turned); p.Holes(px, trace, col, last, !same || last.Maybe || last.odds); if (p.Kind == Sort.Plain && p.Dim == 1) p.Settle(px, isPage ? last : null); else if (p.Kind == Sort.Plain) p.Column = col;
    p.FindWords(goesOn && last.inked != null && last.inked.Length == p.Open.Length ? last.inked : null);
    p.Rules(px, same && last.Edge == p.Edge && last.Kind == p.Kind && (p.Shut + p.Lids > 0 || p.Maybe || p.Dim < 1) ? last : null);
    return p;
  }
  int Miss;

  /** 这一行里最多的颜色，占多少 */
  double Row(byte[] px, int y, int x0, int x1, int[] to) {
    var hit = new Dictionary<int, int>(); int n = 0, top = 0, best = 0; for (int x = x0; x < x1; x += 5) { int i = (y * W + x) * 4, k = px[i] / 2 | px[i + 1] / 2 << 8 | px[i + 2] / 2 << 16, v; n++; hit.TryGetValue(k, out v); hit[k] = ++v; if (v > top) { top = v; best = i; } }
    if (n == 0) return 0; for (int c = 0; c < 3; c++) to[c] = px[best + c]; int near = 0; for (int x = x0; x < x1; x += 5) if (Near(px, (y * W + x) * 4, to, 2)) near++; return near / (double)n;
  }
  static bool Far(int[] a, int[] b) { return Math.Max(Math.Abs(a[0] - b[0]), Math.Max(Math.Abs(a[1] - b[1]), Math.Abs(a[2] - b[2]))) > 6; }
  /** 找应用自己画的横线。弹了菜单挡着看不全的话，照上一眼的 */
  void Rules(byte[] px, Page last) {
    if (Edge < 100) return; int[] a = new int[3], up = new int[3], down = new int[3]; int x1 = Math.Min(W - 4, Edge + 230);
    if (Kind == Sort.Plain) for (int y = 30; y < 96 && y < H - 4; y++) if (Row(px, y, Edge + 6, x1, a) >= .9 && Row(px, y - 2, Edge + 6, x1, up) >= .6 && Row(px, y + 2, Edge + 6, x1, down) >= .6 && Far(a, up) && Far(a, down)) { HeadY = y; Rule = (int[])a.Clone(); Head = (int[])up.Clone(); break; }
    for (int y = 36; y < H - 4; y++) {
      if (Row(px, y, Edge - 90, Edge - 6, a) < .95 || !Far(a, Ground)) continue; var line = a; a = new int[3];      // 先看右边那一截，那儿没有字
      if (Row(px, y, 6, Edge - 6, a) < .45 || Far(a, line) || Row(px, y - 2, Edge - 90, Edge - 6, up) < .6 || Row(px, y + 2, Edge - 90, Edge - 6, down) < .6 || Far(up, Ground) || Far(down, Ground)) continue;
      if (y < 100) { if (TopY < 0) { TopY = y; Top = (int[])a.Clone(); } } else { LowY = y; Low = (int[])a.Clone(); }
    }
    if (last == null) return; double k = Dim / last.Dim; Func<int[], int[]> as_ = c => c == null || Math.Abs(k - 1) < .02 ? c : Array.ConvertAll(c, x => (int)(x * k + .5));
    if (HeadY < 0) { HeadY = last.HeadY; Head = as_(last.Head); Rule = as_(last.Rule); } if (TopY < 0) { TopY = last.TopY; Top = as_(last.Top); } if (LowY < 0) { LowY = last.LowY; Low = as_(last.Low); }
  }

  /** 没有字的时候，照应用平时的样子猜：字这一栏 1015 宽，摆在中间 */
  int Guess() { double room = (Full - Edge - 1015) / 2.0; return Edge + (int)(room > 105 ? room - 20 : 16); }
  /** 字从哪儿开始定下来。换了地方，就是换了一页：刚冒出来的那些是新的这页自己的，不是弹出来的 */
  void Settle(byte[] px, Page last) {
    int c = FindColumn(px); hasText = c > 0; Predicate<Slip> hides = q => q.X < last.Column + 40 && q.X + q.W > last.Column - 12, mine = q => q.X > Edge - 4 && q.Since == now;
    if (last == null || last.Dim < 1 || !hasText && !last.hasText) { }
    else if ((c == 0 || c > last.Column + 3) && (Array.Exists(Slips, hides) || wait.Exists(hides))) { c = last.Column; hasText = last.hasText; }      // 只是被弹出来的挡住了
    else if (Math.Abs(c - last.Column) > 40) { born = now; stay.AddRange(Array.FindAll(Slips, mine)); stay.AddRange(wait); wait.Clear(); Slips = Array.FindAll(Slips, q => !mine(q)); Cast(); c = FindColumn(px); hasText = c > 0; }
    Column = c > 0 ? c : Guess();
  }
  /** 字从哪儿开始：从侧栏往右，头一处连着几列都有东西的地方。盖着菜单的小格子不算 */
  int FindColumn(byte[] px) {
    int run = 0, first = 0; for (int x = Edge + 10; x < W - 4; x += 3) {
      int busy = 0; for (int y = 70; y < H - 14; y += 5) { int c = y / Cell * Across + x / Cell; if (Open[c] != 0 && lid[c] == 0 && !Near(px, (y * W + x) * 4, Floor, 5)) busy++; }
      if (busy >= 4) { if (run++ == 0) first = x; if (run >= 3) return first; } else if (run > 0) run--;
    }
    return 0;
  }

  // ── 弹出来的菜单、小窗口、小字条 ──
  static int Hi(int[] c) { return Math.Max(c[0], Math.Max(c[1], c[2])); }
  bool On(byte[] px, int x, int y, int[] c) { return x >= 0 && y >= 0 && x < W && y < H && Near(px, (y * W + x) * 4, c, 1); }
  /** 从这一点往一头走，走到不是这个颜色为止，回最后一个还是的 */
  int Run(byte[] px, int x, int y, int dx, int dy, int[] c) { while (On(px, x + dx, y + dy, c)) { x += dx; y += dy; } return dx != 0 ? x : y; }
  /** 边在哪儿：最靠外、又有几处都这么说的那个数（子菜单会压住半条边，压住的那几处都偏里）。by 是往外的方向，一个都没有回 none */
  static int Outer(List<int> a, int by, int none) { a.Sort((p, q) => (q - p) * by); for (int i = 0; i < a.Count; ) { int k = i; while (k < a.Count && a[k] == a[i]) k++; if (k - i >= Math.Max(2, a.Count * .08)) return a[i]; i = k; } return none; }
  /** 一整块颜色一样、比底色亮、四边是直的，外面还落着一圈影子，就是弹出来的。对话里的方块没有影子，不算。
      侧栏右边，页面刚换上来（Young 毫秒内）就在的，是页面自己的（输入框有的页面也带影子），记在 stay 里，不算；last 是同一页的上一眼，刚换了页面是空 */
  void FindSlips(byte[] px, Page last, int turned) {
    const int d = 6; int nx = (W - 3) / d, ny = (H - 3) / d, over = Math.Max(Hi(Ground), Hi(Floor)) + 8, tried = 0; var at = new int[nx * ny]; var seen = new int[nx * ny]; var hit = new Dictionary<int, int[]>(); List<Slip> found = new List<Slip>(), all = new List<Slip>();
    bool isTurned = false; if (last != null) { born = last.born; stir = last.stir; if (turned != 0 && turned - born > 0) { born = turned; isTurned = true; } } bool isNew = last == null || now - born < Young;
    if (last != null) foreach (var o in last.Slips) if ((!isNew || o.X <= Edge - 4 || born - o.Since >= 300) && Still(px, o)) found.Add(o);      // 上一眼认准的，还在就照旧
    for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) { int i = ((y * d + 3) * W + x * d + 3) * 4, s = y * nx + x; at[s] = -1; if (px[i] < over && px[i + 1] < over && px[i + 2] < over || px[i] > 120 || px[i + 1] > 120 || px[i + 2] > 120) continue; int[] v; at[s] = px[i] | px[i + 1] << 8 | px[i + 2] << 16; if (hit.TryGetValue(at[s], out v)) v[0]++; else hit[at[s]] = new[] { 1, s }; }
    var kinds = new List<KeyValuePair<int, int[]>>(hit); kinds.Sort((a, b) => b.Value[0] - a.Value[0]); var q = new List<int>();
    foreach (var kind in kinds) {
      int left = kind.Value[0]; if (left < 14 || all.Count >= 12 || ++tried > 12) break; var c = new[] { kind.Key & 255, kind.Key >> 8 & 255, kind.Key >> 16 };
      for (int s = kind.Value[1]; s < at.Length && left > 0 && all.Count < 12; s++) {
        if (at[s] != kind.Key) continue; left--; if (seen[s] == tried) continue; q.Clear(); q.Add(s); seen[s] = tried; int l = nx, r = 0, t = ny, b = 0;
        for (int k = 0; k < q.Count; k++) {      // 隔一格也连：菜单里有细线
          int x = q[k] % nx, y = q[k] / nx; l = Math.Min(l, x); r = Math.Max(r, x); t = Math.Min(t, y); b = Math.Max(b, y);
          for (int g = 0; g < 8; g++) { int by = g < 4 ? 1 : 2, u = x + (g % 4 == 0 ? by : g % 4 == 1 ? -by : 0), w = y + (g % 4 == 2 ? by : g % 4 == 3 ? -by : 0), z = w * nx + u; if (u < 0 || w < 0 || u >= nx || w >= ny || seen[z] == tried || at[z] < 0 || !On(px, u * d + 3, w * d + 3, c)) continue; seen[z] = tried; q.Add(z); }
        }
        if ((r - l + 1) * d < 42 || q.Count < 12 || q.Count < (r - l + 1) * (b - t + 1) * .3) continue; var p = Trim(px, c, l * d + 3, r * d + 3, t * d + 3, b * d + 3); if (p != null && !found.Exists(o => Over(p, o)) && !all.Exists(o => Near(p, o, 4))) all.Add(p);
      }
    }
    all.Sort((a, b) => b.W * b.H - a.W * a.H); Stir(all, last);
    foreach (var p in all) {
      // 侧栏里横着占满的一行（选中的、鼠标停着的）是应用自己的
      if (found.Count > 3) break; if (p.H < 64 && p.X < 20 && p.X + p.W <= Edge && p.X + p.W > Edge - 32 || found.Exists(o => Over(p, o)) || !Floats(px, p, found)) continue; bool isRight = p.X > Edge - 4;
      if (isRight && (isNew || last.stay.Exists(o => Math.Abs(o.X - p.X) < 6 && Math.Abs(o.X + o.W - p.X - p.W) < 6 && (Math.Abs(o.Y - p.Y) < 6 || Math.Abs(o.Y + o.H - p.Y - p.H) < 6)))) { if (!stay.Exists(o => Over(p, o))) stay.Add(p); }
      else if (isRight && now - stir < 200) { Maybe = true; wait.Add(p); }      // 整页的字正在变，多半是换会话：先等等，看清楚是不是新的那页自己的
      else { p.Since = now; found.Add(p); }
    }
    if (last != null && !isTurned) foreach (var o in last.stay) if (stay.Count < 6 && !stay.Exists(p => Over(p, o))) stay.Add(o);      // 这一眼被挡住了，也还记着
    Slips = found.ToArray(); Cast();
  }
  /** 上一眼有字的地方，这一眼没了三成：整页在变（换会话、翻页） */
  void Stir(List<Slip> all, Page last) {
    if (last == null || last.inked == null || last.inked.Length != ink.Length) return; int sum = 0, lost = 0; for (int c = 0; c < ink.Length; c++) { int x = c % Across * Cell, y = c / Across * Cell; if (!last.inked[c] || x < Edge || all.Exists(p => x + Cell > p.X && x < p.X + p.W && y + Cell > p.Y && y < p.Y + p.H)) continue; sum++; if (!ink[c]) lost++; }
    if (sum > 30 && lost > sum * .3) stir = now;
  }
  /** 把弹着的、还在等的，记到小格子上 */
  void Cast() {
    Array.Clear(lid, 0, lid.Length); Lids = 0; foreach (var o in new[] { Slips, wait.ToArray() }) foreach (var p in o) for (int y = Math.Max(0, (p.Y - 14) / Cell); y <= (p.Y + p.H + 30) / Cell && y < Down; y++) for (int x = Math.Max(0, (p.X - 16) / Cell); x <= (p.X + p.W + 16) / Cell && x < Across; x++) {
      bool under = x * Cell + Cell > p.X - 2 && x * Cell < p.X + p.W + 2 && y * Cell + Cell > p.Y - 2 && y * Cell < p.Y + p.H + 2; int i = y * Across + x; if (under && lid[i] != 2) Lids++; lid[i] = (byte)(under ? 2 : Math.Max((int)lid[i], 1));
    }
  }
  /** 上一眼认准的，这一眼还在不在：贴着四边，里头还是它的颜色、外头不是，就还在，四边照旧不重量。子菜单压住它一边，不会跟着晃 */
  bool Still(byte[] px, Slip p) {
    int good = 0, sides = 0; for (int side = 0; side < 4; side++) {
      bool lies = side < 2; int n = 0, hit = 0; for (int k = p.Round + 3; k < (lies ? p.W : p.H) - p.Round - 3; k += 5) {
        int x = lies ? p.X + k : side == 2 ? p.X + 2 : p.X + p.W - 3, y = !lies ? p.Y + k : side == 0 ? p.Y + 2 : p.Y + p.H - 3; if (x < 0 || y < 0 || x >= W || y >= H) continue;
        n++; if (On(px, x, y, p.Fill) && !On(px, lies ? x : side == 2 ? p.X - 1 : p.X + p.W, !lies ? y : side == 0 ? p.Y - 1 : p.Y + p.H, p.Fill)) hit++;
      }
      if (n < 3) continue; sides++; if (hit * 10 >= n * 7) good++;
    }
    return sides > 1 && good >= Math.Max(2, sides - 1);
  }
  static bool Near(Slip p, Slip o, int by) { return Math.Abs(p.X - o.X) < by && Math.Abs(p.Y - o.Y) < by && Math.Abs(p.X + p.W - o.X - o.W) < by && Math.Abs(p.Y + p.H - o.Y - o.H) < by; }
  /** 叠着一大半，就是同一块。菜单和它的子菜单只叠一点点 */
  static bool Over(Slip p, Slip o) { double w = Math.Min(p.X + p.W, o.X + o.W) - Math.Max(p.X, o.X), z = Math.Min(p.Y + p.H, o.Y + o.H) - Math.Max(p.Y, o.Y); return w > 0 && z > 0 && w * z > .5 * Math.Min(p.W * (double)p.H, o.W * (double)o.H); }
  /** 大概在这一块里，把四边一点不差地找出来 */
  Slip Trim(byte[] px, int[] c, int l, int r, int t, int b) {
    List<int> a = new List<int>(), z = new List<int>(); for (int y = t; y <= b; y += 3) { if (On(px, l, y, c)) a.Add(Run(px, l, y, -1, 0, c)); if (On(px, r, y, c)) z.Add(Run(px, r, y, 1, 0, c)); } int x0 = Outer(a, -1, -1), x1 = Outer(z, 1, -1); if (x0 < 0 || x1 - x0 < 42) return null;
    // 贴着左右两边各走一趟：鼠标停着的那一行颜色不一样，会把中间截断，边上这一溜是通的
    int mid = -1; for (int k = 0; k <= (b - t) / 2 + 1 && mid < 0; k++) foreach (int y in new[] { (t + b) / 2 + k, (t + b) / 2 - k }) if (On(px, x0 + 1, y, c) && On(px, x1 - 1, y, c)) { mid = y; break; } if (mid < 0) return null;
    int up = Math.Min(Run(px, x0 + 1, mid, 0, -1, c), Run(px, x1 - 1, mid, 0, -1, c)), down = Math.Max(Run(px, x0 + 1, mid, 0, 1, c), Run(px, x1 - 1, mid, 0, 1, c));
    a.Clear(); z.Clear(); int in_ = Math.Min(22, (x1 - x0) / 4); for (int x = x0 + in_; x < x1 - in_; x += 3) { if (On(px, x, up, c)) a.Add(Run(px, x, up, 0, -1, c)); if (On(px, x, down, c)) z.Add(Run(px, x, down, 0, 1, c)); } int y0 = Outer(a, -1, up), y1 = Outer(z, 1, down); if (y1 - y0 < 20) return null;
    // 圆角：最上面、最下面那一行，离边几个点才开始有整块的颜色（要连着三点：边上有一点是混出来的，碰巧一样）
    bool cut = x1 >= W - 2; int miss = 99; foreach (int y in new[] { y0, y1 }) { int k = 0; while (k < 30 && !(On(px, x0 + k, y, c) && On(px, x0 + k + 1, y, c) && On(px, x0 + k + 2, y, c))) k++; miss = Math.Min(miss, k); k = 0; while (k < 30 && !(On(px, x1 - k, y, c) && On(px, x1 - k - 1, y, c) && On(px, x1 - k - 2, y, c))) k++; if (!cut) miss = Math.Min(miss, k); }
    // 外面那一圈细线比里面亮
    int ring = 0; foreach (var o in new[] { new[] { x0 - 1, mid }, new[] { x1 + 1, mid }, new[] { (x0 + x1) / 2, y0 - 1 }, new[] { (x0 + x1) / 2, y1 + 1 } }) if (o[0] >= 0 && o[1] >= 0 && o[0] < W && o[1] < H) { int i = (o[1] * W + o[0]) * 4; if (px[i] + px[i + 1] + px[i + 2] > c[0] + c[1] + c[2] + 14) ring++; } ring = ring >= 2 ? 1 : 0;
    var p = new Slip { X = x0 - ring, Y = y0 - ring, W = x1 - x0 + 1 + ring * 2, H = y1 - y0 + 1 + ring * 2, Round = miss < 2 || miss > 28 ? 0 : miss + 1 + ring, Fill = c }; if (cut) p.W += 60; return p;      // 伸到画布外面去了：右边那条边不在这儿
  }
  /** 是浮着的吗：下边外面落着影子，比底色暗；底下垫着图片、别的方块，就看是不是越往外越亮，一点一点地亮（一下子亮很多的，是下一行的字和底）。到底了看两边。
      挨着别的弹出来的（others）那一截不看：那是人家的影子 */
  bool Floats(byte[] px, Slip p, List<Slip> others) {
    int n = 0, dark = 0, low = p.Y + p.H; Func<int, int, int> sum = (x, y) => { int i = (y * W + x) * 4; return px[i] + px[i + 1] + px[i + 2]; }; Func<int, int> floor = x => { var g = x < Edge ? Ground : Floor; return g[0] + g[1] + g[2]; }; Func<int, int, bool> far = (x, y) => !others.Exists(o => x > o.X - 30 && x < o.X + o.W + 30 && y > o.Y - 30 && y < o.Y + o.H + 46);
    for (int x = Math.Max(0, p.X + p.Round + 4); x < p.X + p.W - p.Round - 4 && x < W && low + 1 < H; x += 4) if (far(x, low)) { int a = Math.Min(sum(x, low), sum(x, low + 1)); n++; if (a * 100 < floor(x) * 82) dark++; else if (low + 16 < H) { int b = sum(x, low + 7), c = sum(x, low + 16); if (a * 100 < b * 94 && a * 100 > b * 62 && b * 100 < c * 99 && b * 100 > c * 70) dark++; } }
    if (n < 6) for (int y = Math.Max(0, p.Y + p.H / 3); y < low - p.Round && y < H; y += 5) foreach (int x in new[] { p.X - 2, p.X + p.W + 1 }) if (x >= 0 && x < W && far(x, y)) { n++; if (sum(x, y) * 100 < floor(x) * 84) dark++; } return n >= 6 && dark >= n * .5;
  }

  /** 哪些小格子上盖着东西：连成一片的亮的（图片、网页），画让开；应用把后面压暗了、开着的大窗口没认出四边的，也让开。
      平时一块颜色不一样的不让开：露出来的是应用的黑底，画里空出一块黑最难看（侧栏挨着的两行都亮着就是这样：选中的那行、鼠标停着的那行，凑起来有六格高）。
      字左边那一大片里冒出一块没认出来的，只是不拿它当正文，免得字从哪儿开始认错 */
  void Holes(byte[] px, Trace trace, int column, Page last, bool sure) {
    int n = Across * Down; bool[] odd = new bool[n], lit = new bool[n]; bool dims = Dim < 1, isOld = Kind == Sort.Traced, isNew = now - born < Young;
    for (int c = 0; c < n; c++) {
      int x0 = c % Across * Cell, y0 = c / Across * Cell, all = 0, bright = 0, match = 0; if (x0 >= W || y0 >= H) continue; bool left = x0 + Cell / 2 < Edge; var ground = left ? Ground : Floor;
      for (int y = y0 + 1; y < y0 + Cell && y < H; y += 3) for (int x = x0 + 1; x < x0 + Cell && x < W; x += 3) {
        int i = (y * W + x) * 4; all++; if (px[i] > 110 || px[i + 1] > 110 || px[i + 2] > 110) bright++; if (!left && Kind == Sort.Traced ? trace.Fits(px, x, y, W) : Near(px, i, ground, 3)) match++;
      }
      if (all == 0 || lid[c] > 0) continue; bool traced = !left && isOld; lit[c] = !traced && bright * 100 >= all * 58; if (y0 < 60) continue; odd[c] = match * 100 < all * (traced ? 34 : 15) && (dims || x0 + Cell <= column && (isOld || !left && !isNew));
    }
    // 头一回看见一大块不一样的：多半是菜单正淡出来，还半透明，四边认不准，马上再看一眼。后面压暗的时候要有十格高才算大窗口，侧栏里挨着的两三行没这么高
    if (Close(odd, 8, dims ? 10 : 6, false, dims || isOld && sure)) { if (dims || sure) odds = true; else Maybe = true; oddAt = last != null && last.oddAt != 0 ? last.oddAt : now; if (!dims && !isOld && now - oddAt < 1500) for (int c = 0; c < n; c++) if (odd[c]) for (int k = 0; k < 9; k++) { int x = c % Across + k % 3 - 1, y = c / Across + k / 3 - 1; if (x >= 0 && y >= 0 && x < Across && y < Down && lid[y * Across + x] == 0) lid[y * Across + x] = 1; } } Close(lit, 3, 3, true, true); foreach (var v in Open) if (v == 0) Shut++;
  }
  /** 一小格里有几点很亮、又不是一整片亮，就是字（细线、图片不算） */
  bool[] Ink(byte[] px) {
    var to = new bool[Open.Length]; double k = Dim; for (int c = 0; c < to.Length; c++) {
      int x0 = c % Across * Cell, y0 = c / Across * Cell, all = 0, lit = 0, rows = 0; if (x0 >= W || y0 >= H) continue; var g = x0 + Cell / 2 < Edge ? Ground : Floor;
      for (int y = y0; y < y0 + Cell && y < H; y += 2) { bool any = false; for (int x = x0; x < x0 + Cell && x < W; x += 2) { int i = (y * W + x) * 4; all++; if (px[i + 1] - g[1] > 62 * k) { lit++; any = true; } } if (any) rows++; }
      to[c] = lit >= 2 && rows >= 2 && lit < all * .62;
    } return to;
  }
  /** 字的后面要暗一点。有字的小格子往四周大大地糊开，一段一段连成整片，边上很软：小团小团的暗影落在亮的脸上像脏。
      侧栏不算：侧栏不加蒙版。窗口窄的时候正文贴着侧栏，暗影到线左边半指宽就收完。
      被弹出来的东西挡住的照上一眼的（was）：弹一下菜单，四周的画不该跟着忽明忽暗 */
  void FindWords(bool[] was) {
    int n = Across * Down; var hit = new float[n]; inked = new bool[n]; for (int c = 0; c < n; c++) if (lid[c] == 2 ? was != null && was[c] : ink[c] && Open[c] != 0) { hit[c] = 1; inked[c] = true; }
    Words = new byte[n]; int bar = Math.Min(Across, (Edge + Cell / 2) / Cell);
    for (int y = 0; y < Down; y++) for (int x = 0; x < bar; x++) hit[y * Across + x] = 0;
    hit = Soft(hit, 3.6, true); hit = Soft(hit, 4.2, false);
    for (int c = 0; c < n; c++) {
      int x = c % Across; double v = Math.Max(0, Math.Min(1, (hit[c] - .035) / .17)); v = v * v * (3 - 2 * v);
      if (x < bar) { double s = Math.Max(0, 1 - (bar - x) / 5.0); v *= s * s * (3 - 2 * s); }
      Words[c] = (byte)(v * 255);
    }
  }
  float[] Soft(float[] a, double s, bool flat) {
    int r = (int)Math.Ceiling(s * 2.5); var k = new double[r + 1]; for (int i = 0; i <= r; i++) k[i] = Math.Exp(-i * i / (2 * s * s)); double sum = k[0]; for (int i = 1; i <= r; i++) sum += 2 * k[i]; var b = new float[a.Length];
    for (int y = 0; y < Down; y++) for (int x = 0; x < Across; x++) { double v = 0; for (int i = -r; i <= r; i++) { int u = flat ? x + i : x, w = flat ? y : y + i; if (u < 0 || w < 0 || u >= Across || w >= Down) continue; v += a[w * Across + u] * k[Math.Abs(i)]; } b[y * Across + x] = (float)(v / sum); } return b;
  }
  /** 连成一片、够大的让开。whole 是整个方框（图片：里面暗的角落也算它的）；不然横着看、竖着看都夹在它中间的才算：旁边连着个小按钮的话，方框会多出一大条，露出底下的黑 */
  bool Close(bool[] on, int wide, int tall, bool whole, bool go) {
    bool any = false; int n = on.Length; var seen = new bool[n]; var q = new List<int>(); for (int s = 0; s < n; s++) {
      if (!on[s] || seen[s]) continue; q.Clear(); q.Add(s); seen[s] = true; int l = Across, r = 0, t = Down, b = 0;
      for (int k = 0; k < q.Count; k++) { int c = q[k], x = c % Across, y = c / Across; l = Math.Min(l, x); r = Math.Max(r, x); t = Math.Min(t, y); b = Math.Max(b, y); if (x > 0 && on[c - 1] && !seen[c - 1]) { seen[c - 1] = true; q.Add(c - 1); } if (x < Across - 1 && on[c + 1] && !seen[c + 1]) { seen[c + 1] = true; q.Add(c + 1); } if (y > 0 && on[c - Across] && !seen[c - Across]) { seen[c - Across] = true; q.Add(c - Across); } if (y < Down - 1 && on[c + Across] && !seen[c + Across]) { seen[c + Across] = true; q.Add(c + Across); } }
      int bw = r - l + 1, bh = b - t + 1; if (bw >= wide && bh >= tall && q.Count >= bw * bh * .5) {
        any = true; if (!go) continue;
        var x0 = new int[Down]; var x1 = new int[Down]; var y0 = new int[Across]; var y1 = new int[Across]; for (int y = t; y <= b; y++) { x0[y] = Across; x1[y] = -1; } for (int x = l; x <= r; x++) { y0[x] = Down; y1[x] = -1; }
        foreach (int c in q) { int x = c % Across, y = c / Across; x0[y] = Math.Min(x0[y], x); x1[y] = Math.Max(x1[y], x); y0[x] = Math.Min(y0[x], y); y1[x] = Math.Max(y1[x], y); }
        for (int y = t; y <= b; y++) for (int x = x0[y]; x <= x1[y]; x++) if (y >= y0[x] && y <= y1[x]) Open[y * Across + x] = 0;
        if (whole) for (int y = t; y <= b; y++) for (int x = l; x <= r; x++) Open[y * Across + x] = 0;
      }
    }
    return any;
  }
}
