// 没有显卡（或者显卡用不了）的机器：同一张原画，由处理器画好一张贴上去，只眨眼，头发不飘。亮暗的算法和 Face.cs 里着色那段一样。
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

class Plain : IDisposable {
  static readonly int[] Ground = { 21, 12, 11 };
  readonly Sheet sheet = new Sheet("Claude 半边脸"); readonly Bitmap lids = Face.Art("lids"); readonly Gaze gaze = new Gaze(); readonly Stopwatch clock = Stopwatch.StartNew();
  Scene s, drawn; byte[] art, put, mist; int w, h, iw, ih, oy, lid; float[] kx, ky; Rectangle eye;

  public void Act(string what) { if (what != "work") gaze.Act(what, clock.ElapsedMilliseconds); }
  public void Show(Scene to) {
    s = to; if (!s.On || s.Under != null) { Down(); return; }      // 底下还有应用自己那张矢量的画：没法只加光，等新版插件
    bool isNew = drawn == null || w != s.W || h != s.H; if (!isNew && drawn.Open == s.Open && drawn.Slips == s.Slips && Math.Abs(drawn.Edge - s.Edge) < 3 && Math.Abs(drawn.Column - s.Column) < 6 && drawn.Text == s.Text && drawn.Middle == s.Middle && drawn.Dim == s.Dim) return;
    if (isNew) { w = s.W; h = s.H; double S = Place.S(h); iw = (int)Math.Round(648 * S); ih = (int)Math.Round(864 * S); oy = -(int)Math.Round(Place.Top(h) * S); using (var b = Face.Fit(iw, ih)) art = Sheet.Bytes(b); if (mist == null) using (var b = Face.Fit(MistW, MistH)) mist = Sheet.Bytes(b); put = new byte[w * h * 4]; eye = Rectangle.Intersect(new Rectangle((int)(Face.LidAt[0] * iw), (int)(Face.LidAt[1] * ih) + oy, (int)(Face.LidAt[2] * iw), (int)(Face.LidAt[3] * ih)), new Rectangle(0, 0, w, h)); }
    drawn = s; Levels(); Fill(art, iw, -oy, new Rectangle(0, 0, w, h), 0); lid = 0;
  }
  static float Ramp(float a, float b, float v) { float k = Math.Max(0, Math.Min(1, (v - a) / (b - a))); return k * k * (3 - 2 * k); }
  void Levels() {
    kx = new float[w]; ky = new float[h]; float back = Math.Min(130, s.Edge * .5f);
    for (int x = 0; x < w; x++) kx[x] = (s.Edge < 1 ? s.Middle : s.Side + (s.Middle - s.Side) * Ramp(-back, s.Edge + back, x)) * (1 + (s.Text / s.Middle - 1) * Ramp(s.Column - 160, s.Column - 6, x)) * s.Dim;
    for (int y = 0; y < h; y++) ky[y] = .72f + .28f * Ramp(0, 130, y);
  }
  float Hole(int x, int y) { if (s.Open == null) return 1; float u = Math.Max(0, (x + .5f) / Page.Cell - .5f), v = Math.Max(0, (y + .5f) / Page.Cell - .5f); int a = Math.Min(s.Across - 1, (int)u), b = Math.Min(s.Down - 1, (int)v), c = Math.Min(s.Across - 1, a + 1), d = Math.Min(s.Down - 1, b + 1); u -= a; v -= b; return ((s.Open[b * s.Across + a] * (1 - u) + s.Open[b * s.Across + c] * u) * (1 - v) + (s.Open[d * s.Across + a] * (1 - u) + s.Open[d * s.Across + c] * u) * v) / 255; }
  const int MistW = 42, MistH = 56;
  /** 糊开的画，第 c 种颜色：缩得很小的那张，软软地放大 */
  float Haze(int x, int y, int c) { float u = Math.Max(0, Math.Min(MistW - 1.01f, x / (float)iw * MistW - .5f)), v = Math.Max(0, Math.Min(MistH - 1.01f, (y - oy) / (float)ih * MistH - .5f)); int a = (int)u, b = (int)v, i = (b * MistW + a) * 4 + c; u -= a; v -= b; return (mist[i] * (1 - u) + mist[i + 4] * u) * (1 - v) + (mist[i + MistW * 4] * (1 - u) + mist[i + MistW * 4 + 4] * u) * v; }
  /** 弹出来的小窗口盖着这一点几成；shade 是它落的影子留下几成亮 */
  float Cover(int x, int y, ref float shade) {
    float most = 0; foreach (var p in s.Slips) {
      if (x < p.X - 50 || y < p.Y - 50 || x > p.X + p.W + 50 || y > p.Y + p.H + 60) continue; float big = Math.Max(0, Math.Min(1, (p.H - 28) / 90f)), o = Off(x + .5f, y + .5f, p, p.Round), on = Math.Max(0, Math.Min(1, .5f - o)), far = Math.Max(0, Off(x + .5f, y + .5f - 3 - 6 * big, p, p.Round + 2 + 6 * big)); most = Math.Max(most, on); shade *= 1 - Face.Glass[2] * (float)Math.Exp(-far * far / (70 + 350 * big)) * (1 - on);
    } return most;
  }
  static float Off(float x, float y, Page.Slip p, float r) { float a = Math.Abs(x - p.X - p.W * .5f) - p.W * .5f + r, b = Math.Abs(y - p.Y - p.H * .5f) - p.H * .5f + r, u = Math.Max(a, 0), v = Math.Max(b, 0); return (float)Math.Sqrt(u * u + v * v) + Math.Min(Math.Max(a, b), 0) - r; }
  /** src 一行 stride 点、从第 top 行起，对着 r 这一块；算成要加的光，贴上去 */
  void Fill(byte[] src, int stride, int top, Rectangle r, int left) {
    bool slips = s.Slips != null && s.Slips.Length > 0; var warm = new[] { 1.4f, 4.2f, 14f };
    for (int y = r.Y; y < r.Bottom; y++) for (int x = r.X; x < r.Right; x++) {
      int i = (y * w + x) * 4, j = ((y + top) * stride + x - left) * 4; float k = kx[x] * ky[y] * (s.Shut ? Hole(x, y) : 1), lid = 0, shade = 1; if (slips) { lid = Cover(x, y, ref shade); k *= shade * (1 - lid); } float away = lid > 0 ? 1 - Ramp(.87f, .992f, x / (float)iw) : 0; for (int c = 0; c < 3; c++) { float v = (src[j + c] - Ground[c]) * k; if (lid > 0) v += (Math.Max(0, Haze(x, y, c) - Ground[c]) * Face.Glass[0] * .9f + warm[c]) * lid * away * s.Dim * s.Dim; put[i + c] = (byte)(v <= 0 ? 0 : v >= 255 ? 255 : v + .5f); }
    }
    sheet.Put(at.X, at.Y, w, h, put, 255, r.Width == w ? (Rectangle?)null : r);
  }
  Point at;
  public void Sit(IntPtr under, int l, int t) { if (s == null || !s.On || s.Under != null || put == null) return; if (at.X != l || at.Y != t || !sheet.On) { at = new Point(l, t); sheet.Put(l, t, w, h, put, 255); } sheet.Raise(under); }
  public void Down() { sheet.Down(); }
  /** 眨眼走一格。回 true 是正在眨，要接着来 */
  public bool Step(long now, bool isTest = false) {
    if (s == null || !sheet.On && !isTest || lids == null) return false; gaze.Step(clock.ElapsedMilliseconds); int count = lids.Height / Face.LidH, to = gaze.Lid < .02 ? 0 : Math.Min(count, (int)Math.Ceiling(gaze.Lid * count)); if (to == lid) return gaze.Lid > 0; lid = to;
    if (to == 0) { Fill(art, iw, -oy, eye, 0); return false; }
    using (var b = new Bitmap(eye.Width, eye.Height, PixelFormat.Format32bppRgb)) {
      using (var g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.PixelOffsetMode = PixelOffsetMode.Half; g.DrawImage(lids, new Rectangle(0, 0, eye.Width, eye.Height), new Rectangle(0, (to - 1) * Face.LidH, Face.LidW, Face.LidH), GraphicsUnit.Pixel); }
      var px = Sheet.Bytes(b); for (int y = 0; y < eye.Height; y++) for (int x = 0; x < eye.Width; x++) { float m = Math.Min(Math.Min(x, eye.Width - 1 - x) / (float)eye.Width, Math.Min(y, eye.Height - 1 - y) / (float)eye.Height), k = Ramp(0, .14f, m); if (k >= 1) continue; int i = (y * eye.Width + x) * 4, j = ((y + eye.Y - oy) * iw + x + eye.X) * 4; for (int c = 0; c < 3; c++) px[i + c] = (byte)(art[j + c] + (px[i + c] - art[j + c]) * k); }
      Fill(px, eye.Width, -eye.Y, eye, eye.X);
    }
    return true;
  }
  public byte[] Last { get { return put; } } public int Lid { get { return lid; } }      // 检查时用
  public void Dispose() { sheet.Dispose(); if (lids != null) lids.Dispose(); }
}
