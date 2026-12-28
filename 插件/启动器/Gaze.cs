// 她往哪儿看、什么时候眨眼、什么时候有光走过头发：只算出这一刻的几个数，画是 Face.cs 的事
using System;

/** 她往哪儿看、什么时候眨眼。只算数，不碰窗口 */
class Gaze {
  public double Lid, X, Y, Glow = .5, Run = -1;           // Lid 0 睁开 1 闭上；X、Y 瞳孔挪多少（画布单位）；Glow 眼里的光；Run 头发上那道光走到哪儿 0–1，没有是 -1
  public bool Moving;                                     // 这一刻还在动，要一格一格画
  public bool Working { get { return working; } }         // 正在写，她看着字

  const int Shut = 90, Hold = 40, Open = 170, Blinks = Shut + Hold + Open;      // 眨一下：闭、停、睁
  const int Up = 260, Bright = 900, Fade = 1300, Sweep = 1700;                  // 亮起来、亮着、暗回去；头发上的光走完
  const int Gazing = 3400, Quiet = 600000;                                      // 看新图案停多久；多久没动静就歇着
  static readonly double[,] Read = { { 3, 3 }, { 6, 3 }, { 9, 3 }, { 2, 4 }, { 6, 4 }, { 9, 4 } };      // 一行一行地扫，和 motion.ts 的 READING 一样
  const long Never = long.MaxValue / 4;

  readonly Random dice = new Random(20261224);
  double fx, fy, tx, ty; long go = -Never; int span = 1;  // 从哪儿看到哪儿，什么时候开始挪、挪多久
  long blink = -Never, again = Never, next = Never;       // 这一下眨眼从什么时候开始；紧接着再眨一下；平时的下一下
  long shine = -Never, sweep = -Never, step = Never, back = Never, called; int line;      // 眼里亮、头发上的光、扫下一处、从图案上看回来；上一次有人叫；扫到第几处
  bool working, began, was;

  double Between(double a, double b) { return a + (b - a) * dice.NextDouble(); }
  static double Soft(double p) { p = p < 0 ? 0 : p > 1 ? 1 : p; return p * p * p * (p * (p * 6 - 15) + 10); }      // 两头慢中间快
  static double Dart(double p) { p = p < 0 ? 0 : p > 1 ? 1 : p; var q = 1 - p; return 1 - q * q * q * (1 + 1.6 * p); }      // 先快后慢，停下来不顿
  bool Asleep(long t) { return t - called > Quiet; }

  /** 从现在看着的地方挪到 x,y，at 时开始 */
  void Look(double x, double y, long at, long t) {
    See(t); double d = Math.Sqrt((x - X) * (x - X) + (y - Y) * (y - Y)); if (d < .001 && Math.Abs(tx - x) + Math.Abs(ty - y) < .001) return;
    fx = X; fy = Y; tx = x; ty = y; go = at; span = (int)(180 + 80 * Math.Min(1, d / 8) + .5);
  }
  void See(long t) { if (t >= go) { double k = Dart((t - go) / (double)span); X = k >= 1 ? tx : fx + (tx - fx) * k; Y = k >= 1 ? ty : fy + (ty - fy) * k; } else { X = fx; Y = fy; } }
  /** 眨一下。正眨着就不重来 */
  void Blink(long t) { if (t < blink + Blinks) return; blink = t; again = Never; next = t + Gap(t); }
  int Gap(long t) { return (int)(Asleep(t) ? Between(18000, 23000) : Between(4500, 9000)); }
  void Onward(long t) { step = t + (long)Between(2600, 3400); }

  /** work 开始写、done 写完了、rest 停下、mark 换了模型 */
  public void Act(string what, long t) {
    if (!began) Begin(t); called = t;
    if (what == "work") { if (working) return; working = true; back = Never; line = 0; Blink(t); Look(Read[0, 0], Read[0, 1], t + Shut - 10, t); Onward(t); }
    else if (what == "done") { working = false; step = back = Never; Blink(t); Look(0, 0, t + Shut - 10, t); shine = sweep = t + Shut + Hold + 30; }
    else if (what == "mark") { step = Never; Look(8, -5, t, t); back = t + span + Gazing; if (next < back) next = back; }
    else if (what == "rest") Home(t);
  }
  /** 停下来，看回你 */
  void Home(long t) { working = false; step = back = Never; if (tx != 0 || ty != 0) { Blink(t); Look(0, 0, t + Shut - 10, t); } }
  void Begin(long t) { began = true; called = t; next = t + (long)Between(2500, 4500); }

  /** 走到 t 毫秒 */
  public void Step(long t) {
    if (!began) Begin(t);
    if (working && Asleep(t)) Home(t);                     // 十分钟没有新消息：不扫了，看回来，只偶尔眨一下
    if (t >= back) { back = Never; Blink(t); if (working) { Look(Read[line, 0], Read[line, 1], t + Shut - 10, t); Onward(t); } else Look(0, 0, t + Shut - 10, t); }
    if (t >= step) {                                       // 扫下一处；该眨眼了就趁换行的时候眨，人看书也是这样
      line = (line + 1) % Read.GetLength(0); bool turn = line % 3 == 0; if (next - t < (turn ? 3000 : 300)) Blink(t);
      Look(Read[line, 0], Read[line, 1], blink == t ? t + Shut - 10 : t, t); Onward(t);
    }
    if (t >= again) { again = Never; blink = t; }
    if (t >= next && t >= blink + Blinks && (step == Never || step - t > 700 || step < t)) { Blink(t); if (dice.Next(9) < 2) again = t + Blinks + (long)Between(70, 130); }
    See(t);
    double p = t - blink; Lid = p < 0 || p >= Blinks ? 0 : p < Shut ? Soft(p / Shut) : p < Shut + Hold ? 1 : 1 - Soft((p - Shut - Hold) / Open);
    p = t - shine; Glow = p < 0 || p >= Up + Bright + Fade ? .5 : p < Up ? .5 + .5 * Soft(p / Up) : p < Up + Bright ? 1 : 1 - .5 * Soft((p - Up - Bright) / Fade);
    p = t - sweep; Run = p < 0 || p >= Sweep ? -1 : Soft2(p / Sweep);
    bool now = t < blink + Blinks || t < go + span || again != Never || t < shine + Up + Bright + Fade || t < sweep + Sweep;
    Moving = now || was; was = now;                        // 停下来的那一格也要画，才落得准
  }
  static double Soft2(double p) { return p * p * (3 - 2 * p); }
}
