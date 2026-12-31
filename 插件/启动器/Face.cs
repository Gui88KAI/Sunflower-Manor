// 半边脸怎么画。画的就是那张原画（画/face.jpg，已经打好光），不是描出来的：
//   · 头发轻轻飘，花是硬的不动；瞳孔跟着鼠标挪；眨眼换成补好的那几格眼皮
//   · 描线的那一圈金边跟着鼠标流：鼠标像一盏灯，近处的线亮，线上最亮的那一段总是横着灯的，灯一挪，金光就顺着线滑过去。只有线是金的，头发、花、脸都照原画。
//     每条线往哪走在 画/flow.png 里（检查/flow.cs 从线稿和原画算的），一笔从头到尾的先后在 light.png 里。鼠标停久了，灯自己慢慢转
//   · 这些全由显卡一点一点算，和本地那页（claude-startup/home.js 里的 FRAG）是一套写法，灯光已经打在素材里（dev/主题/原画.html）
//   · 只往上加光。侧栏、字后面暗一点，中间没有字的地方就是原画的样子；盖着图片的小格子不加
//   · 应用弹出来的菜单、小窗口是磨砂玻璃：画贴着它的边走，外面落一圈影子，它自己底下透出一点糊开的画，边上一道细细的暖光
// 画的事都在自己的线程里，主线程（Side.cs）只管把“窗口现在长什么样”递过来。
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;

/** 窗口现在长什么样。做好以后不再改，要变就换一份 */
class Scene {
  public bool On, Pause; public int W, H, L, T, Full;           // 露不露出来；被别的窗口盖着，先歇着；画布多大、在屏幕哪儿；整个窗口多宽
  public int Edge, Column;                                      // 侧栏到哪儿；字从哪儿开始
  public float Text = .3f, Middle = 1, Side = .34f, Dim = 1;    // 字后面、中间、侧栏左边各多亮；应用把后面压暗了，这里跟着暗
  public int[] Seam, Floor, Ground;                             // 侧栏右边那条细线、线右边和左边的底色（蓝、绿、红）；没有线是空
  public int[] Head, Rule, Top, Low; public int HeadY = -1, TopY = -1, LowY = -1;      // 标题栏的底色、它下面那条线；侧栏顶上和底下的线；各在第几行，没有是 -1
  public byte[] Open; public int Across, Down;                  // 一小格一小格：255 露在外面，0 盖着别的东西
  public byte[] Words;                                          // 字的后面 255，没有字 0；和 Open 一样大
  public Page.Slip[] Slips;                                     // 应用弹出来的菜单、小窗口，最多四块
  public byte[] Under;                                          // 底下要是应用自己那张矢量的画，这里是它的样子：换成原画
  public Scene Copy() { return (Scene)MemberwiseClone(); }
  bool? shut; public bool Shut { get { if (shut == null) { shut = false; if (Open != null) foreach (var v in Open) if (v != 255) { shut = true; break; } } return shut.Value; } }      // 有没有盖着的
}

