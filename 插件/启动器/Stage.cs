// 桌宠的画布：一张小东西的拼图、一张她现在的画，几块方片按先后叠上去，边缘半透明。跟显卡怎么说话在 Card.cs，画哪张在 Reel.cs。
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

class Stage : Card {
  const string Hlsl = @"
Texture2D art : register(t0); SamplerState even : register(s0); cbuffer V : register(b0) { float4 size; };
struct I { float2 p : POSITION; float2 uv : TEXCOORD; float4 c : COLOR; }; struct O { float4 p : SV_Position; float2 uv : TEXCOORD; float4 c : COLOR; };
O Vs(I i) { O o; o.p = float4(i.p.x / size.x * 2 - 1, 1 - i.p.y / size.y * 2, 0, 1); o.uv = i.uv; o.c = i.c; return o; }
float4 t(float2 p) { return art.SampleLevel(even, p / size.zw, 0); }
// 挪了半格也不糊（Catmull-Rom），再收住，边上不起白边
float4 Ps(O i) : SV_Target {
  float2 s = i.uv, c = floor(s - .5) + .5, f = s - c, w0 = f * (-.5 + f * (1 - .5 * f)), w1 = 1 + f * f * (-2.5 + 1.5 * f), w2 = f * (.5 + f * (2 - 1.5 * f)), w3 = f * f * (-.5 + .5 * f), m = w1 + w2, a = c - 1, b = c + w2 / m, d = c + 2;
  float4 r = t(float2(a.x, a.y)) * w0.x * w0.y + t(float2(b.x, a.y)) * m.x * w0.y + t(float2(d.x, a.y)) * w3.x * w0.y + t(float2(a.x, b.y)) * w0.x * m.y + t(float2(b.x, b.y)) * m.x * m.y + t(float2(d.x, b.y)) * w3.x * m.y + t(float2(a.x, d.y)) * w0.x * w3.y + t(float2(b.x, d.y)) * m.x * w3.y + t(float2(d.x, d.y)) * w3.x * w3.y;
  r = saturate(r); r.rgb = min(r.rgb, r.a) * i.c.rgb; r *= abs(i.c.a); if (i.c.a < 0) r.a = 0; return r;                 // 浓淡写成负的，就是只加亮、不盖住底下的
}
float4 Fade(float4 p : SV_Position) : SV_Target { return float4(0, 0, 0, size.z < 0 ? -size.z : 1); }
float4 All(uint i : SV_VertexID) : SV_Position { return float4(i == 2 ? 3 : -1, i == 1 ? 3 : -1, 0, 1); }";
  [StructLayout(LayoutKind.Sequential)] struct Field { public IntPtr Name; public int Index, Format, Slot, Offset, How, Step; }
  delegate int DLayout(IntPtr o, IntPtr fields, int n, IntPtr code, IntPtr len, out IntPtr r); delegate int DState(IntPtr o, int[] desc, out IntPtr r); delegate void DBlend(IntPtr c, IntPtr state, float[] factor, int mask); delegate void DVerts(IntPtr c, int start, int n, IntPtr list, int[] stride, int[] offset); delegate void DIndex(IntPtr c, IntPtr buffer, int format, int offset); delegate void DPieces(IntPtr c, int count, int start, int first); delegate void DSetOne(IntPtr c, IntPtr v);
  [DllImport("dwmapi.dll")] static extern int DwmFlush();
  public const int Stride = 8;                                 // 一个点八个数：位置、拼图里的位置、颜色和浓淡
  IntPtr verts, index, values, over, dim, vsDraw, psDraw, vsAll, psFade; DPieces pieces; DWipe wipe; DBlend mix; DUse useVs, usePs; DDraw all; Tex art; readonly float[] none = new float[4];
  public Tex Figure;                                          // 她现在这张画；parts 里第三个数写 1 的就用它
  public Tex Next, Ghost;                                     // 下一格、换动作时正在淡出去的那张；写 3 和 4 的用它们
  public Tex Film;                                            // 出场视频的那一帧；parts 里第三个数写 2 的用它
  public double Fade = 1;                                      // 整个人一起淡：先画完再调，不会透出里面的层

  IntPtr Buffer_(int bytes, int bind) { var b = new BufDesc { Bytes = bytes, Bind = bind }; IntPtr r; Ok(Fn<DBuf>(dev, 3)(dev, ref b, IntPtr.Zero, out r), "buffer"); return Keep(r); }
  void Send(IntPtr buffer, Array data) { var g = GCHandle.Alloc(data, GCHandleType.Pinned); try { fill(ctx, buffer, 0, IntPtr.Zero, g.AddrOfPinnedObject(), 0, 0); } finally { g.Free(); } }

