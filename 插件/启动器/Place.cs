// 半边脸在窗口里怎么摆、多亮。和 scene.ts（dev/主题/场景.js 里的 wrap）是同一个算法，改一处要改两处
using System;
using System.Drawing;

static class Place {
  /** 主题的暗纱颜色，按 蓝、绿、红 排，和抄下来的屏幕一样 */
  public static readonly double[] Tint = { 21, 12, 11 };
  static readonly double[] Dark = { 26, 16, 16 };
  public static double Smooth(double a, double b, double v) { var k = Math.Max(0, Math.Min(1, (v - a) / (b - a))); return k * k * (3 - 2 * k); }
  /** 一个画布单位在窗口里是多少像素。窗口矮于 1120 时不再缩小（.f） */
  public static double S(int h) { return Math.Max(1.35 * h, 1512) / 864; }
  /** 窗口最上面那一行，是画布上的第几个单位。最左边那一列是 0 */
  public static double Top(int h) { return (Math.Max(.653 * h, 731.36) - .486 * h) / S(h); }
  /** 画布上的一块，在窗口里占哪儿（像素） */
  public static Rectangle Box(int h, double u, double v, double w, double t) { double s = S(h), y = Top(h); int l = (int)Math.Floor(u * s), r = (int)Math.Ceiling((u + w) * s), a = (int)Math.Floor((v - y) * s), b = (int)Math.Ceiling((v + t - y) * s); return new Rectangle(l, a, r - l, b - a); }
  /** 把画的颜色变成背景里的样子：整体调亮、往右暗一点（#t）、最上面沉进暗里（.n）。px 一点四个字节，box 是它在窗口里的位置 */
  public static void Dress(byte[] px, Rectangle box, int h, double gain) {
    var night = new double[box.Height]; for (int y = 0; y < box.Height; y++) night[y] = 1 - Smooth(.072 * h, .376 * h, y + box.Y);
    for (int x = 0; x < box.Width; x++) {
      double dusk = .34 * Math.Max(0, Math.Min(1, (x + box.X - 270) / 200.0));
      for (int y = 0, i = x * 4; y < box.Height; y++, i += box.Width * 4) for (int c = 0; c < 3; c++) px[i + c] = (byte)((Math.Min(255, px[i + c] * gain) * (1 - dusk) + Tint[c] * dusk) * (1 - night[y]) + Dark[c] * night[y] + .5);
    }
  }
}