class Face : IDisposable {
  const string Hlsl = @"
cbuffer V : register(b0) { float4 fit, eye, lidAt, knot, look, beat, pulse, column, level, size, tone, grid, seam, base, ground, head, rule, top, low, lamp, tail, veil, slipAt[4], slipOn[4], glass; };
Texture2D face : register(t0); Texture2D lids : register(t1); Texture2D light : register(t2); Texture2D hole : register(t3); Texture2D under : register(t4); Texture2D flow : register(t5); Texture2D text : register(t6); Texture2D mist : register(t7);
SamplerState even : register(s0); SamplerState dots : register(s1);
static const float3 GROUND = float3(11, 12, 21) / 255, GOLD = float3(1, .72, .36), WINE = float3(1, .30, .10), SKY = float3(.40, .52, 1);
float4 Vs(uint i : SV_VertexID) : SV_Position { return float4(i == 2 ? 3 : -1, i == 1 ? 3 : -1, 0, 1); }
// 挪了半格也不糊（Catmull-Rom）
float3 crisp(Texture2D t, float2 uv, float2 n) {
  float2 s = uv * n, c = floor(s - .5) + .5, f = s - c;
  float2 w0 = f * (-.5 + f * (1 - .5 * f)), w1 = 1 + f * f * (-2.5 + 1.5 * f), w2 = f * (.5 + f * (2 - 1.5 * f)), w3 = f * f * (-.5 + .5 * f), m = w1 + w2;
  float2 a = (c - 1) / n, b = (c + w2 / m) / n, d = (c + 2) / n;
  float3 r = t.SampleLevel(even, float2(a.x, a.y), 0).rgb * w0.x * w0.y + t.SampleLevel(even, float2(b.x, a.y), 0).rgb * m.x * w0.y + t.SampleLevel(even, float2(d.x, a.y), 0).rgb * w3.x * w0.y;
  r += t.SampleLevel(even, float2(a.x, b.y), 0).rgb * w0.x * m.y + t.SampleLevel(even, float2(b.x, b.y), 0).rgb * m.x * m.y + t.SampleLevel(even, float2(d.x, b.y), 0).rgb * w3.x * m.y;
  r += t.SampleLevel(even, float2(a.x, d.y), 0).rgb * w0.x * w3.y + t.SampleLevel(even, float2(b.x, d.y), 0).rgb * m.x * w3.y + t.SampleLevel(even, float2(d.x, d.y), 0).rgb * w3.x * w3.y;
  return max(0, r);
}
// 这一段线和灯差多少才算正横着：0 是正横着，最亮，像灯照在一根金丝上
float across(float2 d, float2 along) { return dot(along, normalize(normalize(float3(d, .42)) + float3(0, 0, 1)).xy); }
// 金子：弱的时候是深琥珀，越亮越往淡金走
float3 gilt(float v) { return lerp(float3(1, .60, .20), float3(1, .86, .54), saturate(v * .8)) * v; }
// 一小格 12 点，直接放大看得出格子，取软一点（三次 B 样条，四次取样）
float soft(float2 f) {
  float2 n = grid.xy, s = f / 12 - .5, c = floor(s), r = s - c, w0 = (1 - r) * (1 - r) * (1 - r) / 6, w1 = (4 - 6 * r * r + 3 * r * r * r) / 6, w3 = r * r * r / 6, w2 = 1 - w0 - w1 - w3, a = w0 + w1, b = w2 + w3, p = (c - .5 + w1 / a) / n, q = (c + 1.5 + w3 / b) / n;
  return (text.SampleLevel(even, p, 0).r * a.x + text.SampleLevel(even, float2(q.x, p.y), 0).r * b.x) * a.y + (text.SampleLevel(even, float2(p.x, q.y), 0).r * a.x + text.SampleLevel(even, q, 0).r * b.x) * b.y;
}
// 糊开的画：原画缩得很小，再软软地放大
float3 haze(float2 uv) {
  float2 n; mist.GetDimensions(n.x, n.y); float2 s = uv * n - .5, c = floor(s), r = s - c, w0 = (1 - r) * (1 - r) * (1 - r) / 6, w1 = (4 - 6 * r * r + 3 * r * r * r) / 6, w3 = r * r * r / 6, w2 = 1 - w0 - w1 - w3, a = w0 + w1, b = w2 + w3, p = (c - .5 + w1 / a) / n, q = (c + 1.5 + w3 / b) / n;
  return (mist.SampleLevel(even, p, 0).rgb * a.x + mist.SampleLevel(even, float2(q.x, p.y), 0).rgb * b.x) * a.y + (mist.SampleLevel(even, float2(p.x, q.y), 0).rgb * a.x + mist.SampleLevel(even, q, 0).rgb * b.x) * b.y;
}
// 离圆角方块的边多远，里面是负的
float off(float2 f, float4 b, float r) { float2 h = b.zw * .5, q = abs(f - b.xy - h) - h + r; return length(max(q, 0)) + min(max(q.x, q.y), 0) - r; }
float4 Ps(float4 at : SV_Position) : SV_Target {
  float2 f = at.xy, p = (f - fit.xy) / fit.zw; if (p.x >= 1 || p.y >= 1) return 0;
  float asp = fit.w / fit.z, t = beat.x;
  // 头发轻轻飘：离脸越远动得越多；花是硬的
  float far = smoothstep(.42, .75, length((p - float2(.42, .52)) * float2(1, .8))) * smoothstep(knot.z, knot.z * 1.6, length((p - knot.xy) * float2(1, asp))) * beat.y;
  float2 q = p + far * float2(sin(t * .9 + p.y * 7) * .0022 + sin(t * 1.7 + p.y * 13) * .0009, cos(t * .8 + p.x * 6) * .0014);
  // 瞳孔在眼眶里挪，睫毛和眼皮不动
  float2 e = (p - eye.xy) * float2(1, asp), shift = look.xy * smoothstep(1, .42, length(e / float2(eye.z * 1.9, eye.w)));
  float3 c = crisp(face, q - shift, fit.zw);
  if (look.z > 0) {
    float2 g = (p - shift - lidAt.xy) / lidAt.zw, m = min(g, 1 - g); float k = smoothstep(0, .14, min(m.x, m.y));
    if (k > 0) c = lerp(c, crisp(lids, float2(g.x, (clamp(g.y, .006, .994) + look.z - 1) / grid.z), float2(608, 392 * grid.z)), k);
  }
  float2 i = e - shift * float2(1, asp); float iris = smoothstep(1, .72, length(i) / eye.z) * look.w, down = smoothstep(-.5, 1, i.y / eye.z);
  c += iris * down * (GOLD * pulse.x + SKY * .05 * (sin(t * 1.1 + i.x * 60) - sin(i.x * 60)));
  // 写完了、刚露面，有一道光顺着线稿的先后走过去
  float2 g2 = light.SampleLevel(even, q, 0).rg; float b = g2.y - pulse.z, eyes = 1 - smoothstep(1.15, .85, length(e / float2(.20, .115))) * look.w;
  float3 gold = GOLD * g2.x * exp(-b * b * 90) * pulse.w * eyes * (1 - smoothstep(.70, 1, p.x + (p.y - .5) * .06));
  // 描线的金边：灯在 lamp.xy，拖在后面的那盏在 tail.xy。只加在线上，线外面带一点点晕
  if (lamp.z > .002) {
    float2 F = flow.SampleLevel(even, q, 0).gb, n; light.GetDimensions(n.x, n.y); float ink = crisp(light, q, n).r, halo = light.SampleLevel(even, q, 2.4).r, line_ = (ink * 1.15 + halo * .38) * eyes;
    float rise = sqrt(max(.0004, 1 - F.x)); float2 along = normalize(float2((F.y * 2 - 1) * .5 / rise, rise));      // 两倍角换回来，都朝下
    float2 d = (lamp.xy - q) * float2(1, asp), z = (tail.xy - q) * float2(1, asp); float k = across(d, along), j = across(z, along);
    float near = (exp(-dot(d, d) * 7) + .13) * lamp.z, after = exp(-dot(z, z) * 7) * tail.z;
    float hot = near * (.42 + .70 * exp(-k * k * 40) + .85 * exp(-k * k * 400)) + after * (.20 + .55 * exp(-j * j * 80));
    float run = .5 + .5 * sin(g2.y * 13 - lamp.w); hot *= .55 + .85 * run * run;      // 顺着每一笔，从头往尾一段一段地流
    gold += gilt(hot * line_);
  }
  // 多亮：字后面暗一点，不然字看不清；中间没有字的地方是原画。暗的地方把暗处提起来，头发和花才看得清
  // 侧栏不盖蒙版，只是从最左边起慢慢亮过去，过了线一截才和中间一样，看不出边
  float words = smoothstep(column.y - 160, column.y - 6, f.x), bar = column.x < 1 ? 0 : 1 - smoothstep(-column.z, column.x + column.z, f.x);
  float m2 = lerp(level.z, level.y, bar) * lerp(1, level.x / level.z, words) * lerp(.72, 1, smoothstep(0, size.z, f.y));
  float m = veil.x > 0 ? soft(f) * veil.x : 0; float3 hush = veil.yzw; gold *= 1 - hush.z * m;      // m：是不是在字的后面。金线从字后面绕开
  c = max(0, c - GROUND) * (1 - smoothstep(.87, .992, p.x)); gold *= 1 - smoothstep(.87, .992, p.x);      // 画的右边缘淡出去，不留一道直边
  c = lerp(c, pow(max(c, 1e-5), level.w), lerp(.4, 1, max(words, bar))) ; c = max(0, lerp(dot(c, float3(.3, .6, .1)), c, 1.10)) + gold * lerp(1, .70 / (1 + .60 * gold.r), max(words, bar));      // 字后面的金边暗一截，再亮也有个顶，不和字抢
  float open = hole.SampleLevel(even, f / 12 / grid.xy, 0).r * pulse.y;
  float3 add = c * tone.rgb * m2 * size.w; add = add < .82 ? add : 1 - .18 * exp((.82 - add) / .18);      // 太亮的地方慢慢收住，不发白
  // 字后面：先整个暗下去，再给亮度封个顶。亮的皮肤、花瓣压得多，本来就暗的头发几乎不动，所以画还在，只是平了，不和字抢
  if (m > .004) { float peak = max(add.r, max(add.g, add.b)), cap = lerp(1, hush.y, m), to = peak * lerp(1, hush.x, m); to = cap * (1 - exp(-to / cap)); add *= lerp(1, to / max(peak, 1e-4), smoothstep(0, .25, m)); }
  float n = (frac(52.9829189 * frac(dot(f, float2(.06711056, .00583715)))) - .5) / 255;      // 暗的地方不起条纹
  // 应用弹出来的菜单、小窗口：它在的地方画不直接盖上去，换成糊开的一层光；四周落一圈影子，它才像浮在画上
  float lid = 0; float3 pane = 0; [loop] for (int k = 0; k < 4; k++) if (slipOn[k].y > 0) {
    float o = off(f, slipAt[k], slipOn[k].x), in_ = saturate(.5 - o) * slipOn[k].y, big = saturate((slipAt[k].w - 28) / 90), below = max(0, off(f - float2(0, lerp(3, 9, big)), slipAt[k], slipOn[k].x + lerp(2, 8, big))), high = saturate((f.y - slipAt[k].y) / slipAt[k].w);
    add *= 1 - glass.z * slipOn[k].y * exp(-below * below / lerp(70, 420, big)) * (1 - in_);      // 小字条的影子小一点
    float rim = saturate(1 - abs(o + .5)) * slipOn[k].y * lerp(1, .35, high);
    if (in_ > lid) { lid = in_; pane = float3(glass.x * lerp(1.18, .86, high), glass.y * rim, .055); }
  }
  if (lid > 0) { float3 g = max(0, haze(p) - GROUND); g = max(0, lerp(dot(g, float3(.3, .6, .1)), g, 1.4)); g = pow(max(g, 1e-5), glass.w) * tone.rgb; pane = ((g * pane.x + WINE * pane.z + GOLD * pane.y) * (1 - smoothstep(.87, .992, p.x)) * size.w * size.w + n) * lid * pulse.y; open *= 1 - lid; }      // 后面压暗了的大窗口（设置那种）：几乎不透，还是它自己的颜色
  float4 B4 = tone.w < .5 || f.x < column.x ? float4(0, 0, 0, 0) : under.Load(int3(f, 0));      // 透明度是 0 的点是字
  if (B4.a < .5) {
    // 应用自己画的线和底色，两边对不上：侧栏顶上那条线比右边标题栏的低四格，底色也差一点。画连成一片以后就显得错位，这里补平：
    // 标题栏的底色和那条线一直连到最左边，侧栏自己那条抹掉，隔开两边的竖线融进画里，底色从侧栏慢慢过到右边
    float y = floor(f.y); bool left = f.x < column.x, edge = !left && seam.w > .5 && f.x < column.x + 1;
    float3 bar = y < head.w ? head.rgb : rule.rgb, have = left ? (y == top.w ? top.rgb : y == low.w ? low.rgb : ground.rgb) : edge ? seam.rgb : y <= head.w ? bar : base.rgb;
    float3 most = max(ground.rgb, base.rgb), want = y <= head.w ? bar : left ? lerp(ground.rgb, most, smoothstep(column.x - 200, column.x, f.x)) : lerp(most, base.rgb, smoothstep(column.x, column.x + 220, f.x));
    if (left && y == low.w) want = lerp(have, want, smoothstep(column.x - 120, column.x - 12, f.x));      // 侧栏底下那条，到边上淡出去
    bool erase = edge || left && (y == top.w || y == low.w); want = lerp(have, want + add, open); if (!erase) want = max(want, have);
    float3 e = (have - want) / max(have, 1 / 255.); float gone = erase ? saturate(max(e.r, max(e.g, e.b))) : 0; float3 more = max(0, want - (1 - gone) * have);
    return float4((more > 0 ? more + n : 0) + pane, gone);
  }
  // 底下是应用自己那张矢量的画：没有字的地方换成原画，往字那边慢慢让回去
  float3 B = B4.rgb; float w = open * (1 - smoothstep(column.y - 200, column.y - 8, f.x));
  float3 T = lerp(B, GROUND + add, w), d = (B - T) / max(B, 1 / 255.); float al = saturate(max(d.r, max(d.g, d.b)));
  return float4(max(0, T - (1 - al) * B) + n * w + pane, al);
}";
  // 画里的位置，都按整张画的宽高算（和 claude-startup/face.js 一样）；眼皮那块见 原画.html 的 EYE
  public static readonly float[] Eye = { .316f, .457f, .078f, .085f }, LidAt = { 128 / 1296f, 576 / 1728f, 608 / 1296f, 392 / 1728f }, Knot = { .786f, .29f, .095f };
  public const int LidW = 608, LidH = 392;

