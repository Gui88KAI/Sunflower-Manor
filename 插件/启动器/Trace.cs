// 旧版插件的会话里，应用背景放着一张照原画描的矢量图。这里认得它（画/strip.jpg），好让 Face.cs 把它换成原画。
// 新版插件只放一片底色，用不着这个；哪天没有旧会话了，这个文件和 strip.jpg 可以一起去掉。
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

class Trace {
  const double Unit = 2.4, Lead = 10, Head = 106.88;            // strip.jpg：一个画布单位多少像素，最左是负多少，最上是多少（见 dev/主题/侧栏.html）
  readonly Bitmap art; public double Gain = 1; public readonly int[] Ground = { 21, 12, 11 };
  byte[] paint; int w, h; double fitted; double[] shown;         // 摆好的那张画；每一列露出来多少
  public Trace(Bitmap art) { this.art = art; }

  void Fit(int nw, int nh) {
    if (paint != null && w == nw && h == nh && fitted == Gain) return; double s = Place.S(nh), top = Place.Top(nh); w = nw; h = nh; fitted = Gain;
    using (var b = new Bitmap(w, h, PixelFormat.Format32bppRgb)) {
      using (var g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.Half; g.DrawImage(art, new RectangleF(0, 0, w, h), new RectangleF((float)(Lead * Unit), (float)((top - Head) * Unit), (float)(w / s * Unit), (float)(h / s * Unit)), GraphicsUnit.Pixel); }
      paint = Sheet.Bytes(b); Place.Dress(paint, new Rectangle(0, 0, w, h), h, Gain);
    }
  }
  /** 侧栏右边是不是那张画。是就回字从哪儿开始（应用的暗纱从哪儿变厚），不是回 0 */
  public int Look(byte[] px, int nw, int nh, int edge) {
    Fit(nw, nh); var ks = new List<double>(); var xs = new List<int>(); var vs = new List<double>();
    for (int x = edge + 4; x < w; x += 4) {
      ks.Clear(); for (int y = (int)(.3 * h); y < h - 150; y += 5) { int i = (y * w + x) * 4; double a = 0, v = 0; for (int c = 0; c < 3; c++) { a += paint[i + c] - Ground[c]; v += px[i + c] - Ground[c]; } if (a > 60 && v > .03 * a && v < 1.1 * a) ks.Add(v / a); }
      if (ks.Count < 12) continue; ks.Sort(); double m = ks[ks.Count / 2]; int near = 0; foreach (var k in ks) if (Math.Abs(k - m) < .05) near++; if (near > ks.Count * .42) { xs.Add(x); vs.Add(m); }
    }
    if (xs.Count < 20 || xs[0] > edge + 60) return 0; shown = new double[w]; double most = 0;
    for (int x = 0, n = 0; x < w; x++) { while (n < xs.Count - 1 && xs[n + 1] <= x) n++; shown[x] = x <= xs[0] ? vs[0] : n == xs.Count - 1 ? vs[n] : vs[n] + (vs[n + 1] - vs[n]) * (x - xs[n]) / (xs[n + 1] - xs[n]); most = Math.Max(most, x < edge ? 0 : shown[x]); }
    int all = 0, ok = 0; for (int y = (int)(.3 * h); y < h - 150; y += 7) for (int x = edge + 6; x < Math.Min(w, edge + 320); x += 9) { all++; if (Fits(px, x, y, w)) ok++; } if (ok < all * .6) return 0;
    for (int x = edge + 20; x < w; x++) if (shown[x] < most * .5) return x + 60; return w + 200;
  }
  /** 抄一份这张画现在的样子，比画亮一大截的点（字）透明度写 0，别的写 255 */
  public byte[] Copy(byte[] px, int stride, int from, int to) {
    var r = new byte[px.Length]; for (int y = 0; y < h; y++) for (int x = from; x < to && x < w; x++) {
      int i = (y * stride + x) * 4, j = (y * w + x) * 4; double k = shown[x]; bool isWord = true; for (int c = 0; c < 3; c++) if (px[i + c] - (Ground[c] + (paint[j + c] - Ground[c]) * k) < 45) { isWord = false; break; }
      r[i] = px[i]; r[i + 1] = px[i + 1]; r[i + 2] = px[i + 2]; r[i + 3] = (byte)(isWord ? 0 : 255);
    } return r;
  }
  /** 这一点露着的是不是那张画 */
  public bool Fits(byte[] px, int x, int y, int stride) { int i = (y * stride + x) * 4, j = (y * w + x) * 4; double k = shown[x]; for (int c = 0; c < 3; c++) if (Math.Abs(px[i + c] - (Ground[c] + (paint[j + c] - Ground[c]) * k)) > 16) return false; return true; }
}
