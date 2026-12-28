// 看懂 Claude 的窗口这一眼：侧栏多宽、底色是什么、字从哪儿开始、哪些小格子上盖着别的东西（菜单、图片、弹出来的窗口）。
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
  public byte[] Words;                                         // 每一小格：字的后面是 255，离字越远越小，0 是没有字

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

  /** full 是整个窗口多宽（px 只有左边一块）；trace 认得旧版插件那张矢量的画，没有就是空；last 是上一眼 */
  public static Page Look(byte[] px, int w, int h, int full, Trace trace, Page last) {
    var p = new Page { W = w, H = h, Full = full, Across = w / Cell + 1, Down = h / Cell + 1 }; p.Open = new byte[p.Across * p.Down]; for (int i = 0; i < p.Open.Length; i++) p.Open[i] = 255;
    bool flat = Most(px, w, h, 3, 4, 1, 3, p.Ground) >= .82; bool same = last != null && last.Kind != Sort.None && last.H == h && last.Full == full;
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
    if (p.Kind == Sort.Plain && p.Edge > 0) { var line = new int[3]; if (Most(px, w, h, p.Edge, p.Edge + 1, 1, 4, line) > .7 && (Math.Abs(line[0] - p.Floor[0]) > 3 || Math.Abs(line[2] - p.Floor[2]) > 3)) p.Seam = line; }
    int col = p.Kind == Sort.Traced ? p.Column : last != null && same && last.Edge == p.Edge ? last.Column : p.Guess();
    p.Holes(px, trace, col); if (p.Kind == Sort.Plain && p.Dim == 1) { int c = p.FindColumn(px); p.Column = c > 0 ? c : p.Guess(); } else if (p.Kind == Sort.Plain) p.Column = col;
    p.FindWords(px);
    p.Rules(px, same && last.Edge == p.Edge && last.Kind == p.Kind && (p.Shut > 0 || p.Dim < 1) ? last : null);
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
  /** 字从哪儿开始：从侧栏往右，头一处连着几列都有东西的地方。盖着菜单的小格子不算 */
  int FindColumn(byte[] px) {
    int run = 0, first = 0; for (int x = Edge + 10; x < W - 4; x += 3) {
      int busy = 0; for (int y = 70; y < H - 14; y += 5) if (Open[y / Cell * Across + x / Cell] != 0 && !Near(px, (y * W + x) * 4, Floor, 5)) busy++;
      if (busy >= 4) { if (run++ == 0) first = x; if (run >= 3) return first; } else if (run > 0) run--;
    }
    return 0;
  }

  /** 哪些小格子上盖着东西：连成一片的亮的（图片、网页）都算；字左边那一大片里，成块的、底色不一样的也算（菜单、弹出来的窗口）。选中的那一行、字，都不算 */
  void Holes(byte[] px, Trace trace, int column) {
    int n = Across * Down; bool[] odd = new bool[n], lit = new bool[n];
    for (int c = 0; c < n; c++) {
      int x0 = c % Across * Cell, y0 = c / Across * Cell, all = 0, bright = 0, match = 0; if (x0 >= W || y0 >= H) continue; bool left = x0 + Cell / 2 < Edge; var ground = left ? Ground : Floor;
      for (int y = y0 + 1; y < y0 + Cell && y < H; y += 3) for (int x = x0 + 1; x < x0 + Cell && x < W; x += 3) {
        int i = (y * W + x) * 4; all++; if (px[i] > 110 || px[i + 1] > 110 || px[i + 2] > 110) bright++; if (!left && Kind == Sort.Traced ? trace.Fits(px, x, y, W) : Near(px, i, ground, 3)) match++;
      }
      if (all == 0) continue; bool traced = !left && Kind == Sort.Traced; lit[c] = !traced && bright * 100 >= all * 58; if (y0 < 60) continue; odd[c] = match * 100 < all * (traced ? 34 : 15) && (x0 + Cell <= column || Dim < 1);
    }
    Close(odd, 8, 6); Close(lit, 3, 3); foreach (var v in Open) if (v == 0) Shut++;
  }
  /** 字在哪儿。一小格里有几点很亮、又不是一整片亮，就是字（细线、图片不算）；再往四周大大地糊开，一段一段连成整片，边上很软：小团小团的暗影落在亮的脸上像脏。
      侧栏不算：侧栏不加蒙版。窗口窄的时候正文贴着侧栏，暗影到线左边半指宽就收完 */
  void FindWords(byte[] px) {
    int n = Across * Down; var hit = new float[n]; double k = Dim;
    for (int c = 0; c < n; c++) {
      int x0 = c % Across * Cell, y0 = c / Across * Cell, all = 0, lit = 0, rows = 0; if (x0 >= W || y0 >= H || Open[c] == 0) continue; var g = x0 + Cell / 2 < Edge ? Ground : Floor;
      for (int y = y0; y < y0 + Cell && y < H; y += 2) { bool any = false; for (int x = x0; x < x0 + Cell && x < W; x += 2) { int i = (y * W + x) * 4; all++; if (px[i + 1] - g[1] > 62 * k) { lit++; any = true; } } if (any) rows++; }
      if (lit >= 2 && rows >= 2 && lit < all * .62) hit[c] = 1;
    }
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
  /** 连成一片、够大的，整块让开 */
  void Close(bool[] on, int wide, int tall) {
    int n = on.Length; var seen = new bool[n]; var q = new List<int>(); for (int s = 0; s < n; s++) {
      if (!on[s] || seen[s]) continue; q.Clear(); q.Add(s); seen[s] = true; int l = Across, r = 0, t = Down, b = 0;
      for (int k = 0; k < q.Count; k++) { int c = q[k], x = c % Across, y = c / Across; l = Math.Min(l, x); r = Math.Max(r, x); t = Math.Min(t, y); b = Math.Max(b, y); if (x > 0 && on[c - 1] && !seen[c - 1]) { seen[c - 1] = true; q.Add(c - 1); } if (x < Across - 1 && on[c + 1] && !seen[c + 1]) { seen[c + 1] = true; q.Add(c + 1); } if (y > 0 && on[c - Across] && !seen[c - Across]) { seen[c - Across] = true; q.Add(c - Across); } if (y < Down - 1 && on[c + Across] && !seen[c + Across]) { seen[c + Across] = true; q.Add(c + Across); } }
      int bw = r - l + 1, bh = b - t + 1; if (bw >= wide && bh >= tall && q.Count >= bw * bh * .5) for (int y = t; y <= b; y++) for (int x = l; x <= r; x++) Open[y * Across + x] = 0;
    }
  }
}