  [StructLayout(LayoutKind.Sequential)] struct Spot { public int X, Y; }
  [StructLayout(LayoutKind.Sequential)] struct Touched { public int Size; public uint At; }
  [DllImport("user32.dll")] static extern bool GetCursorPos(out Spot p);
  [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref Touched t);
  [DllImport("user32.dll")] static extern bool SystemParametersInfo(int what, int a, out bool on, int c);

  readonly IntPtr window; readonly Thread thread; readonly AutoResetEvent bell = new AutoResetEvent(false); readonly Action<string> say; readonly List<string> acts = new List<string>();
  volatile bool over; volatile Scene scene;
  public volatile bool Failed, IsUp;                            // 显卡用不了；画出来过了
  public volatile int Frames;
  public static float[] Veil = { .40f, .10f, .97f };      // 正文的字后面：先暗到几成；亮度封顶在哪；金线去掉几成。侧栏没有这一层
  public static float[] Glass = { .27f, .22f, .45f, .86f };      // 弹出来的小窗口：底下透出几成的画；边上那道暖光多亮；四周的影子多深；暗处提起来多少（越小越匀）
  public static Action<Card, float[], double> Peek = null; public static Func<double, int[]> Hand = null;      // 检查时用：每画一格叫一声；假的鼠标在哪儿