  /** 在这扇窗口里搭好台子。拼图是预乘过的；order 是三角形用哪几个点 */
  public void Open(IntPtr window, int w, int h, Bitmap atlas, int points, ushort[] order) {
    Seat(window, w, h); IntPtr c = Build(Hlsl, "Vs", "vs_4_0"), vs, layout, state; var names = new[] { Marshal.StringToHGlobalAnsi("POSITION"), Marshal.StringToHGlobalAnsi("TEXCOORD"), Marshal.StringToHGlobalAnsi("COLOR") }; var list = Marshal.AllocHGlobal(32 * 3);
    try {
      Ok(Fn<DShader>(dev, 12)(dev, Fn<DPtr>(c, 3)(c), Fn<DPtr>(c, 4)(c), IntPtr.Zero, out vs), "vs"); Keep(vs);
      for (int i = 0; i < 3; i++) Marshal.StructureToPtr(new Field { Name = names[i], Format = i < 2 ? 16 : 2, Offset = i * 8 }, list + i * 32, false); Ok(Fn<DLayout>(dev, 11)(dev, list, 3, Fn<DPtr>(c, 3)(c), Fn<DPtr>(c, 4)(c), out layout), "layout"); Keep(layout);
    } finally { Drop(c); Marshal.FreeHGlobal(list); foreach (var n in names) Marshal.FreeHGlobal(n); }
    vsDraw = vs; psDraw = Shade("Ps", 15); psFade = Shade("Fade", 15); vsAll = Shade("All", 12);
    verts = Buffer_(points * Stride * 4, 1); index = Buffer_((order.Length * 2 + 15) / 16 * 16, 2); var even = new ushort[(order.Length + 7) / 8 * 8]; Array.Copy(order, even, order.Length); Send(index, even); values = Buffer_(16, 4);
    var blend = new int[66]; blend[2] = 1; blend[3] = 2; blend[4] = 6; blend[5] = 1; blend[6] = 2; blend[7] = 6; blend[8] = 1; blend[9] = 15; Ok(Fn<DState>(dev, 20)(dev, blend, out state), "blend"); over = Keep(state); blend[3] = 1; blend[4] = 5; blend[6] = 1; blend[7] = 5; Ok(Fn<DState>(dev, 20)(dev, blend, out state), "blend"); dim = Keep(state); mix = Fn<DBlend>(ctx, 35);
    Ok(Fn<DState>(dev, 22)(dev, new[] { 3, 1, 0, 0, 0, 0, 1, 0, 0, 0 }, out state), "raster"); Keep(state); Fn<DSetOne>(ctx, 43)(ctx, state);
    var s = new SampDesc { Filter = 0x15, U = 3, V = 3, W = 3, Aniso = 1, Compare = 1, Max = float.MaxValue }; IntPtr sampler; Ok(Fn<DSamp>(dev, 23)(dev, ref s, out sampler), "sampler"); Keep(sampler);
    Fn<DSetOne>(ctx, 17)(ctx, layout); Fn<DInt>(ctx, 24)(ctx, 4); useVs = Fn<DUse>(ctx, 11); usePs = Fn<DUse>(ctx, 9); all = Fn<DDraw>(ctx, 13); Fn<DIndex>(ctx, 19)(ctx, index, 57, 0);
    Marshal.WriteIntPtr(few, verts); Fn<DVerts>(ctx, 18)(ctx, 0, 1, few, new[] { Stride * 4 }, new[] { 0 }); Marshal.WriteIntPtr(few, values); Fn<DMany>(ctx, 7)(ctx, 0, 1, few); Fn<DMany>(ctx, 16)(ctx, 0, 1, few); Marshal.WriteIntPtr(few, sampler); Fn<DMany>(ctx, 10)(ctx, 0, 1, few);
    pieces = Fn<DPieces>(ctx, 12); wipe = Fn<DWipe>(ctx, 50); Dress(atlas);
  }
  IntPtr Shade(string entry, int slot) { IntPtr c = Build(Hlsl, entry, slot == 15 ? "ps_4_0" : "vs_4_0"), r; try { Ok(Fn<DShader>(dev, slot)(dev, Fn<DPtr>(c, 3)(c), Fn<DPtr>(c, 4)(c), IntPtr.Zero, out r), entry); } finally { Drop(c); } return Keep(r); }
  /** 换一张拼图（换了大小） */
  public void Dress(Bitmap atlas) { Free(art); art = Make(atlas.Width, atlas.Height, 4, false); var d = atlas.LockBits(new Rectangle(0, 0, atlas.Width, atlas.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb); try { Fill(art, d.Scan0, d.Stride, false); } finally { atlas.UnlockBits(d); } }

  void Show(float[] points, List<int[]> parts) {
    Send(verts, points); int bound = -1; Marshal.WriteIntPtr(few, target); output(ctx, 1, few, IntPtr.Zero); area[2] = W; area[3] = H; port(ctx, 1, area); wipe(ctx, target, none); mix(ctx, over, none, -1); useVs(ctx, vsDraw, IntPtr.Zero, 0); usePs(ctx, psDraw, IntPtr.Zero, 0); foreach (var p in parts) { int which = p.Length > 2 ? p[2] : 0; if (which != bound) { var tex = which == 1 ? Figure : which == 2 ? Film : which == 3 ? Next : which == 4 ? Ghost : art; bound = which; Bind(new[] { tex }); Send(values, new float[] { W, H, tex.W, tex.H }); } pieces(ctx, p[1], p[0], 0); }
    if (Fade < 1) { Send(values, new float[] { W, H, -(float)Math.Max(.0001, Fade), 0 }); mix(ctx, dim, none, -1); useVs(ctx, vsAll, IntPtr.Zero, 0); usePs(ctx, psFade, IntPtr.Zero, 0); all(ctx, 3, 0); }
  }
  /** 画一格。parts：先后画哪几段三角形，[从第几个起, 几个] */
  /** 屏幕关着的时候桌面一秒只合成四次。只有检查才用：屏幕关了就自己数时间，照样跑得出平常的速度 */
  public static bool Loose; public static void Probe() { var q = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 3; i++) DwmFlush(); Loose = q.ElapsedMilliseconds > 300; }
  public void Paint(float[] points, List<int[]> parts, int wait) { if (wait > 0) { if (Loose) System.Threading.Thread.Sleep(15); else DwmFlush(); } Show(points, parts); Ok(show(swap, 0, 0), "present"); }      // 这台虚拟机上 Present(1) 每四格丢一格：先等桌面合成一次，再画、不等
  /** 检查时用：画一格不交上去，读回来 */
  public byte[] Read(float[] points, List<int[]> parts) { Show(points, parts); return Back(); }
}