  public Face(IntPtr window, Action<string> say) { this.window = window; this.say = say; thread = new Thread(Live) { IsBackground = true, Name = "face", Priority = ThreadPriority.AboveNormal }; thread.Start(); }
  /** 窗口变样了 */
  public void Show(Scene s) { scene = s; bell.Set(); }
  /** 插件说发生了什么：work、done、rest、mark */
  public void Act(string what) { lock (acts) acts.Add(what); bell.Set(); }
  public void Dispose() { over = true; bell.Set(); thread.Join(2000); }

  public static string Text(string name) { using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)) using (var r = new StreamReader(s)) return r.ReadToEnd(); }
  public static Bitmap Art(string name) { using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)) { if (s == null) return null; using (var i = Image.FromStream(s)) return new Bitmap(i); } }
  /** 原画缩到窗口里正好一比一的大小 */
  public static Bitmap Fit(int w, int h) {
    var b = new Bitmap(w, h, PixelFormat.Format32bppRgb); using (var a = Art("face")) using (var g = Graphics.FromImage(b)) using (var i = new ImageAttributes()) { i.SetWrapMode(WrapMode.TileFlipXY); g.CompositingMode = CompositingMode.SourceCopy; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(a, new Rectangle(0, 0, w, h), 0, 0, a.Width, a.Height, GraphicsUnit.Pixel, i); } return b;
  }

  /** 显卡中途没了（驱动更新、虚拟机挂起过）就重来，头一回马上来，再不行隔久一点；五回都不行先让 Plain 顶着，这边每半分钟再试一次 */
  void Live() {
    int falls = 0; bool was = false; while (!over) {
      var began = Stopwatch.StartNew();
      try { using (var c = new Card()) { say("card " + c.Name); Paint(c, () => { was = true; Failed = false; }); } return; }
      catch (Card.Fault x) { say(x.Message); if (began.ElapsedMilliseconds > 60000) falls = 0; if (!x.Gone && !was) { Failed = true; return; } if (++falls > 5) Failed = true; }
      catch (Exception x) { say(x.ToString()); Failed = true; return; }
      IsUp = false; for (long z = falls > 5 ? 30000 : 200 << falls; z > 0 && !over; z -= 200) Thread.Sleep(200);
    }
  }

  static double Ease(double from, double to, double dt, double slow) { return Math.Abs(to - from) < .0005 ? to : from + (to - from) * (1 - Math.Exp(-dt / slow)); }
  /** 现在是什么时候：早上、傍晚的光暖一点，和开屏一样 */
  static float[] Tone(double hour) { return hour >= 4 && hour < 8 ? new[] { 1.10f, 1.01f, .93f } : hour >= 8 && hour < 16 ? new[] { 1.09f, 1.06f, .97f } : hour >= 16 && hour < 20 ? new[] { 1.12f, .96f, .84f } : new[] { 1f, 1f, 1f }; }

  /** 灯：弹簧拉着走，先快后慢，追上了也不顿 */
  class Lamp {
    public double X = .62, Y = .3, U, V;
    public void Go(double x, double y, double w, double dt) { for (int n = Math.Max(1, (int)Math.Ceiling(dt / .008)), i = 0; i < n; i++) { double h = dt / n; U += (w * w * (x - X) - 2 * w * U) * h; V += (w * w * (y - Y) - 2 * w * V) * h; X += U * h; Y += V * h; } }
  }

  /** 一块弹出来的小窗口，在画这边：慢慢露出来、慢慢收掉，挪了就跟过去 */
  class Leaf {
    public double X, Y, W, H, R, A; public bool On;
    public Leaf(Page.Slip p, double a) { X = p.X; Y = p.Y; W = p.W; H = p.H; R = p.Round; A = a; }
    /** 是不是同一块：叠着一大半就是（弹出来的时候会从小变大） */
    public bool Is(Page.Slip p) { double w = Math.Min(X + W, p.X + p.W) - Math.Max(X, p.X), h = Math.Min(Y + H, p.Y + p.H) - Math.Max(Y, p.Y); return w > 0 && h > 0 && w * h > .6 * Math.Max(W * H, p.W * (double)p.H); }
    public void Go(Page.Slip p, double dt) { X = Near(X, p.X, dt); Y = Near(Y, p.Y, dt); W = Near(W, p.W, dt); H = Near(H, p.H, dt); R = Near(R, p.Round, dt); }
    static double Near(double a, double b, double dt) { return Math.Abs(a - b) < .3 ? b : Ease(a, b, dt, .025); }
  }
  void Paint(Card c, Action up) {
    // 原画、眼皮、画法都先备好，不等窗口认出来：露面的时候一格都不耽误
    Card.Tex big, text_ = null, face = null, hole = null, under = null, lids, light, flow, mist, none = c.Make(1, 1, 4, false), all = c.Make(1, 1, 1, false); c.Fill(none, new byte[4]); c.Fill(all, new byte[] { 255 }); int count; const int Values = 124;
    using (var b = Art("lids")) { lids = c.Load(b, false); count = b.Height / LidH; } using (var b = Art("light")) light = c.Load(b, true); using (var b = Art("flow")) flow = c.Load(b, false); using (var b = Art("face")) big = c.Load(b, false);
    c.Seat(window, 1260, 1250); c.Setup(Hlsl, new[] { none, lids, light, all, none, flow, none, none }, Values); mist = c.Shrink(big, 42, 56);
    var clock = Stopwatch.StartNew(); var gaze = new Gaze(); var v = new float[Values]; bool calm; SystemParametersInfo(0x1042, 0, out calm, 0); calm = !calm;
    double film = 0, hello = -1, show = 0, edge = 0, column = 0, dim = 1, text = .4, side = .5, middle = 1, lx = 0, ly = 0, beat = 1000 / 60.0, was = 0; var tone = Tone(Clock.Hour);
    long moved = -99999, swept = 0; var mouse = new Spot(); int fitW = 0, fitH = 0, ox = 0, oy = 0; byte[] openWas = null, underWas = null; bool fresh = true, resting = false, busy = true;
    float[] ink = null; byte[] inkPx = null, inkFrom = null; bool inkMoves = false; double seen = 0;
    var leaves = new List<Leaf>(); var lamp = new Lamp(); var tail = new Lamp(); double power = 0, chase = 0, swift = 0, toward = 1, wave = 0;
    while (!over) {
      var s = scene; long now = clock.ElapsedMilliseconds;
      lock (acts) { foreach (var a in acts) gaze.Act(a, (long)(film * 1000)); acts.Clear(); }
      if (s == null || !s.On && show <= .002) { if (show > 0) { show = 0; v[25] = 0; c.Paint(v, 0); } fresh = true; bell.WaitOne(500); was = clock.Elapsed.TotalMilliseconds; continue; }
      if (s.Pause) { bell.WaitOne(500); was = clock.Elapsed.TotalMilliseconds; continue; }

      // 桌面合成完一格，马上画下一格。有动作一格不落；平时头发慢慢飘，隔一格画一次就够
      if (!fresh) { bool ok = Card.Beat(); if (!busy) Card.Beat(); if (!ok || clock.Elapsed.TotalMilliseconds - was < 4) Thread.Sleep(12); }
      // 往前走几格的时间，不照秒表：秒表有早有晚，照它走，慢慢动的东西看着会抖
      double tick = clock.Elapsed.TotalMilliseconds, gap = tick - was; was = tick; int steps = Math.Max(1, (int)Math.Round(gap / beat)); if (steps == 1 && gap > 3) beat += (Math.Min(18, gap) - beat) * .02; double dt = steps > 6 ? Math.Min(.1, gap / 1000) : steps * beat / 1000; film += dt; now = clock.ElapsedMilliseconds;

      c.Size(s.W, s.H); double S = Place.S(s.H); int iw = (int)Math.Round(648 * S), ih = (int)Math.Round(864 * S); bool bind = false;
      if (iw != fitW || ih != fitH) { var f = c.Shrink(big, iw, ih); Card.Free(face); face = f; fitW = iw; fitH = ih; ox = -(int)Math.Round(.004 * iw); oy = -(int)Math.Round(Place.Top(s.H) * S); bind = true; }
      if (s.Open != openWas) { if (s.Open == null) { Card.Free(hole); hole = null; bind = true; } else if (hole == null || hole.W != s.Across || hole.H != s.Down) { Card.Free(hole); hole = c.Make(s.Across, s.Down, 1, false); bind = true; } if (s.Open != null) c.Fill(hole, s.Open); openWas = s.Open; }
      if (s.Under != underWas) { if (s.Under != null) { if (under == null || under.W != s.W || under.H != s.H) { Card.Free(under); under = c.Make(s.W, s.H, 4, false); bind = true; } c.Fill(under, s.Under); } underWas = s.Under; }
      // 字在哪儿变了：慢慢过去，不一下一下地跳
      if (s.Words != null) {
        int cells = s.Across * s.Down; if (text_ == null || text_.W != s.Across || text_.H != s.Down) { Card.Free(text_); text_ = c.Make(s.Across, s.Down, 1, false); bind = true; ink = new float[cells]; inkPx = new byte[cells]; for (int i = 0; i < cells; i++) ink[i] = s.Words[i]; inkFrom = null; }
        if (s.Words != inkFrom || inkMoves) { inkFrom = s.Words; float step = (float)(1 - Math.Exp(-dt / .11)), most = 0; for (int i = 0; i < cells; i++) { float d = s.Words[i] - ink[i]; if (d != 0) { ink[i] += Math.Abs(d) < 1 ? d : d * step; if (Math.Abs(d) > most) most = Math.Abs(d); } inkPx[i] = (byte)(ink[i] + .5f); } inkMoves = most > 1; c.Fill(text_, inkPx); }
        seen = Ease(seen, 1, dt, .15);
      } else { seen = Ease(seen, 0, dt, .25); inkMoves = false; }
      if (bind) c.Bind(new[] { face, lids, light, hole ?? all, under ?? none, flow, text_ ?? none, mist });

      // 换了页面、侧栏收起来，都是慢慢过去；刚露出来的那一格直接到位
      double k = fresh ? 1e-6 : 1; edge = Ease(edge, s.Edge, dt, .07 * k); column = Ease(column, s.Column, dt, .12 * k); text = Ease(text, s.Text, dt, .2 * k); side = Ease(side, s.Side, dt, .2 * k); middle = Ease(middle, s.Middle, dt, .2 * k); dim = Ease(dim, s.Dim, dt, .07 * k); show = Ease(show, s.On ? 1 : 0, dt, s.On ? .10 : .05);
      // 弹出来的菜单、小窗口
      bool turning = false; foreach (var l in leaves) l.On = false; if (s.Slips != null) foreach (var q in s.Slips) { var l = leaves.Find(z => !z.On && z.Is(q)); if (l == null) { if (leaves.Count > 3) leaves.RemoveAt(0); leaves.Add(l = new Leaf(q, fresh ? 1 : 0)); } l.On = true; l.Go(q, dt); if (l.X != q.X || l.Y != q.Y || l.W != q.W || l.H != q.H) turning = true; }
      for (int i = leaves.Count - 1; i >= 0; i--) { var l = leaves[i]; l.A = Ease(l.A, l.On ? 1 : 0, dt, l.On ? .03 : .035); if (l.A == 0) leaves.RemoveAt(i); else if (l.A < 1) turning = true; }
      if (fresh) { fresh = false; edge = s.Edge; column = s.Column; hello = film + 1.2; }
      bool settling = turning || edge != s.Edge || column != s.Column || dim != s.Dim || show != 1;

      // 看哪儿：鼠标在动就跟着鼠标；停了，她在写就看着字，不写就看回你
      Spot m; if (Hand != null) { var at = Hand(film); m = new Spot { X = at[0], Y = at[1] }; } else GetCursorPos(out m); if (m.X != mouse.X || m.Y != mouse.Y) { mouse = m; moved = now; }
      if (hello > 0 && film > hello) { hello = -1; if (!gaze.Working) gaze.Act("done", (long)(film * 1000)); }      // 刚露面：过一会儿眨一下眼，一道光走过头发，算打个招呼
      gaze.Step((long)(film * 1000)); double tx, ty; if (now - moved < (gaze.Working ? 2500 : 6000)) { tx = (mouse.X - s.L - ox - Eye[0] * iw) / 1150.0; ty = (mouse.Y - s.T - oy - Eye[1] * ih) / (.55 * s.H); double far = Math.Sqrt(tx * tx + ty * ty); if (far > 1) { tx /= far; ty /= far; } ty *= .6; } else { tx = gaze.X / 7.5; ty = gaze.Y / 7.5; }
      lx = Ease(lx, tx, dt, .16); ly = Ease(ly, ty, dt, .16);
      int lid = gaze.Lid < .02 ? 0 : Math.Min(count, (int)Math.Ceiling(gaze.Lid * count));

      // 灯跟着鼠标。鼠标出了窗口、停了九秒，灯就自己在头发上慢慢转；再动，又稳稳地追回来
      bool mine = mouse.X >= s.L && mouse.X < s.L + Math.Max(s.Full, s.W) && mouse.Y >= s.T && mouse.Y < s.T + s.H && now - moved < 9000; chase = Ease(chase, mine ? 1 : 0, dt, mine ? .5 : .9);
      double gx = mine ? Math.Min(1.15, (mouse.X - s.L - ox) / (double)iw) : calm ? .62 : .60 + .24 * Math.Sin(film * .21), gy = mine ? (mouse.Y - s.T - oy) / (double)ih : calm ? .30 : .36 + .20 * Math.Sin(film * .155 + 1.3), pull = 1.6 + 7.4 * chase;
      lamp.Go(gx, gy, pull, dt); tail.Go(gx, gy, pull * .36, dt); double speed = Math.Sqrt(lamp.U * lamp.U + 1.78 * lamp.V * lamp.V); swift = Ease(swift, Math.Min(1, speed / 1.1), dt, speed / 1.1 > swift ? .07 : .7); power = Ease(power, mine ? 1 : .72, dt, .6);
      if (Math.Abs(lamp.V) > .08) toward = Ease(toward, Math.Sign(lamp.V), dt, .3); if (!calm) wave = (wave + dt * (1.0 * toward + lamp.V * 21)) % (Math.PI * 200);      // 往下挪就往下流，往上挪就往上流

      Put(v, 0, ox - lx * .004 * iw, oy - ly * .004 * ih, iw, ih); Put(v, 4, Eye); Put(v, 8, LidAt); Put(v, 12, Knot); Put(v, 16, lx * Eye[2] * .13 * (1 - gaze.Lid), ly * Eye[2] * .13 / (ih / (double)iw) * (1 - gaze.Lid), lid, 1 - Math.Min(1, gaze.Lid * 1.8));
      Put(v, 20, film, calm ? 0 : 1, 0, 0); Put(v, 24, .035 * Math.Sin(film * .8) + .30 * (gaze.Glow - .5), show, gaze.Run < 0 ? -9 : gaze.Run * 1.6 - .3, gaze.Run < 0 ? 0 : .75);
      Put(v, 28, edge, column, Math.Min(130, edge * .5), 0); Put(v, 32, text, side, middle, .88); Put(v, 36, s.W, s.H, 130, dim); Put(v, 40, tone[0], tone[1], tone[2], s.Under != null ? 1 : 0); Put(v, 44, s.Open == null ? 1 : s.Across, s.Open == null ? 1 : s.Down, count, 0);
      Put(v, 48, s.Seam, s.Seam == null ? 0 : 1); Put(v, 52, s.Floor, 0); Put(v, 56, s.Edge > 0 && s.Ground != null ? s.Ground : s.Floor, 0); Put(v, 60, s.Head, s.HeadY); Put(v, 64, s.Rule, 0); Put(v, 68, s.Top, s.TopY); Put(v, 72, s.Low, s.LowY);
      Put(v, 76, lamp.X, lamp.Y, power * (.80 + .45 * swift), wave); Put(v, 80, tail.X, tail.Y, power * (.45 + .75 * swift), swift); Put(v, 84, text_ == null ? 0 : seen, Veil[0], Veil[1], Veil[2]);
      for (int i = 0; i < 4; i++) { var l = i < leaves.Count ? leaves[i] : null; if (l == null) { Put(v, 104 + i * 4, 0, 0, 0, 0); continue; } Put(v, 88 + i * 4, l.X, l.Y, l.W, l.H); Put(v, 104 + i * 4, l.R, l.A, 0, 0); } Put(v, 120, Glass);
      if (Peek != null) Peek(c, v, film);
      c.Paint(v, 0); if (!IsUp) { IsUp = true; up(); } Frames++;
      if (now - swept > 60000) { swept = now; tone = Tone(Clock.Hour); }

      // 两分钟没人碰电脑、她也没在写，就停在这一格
      var touched = new Touched { Size = 8 }; GetLastInputInfo(ref touched); busy = settling || inkMoves || gaze.Moving || now - moved < 900 || speed > .06 || Math.Abs(lx - tx) + Math.Abs(ly - ty) > .01;
      if (!busy && !gaze.Working && Hand == null && (uint)Environment.TickCount - touched.At > 120000) { if (!resting) { resting = true; say("resting"); } bell.WaitOne(250); was = clock.Elapsed.TotalMilliseconds; continue; } resting = false;
    }
  }
  static void Put(float[] v, int at, double a, double b, double c, double d) { v[at] = (float)a; v[at + 1] = (float)b; v[at + 2] = (float)c; v[at + 3] = (float)d; }
  /** 颜色（蓝、绿、红），第四个数另给 */
  static void Put(float[] v, int at, int[] c, double more) { for (int i = 0; i < 3; i++) v[at + i] = c == null ? 0 : c[2 - i] / 255f; v[at + 3] = (float)more; }
  static void Put(float[] v, int at, float[] from) { for (int i = 0; i < 4; i++) v[at + i] = i < from.Length ? from[i] : 0; }
}
