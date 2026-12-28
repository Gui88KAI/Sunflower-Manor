// 用显卡在一扇窗口里画东西。Windows 自带的两样：Direct3D 11 负责画，DirectComposition 负责把画好的一格叠到桌面上。
// 颜色按“预乘”交上去：透明度写 0、颜色照写，就是只加光、不盖住底下，和 Sheet 是同一个道理，只是不经过处理器。
// 这里只管怎么跟显卡说话，画什么在 Face.cs。没有显卡、显卡中途没了，都会抛错，外面接住以后退回老办法。
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;

class Card : IDisposable {
  [DllImport("d3d11.dll")] static extern int D3D11CreateDevice(IntPtr adapter, int type, IntPtr software, uint flags, int[] levels, int count, int sdk, out IntPtr dev, out int level, out IntPtr ctx);
  [DllImport("dcomp.dll")] static extern int DCompositionCreateDevice(IntPtr dxgi, ref Guid iid, out IntPtr made);
  [DllImport("dwmapi.dll")] static extern int DwmFlush();
  [DllImport("d3dcompiler_47.dll")] static extern int D3DCompile(byte[] src, IntPtr len, [MarshalAs(UnmanagedType.LPStr)] string name, IntPtr defs, IntPtr inc, [MarshalAs(UnmanagedType.LPStr)] string entry, [MarshalAs(UnmanagedType.LPStr)] string target, uint a, uint b, out IntPtr code, out IntPtr err);

  [StructLayout(LayoutKind.Sequential)] protected struct SwapDesc { public int W, H, Format, Stereo, Count, Quality, Usage, Buffers, Scaling, Effect, Alpha, Flags; }
  [StructLayout(LayoutKind.Sequential)] protected struct TexDesc { public int W, H, Mips, Array, Format, Count, Quality, Usage, Bind, Cpu, Misc; }
  [StructLayout(LayoutKind.Sequential)] protected struct BufDesc { public int Bytes, Usage, Bind, Cpu, Misc, Stride; }
  [StructLayout(LayoutKind.Sequential)] protected struct SampDesc { public int Filter, U, V, W; public float Bias; public int Aniso, Compare; public float B0, B1, B2, B3, Min, Max; }

  // 显卡接口都是一张函数表，按第几个来叫
  protected delegate int DAsk(IntPtr o, ref Guid iid, out IntPtr r); protected delegate int DGet(IntPtr o, out IntPtr r); protected delegate int DOne(IntPtr o); protected delegate IntPtr DPtr(IntPtr o);
  protected delegate int DSwap(IntPtr o, IntPtr dev, ref SwapDesc d, IntPtr output, out IntPtr r); protected delegate int DBuffer(IntPtr o, int n, ref Guid iid, out IntPtr r); protected delegate int DShow(IntPtr o, int wait, int flags); protected delegate int DSize(IntPtr o, int n, int w, int h, int format, int flags);
  protected delegate int DTex(IntPtr o, ref TexDesc d, IntPtr first, out IntPtr r); protected delegate int DView(IntPtr o, IntPtr res, IntPtr desc, out IntPtr r); protected delegate int DBuf(IntPtr o, ref BufDesc d, IntPtr first, out IntPtr r); protected delegate int DShader(IntPtr o, IntPtr code, IntPtr len, IntPtr link, out IntPtr r); protected delegate int DSamp(IntPtr o, ref SampDesc d, out IntPtr r);
  protected delegate void DFill(IntPtr c, IntPtr res, int sub, IntPtr box, IntPtr data, int row, int depth); protected delegate void DMany(IntPtr c, int start, int n, IntPtr list); protected delegate void DUse(IntPtr c, IntPtr shader, IntPtr inst, int n); protected delegate void DOut(IntPtr c, int n, IntPtr list, IntPtr depth); protected delegate void DPort(IntPtr c, int n, float[] v); protected delegate void DInt(IntPtr c, int v); protected delegate void DDraw(IntPtr c, int n, int start); protected delegate void DMips(IntPtr c, IntPtr view); protected delegate void DWipe(IntPtr c, IntPtr target, float[] color);
  protected delegate int DTarget(IntPtr o, IntPtr window, bool top, out IntPtr r); protected delegate int DSet(IntPtr o, IntPtr v);
  protected static T Fn<T>(IntPtr o, int slot) where T : class { return (T)(object)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(o), slot * IntPtr.Size), typeof(T)); }

  /** 显卡报的错。Gone：显卡没了或者重置了，重来一遍就好 */
  public class Fault : Exception { public readonly int Code; public Fault(string what, int code) : base(what + " 0x" + code.ToString("X8")) { Code = code; } public bool Gone { get { return Code == unchecked((int)0x887A0005) || Code == unchecked((int)0x887A0006) || Code == unchecked((int)0x887A0007) || Code == unchecked((int)0x887A0020); } } }
  protected static void Ok(int hr, string what) { if (hr < 0) throw new Fault(what, hr); }

  readonly List<IntPtr> kept = new List<IntPtr>();
  protected IntPtr Keep(IntPtr p) { kept.Add(p); return p; }
  protected static void Drop(IntPtr p) { if (p != IntPtr.Zero) Marshal.Release(p); }
  protected IntPtr dev, ctx, factory, swap, target; public int W, H; public string Name = "";
  protected DShow show; protected DFill fill; DDraw draw; protected DOut output; protected DPort port; protected readonly float[] area = { 0, 0, 0, 0, 0, 1 }; protected readonly IntPtr few = Marshal.AllocHGlobal(256);
  static Guid IDevice = new Guid("54ec77fa-1377-44e6-8c32-88fd5f44c84c"), IFactory = new Guid("50c83a1c-e072-4c48-87b0-3630fa36a6d0"), ITexture = new Guid("6f15aaf2-d208-4e89-9ab4-489535d34f9c"), IComp = new Guid("C37EA93A-E7AA-450D-B16F-9746CB0407F3");
  const int Bgra = 87;

  /** 找到显卡。Windows 自带的那个假显卡（用处理器算）不要 */
  public static bool IsBroken = false;                                 // 检查时用：当作没有显卡
  public Card() {
    try {
      if (IsBroken) throw new Fault("没有显卡", -1);
      int level; Ok(D3D11CreateDevice(IntPtr.Zero, 1, IntPtr.Zero, 0x21, new[] { 0xB000, 0xA100, 0xA000 }, 3, 7, out dev, out level, out ctx), "没有显卡"); Keep(dev); Keep(ctx);
      IntPtr dxgi, adapter; Ok(Fn<DAsk>(dev, 0)(dev, ref IDevice, out dxgi), "dxgi"); Keep(dxgi); Ok(Fn<DGet>(dxgi, 7)(dxgi, out adapter), "adapter"); Keep(adapter);
      var d = Marshal.AllocHGlobal(512); try { Ok(Fn<DSet>(adapter, 8)(adapter, d), "desc"); Name = Marshal.PtrToStringUni(d); int vendor = Marshal.ReadInt32(d, 256), device = Marshal.ReadInt32(d, 260); if (vendor == 0x1414 && device == 0x8C) throw new Fault("是假显卡 " + Name, -1); } finally { Marshal.FreeHGlobal(d); }
      Ok(Fn<DAsk>(adapter, 6)(adapter, ref IFactory, out factory), "factory"); Keep(factory);
      fill = Fn<DFill>(ctx, 48); draw = Fn<DDraw>(ctx, 13); output = Fn<DOut>(ctx, 33); port = Fn<DPort>(ctx, 44);
    } catch { Dispose(); throw; }
  }

  /** 在这扇窗口里铺一张 w×h 的画布 */
  public void Seat(IntPtr window, int w, int h) {
    var s = new SwapDesc { W = w, H = h, Format = Bgra, Count = 1, Usage = 0x20, Buffers = 2, Scaling = 0, Effect = 3, Alpha = 1 };
    Ok(Fn<DSwap>(factory, 24)(factory, dev, ref s, IntPtr.Zero, out swap), "swapchain"); Keep(swap); W = w; H = h; show = Fn<DShow>(swap, 8);
    IntPtr dxgi = kept[2], comp, seat, visual; Ok(DCompositionCreateDevice(dxgi, ref IComp, out comp), "dcomp"); Keep(comp);
    Ok(Fn<DTarget>(comp, 6)(comp, window, true, out seat), "target"); Keep(seat); Ok(Fn<DGet>(comp, 7)(comp, out visual), "visual"); Keep(visual);
    Ok(Fn<DSet>(visual, 15)(visual, swap), "content"); Ok(Fn<DSet>(seat, 3)(seat, visual), "root"); Ok(Fn<DOne>(comp, 3)(comp), "commit"); Aim();
  }
  void Aim() { IntPtr tex; Ok(Fn<DBuffer>(swap, 9)(swap, 0, ref ITexture, out tex), "buffer"); Ok(Fn<DView>(dev, 9)(dev, tex, IntPtr.Zero, out target), "rtv"); Drop(tex); }
  /** 窗口变大变小了 */
  public void Size(int w, int h) { if (w == W && h == H) return; Marshal.WriteIntPtr(few, IntPtr.Zero); output(ctx, 1, few, IntPtr.Zero); Drop(target); target = IntPtr.Zero; Ok(Fn<DSize>(swap, 13)(swap, 2, w, h, Bgra, 0), "resize"); W = w; H = h; Aim(); }

  /** 一张贴图。channels 4 是蓝绿红和透明，1 是单色。有 mips 的缩小了看也不闪 */
  public class Tex { public IntPtr Res, View; public int W, H, Channels; }
  public Tex Make(int w, int h, int channels, bool mips) {
    var d = new TexDesc { W = w, H = h, Mips = mips ? 0 : 1, Array = 1, Format = channels == 4 ? Bgra : 61, Count = 1, Bind = mips ? 0x28 : 8, Misc = mips ? 1 : 0 }; var t = new Tex { W = w, H = h, Channels = channels };
    Ok(Fn<DTex>(dev, 5)(dev, ref d, IntPtr.Zero, out t.Res), "texture " + w + "x" + h); Ok(Fn<DView>(dev, 7)(dev, t.Res, IntPtr.Zero, out t.View), "view"); return t;
  }
  public void Fill(Tex t, IntPtr data, int row, bool mips) { fill(ctx, t.Res, 0, IntPtr.Zero, data, row, 0); if (mips) Fn<DMips>(ctx, 54)(ctx, t.View); }
  public void Fill(Tex t, byte[] data) { var g = GCHandle.Alloc(data, GCHandleType.Pinned); try { fill(ctx, t.Res, 0, IntPtr.Zero, g.AddrOfPinnedObject(), t.W * t.Channels, 0); } finally { g.Free(); } }
  public Tex Load(Bitmap b, bool mips) {
    var t = Make(b.Width, b.Height, 4, mips); var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb); try { Fill(t, d.Scan0, d.Stride, mips); } finally { b.UnlockBits(d); } return t;
  }
  public static void Free(Tex t) { if (t != null) { Drop(t.View); Drop(t.Res); t.View = t.Res = IntPtr.Zero; } }

  protected static IntPtr Build(string src, string entry, string kind) {
    IntPtr code, err; var b = Encoding.UTF8.GetBytes(src); int hr = D3DCompile(b, new IntPtr(b.Length), "face", IntPtr.Zero, IntPtr.Zero, entry, kind, 0x8000, 0, out code, out err);
    string said = err == IntPtr.Zero ? "" : Marshal.PtrToStringAnsi(Fn<DPtr>(err, 3)(err)); Drop(err); if (hr < 0) throw new Fault("shader: " + said, hr); return code;
  }
  IntPtr values, paint; int bytes; float[] sent; Tex[] bound;
  /** 等桌面合成完这一格再画，画完马上交（Paint 的 wait 写 0），正好赶上下一格。
      用 Present 自己等的话，这台虚拟机上每四格就丢一格；跟着桌面走，和桌面一样匀（检查/bench.cs 量过）。回 false 是桌面没在合成（锁屏了） */
  public static bool Beat() { return DwmFlush() == 0; }
  /** 装上画法（HLSL）、要用的贴图、每格要传的数有几个 */
  public void Setup(string src, Tex[] art, int floats) {
    IntPtr c = Build(src, "Vs", "vs_4_0"), vs, ps, smooth, dot; try { Ok(Fn<DShader>(dev, 12)(dev, Fn<DPtr>(c, 3)(c), Fn<DPtr>(c, 4)(c), IntPtr.Zero, out vs), "vs"); } finally { Drop(c); } Keep(vs);
    ps = Keep(Pixel(src, "Ps")); paint = ps;
    var s = new SampDesc { Filter = 0x15, U = 3, V = 3, W = 3, Aniso = 1, Compare = 1, Max = float.MaxValue }; Ok(Fn<DSamp>(dev, 23)(dev, ref s, out smooth), "sampler"); Keep(smooth); s.Filter = 0; Ok(Fn<DSamp>(dev, 23)(dev, ref s, out dot), "sampler"); Keep(dot);
    bytes = (floats * 4 + 15) / 16 * 16; var b = new BufDesc { Bytes = bytes, Bind = 4 }; Ok(Fn<DBuf>(dev, 3)(dev, ref b, IntPtr.Zero, out values), "values"); Keep(values); sent = new float[bytes / 4];
    Fn<DInt>(ctx, 24)(ctx, 4); Fn<DUse>(ctx, 11)(ctx, vs, IntPtr.Zero, 0); Fn<DUse>(ctx, 9)(ctx, ps, IntPtr.Zero, 0);
    Marshal.WriteIntPtr(few, values); Fn<DMany>(ctx, 16)(ctx, 0, 1, few); Fn<DMany>(ctx, 7)(ctx, 0, 1, few); Marshal.WriteIntPtr(few, smooth); Marshal.WriteIntPtr(few, IntPtr.Size, dot); Fn<DMany>(ctx, 10)(ctx, 0, 2, few); Bind(art);
  }
  IntPtr Pixel(string src, string entry) { IntPtr c = Build(src, entry, "ps_4_0"), ps; try { Ok(Fn<DShader>(dev, 15)(dev, Fn<DPtr>(c, 3)(c), Fn<DPtr>(c, 4)(c), IntPtr.Zero, out ps), entry); } finally { Drop(c); } return ps; }

  // 缩图也交给显卡：和 GDI+ 的高质量缩放一样先按比例铺开再取（双三次），处理器做要一百多毫秒，这里不到一毫秒，改窗口大小才不卡
  const string Less = @"
cbuffer V : register(b0) { float4 size; }; Texture2D big : register(t0);
float cub(float x) { x = abs(x); return x < 1 ? (1.5 * x - 2.5) * x * x + 1 : x < 2 ? ((-.5 * x + 2.5) * x - 4) * x + 2 : 0; }
float4 Less(float4 at : SV_Position) : SV_Target {
  float2 k = size.xy / size.zw, wide = max(k, 1), c = at.xy * k - .5; int2 lo = (int2)ceil(c - 2 * wide), hi = (int2)floor(c + 2 * wide), most = (int2)size.xy - 1; float3 sum = 0; float all = 0;
  [loop] for (int y = lo.y; y <= hi.y; y++) { float wy = cub((y - c.y) / wide.y); [loop] for (int x = lo.x; x <= hi.x; x++) { float w = wy * cub((x - c.x) / wide.x); sum += big.Load(int3(clamp(int2(x, y), 0, most), 0)).rgb * w; all += w; } }
  return float4(saturate(sum / all), 1);
}"; IntPtr less;
  /** big 缩成 w×h 的一张新贴图。要先 Setup 过 */
  public Tex Shrink(Tex big, int w, int h) {
    if (less == IntPtr.Zero) less = Keep(Pixel(Less, "Less"));
    var d = new TexDesc { W = w, H = h, Mips = 1, Array = 1, Format = Bgra, Count = 1, Bind = 0x28 }; var t = new Tex { W = w, H = h, Channels = 4 }; IntPtr onto; Ok(Fn<DTex>(dev, 5)(dev, ref d, IntPtr.Zero, out t.Res), "texture " + w + "x" + h); Ok(Fn<DView>(dev, 7)(dev, t.Res, IntPtr.Zero, out t.View), "view"); Ok(Fn<DView>(dev, 9)(dev, t.Res, IntPtr.Zero, out onto), "rtv");
    var was = bound; Bind(new[] { big }); Send(new[] { (float)big.W, big.H, w, h }); Fn<DUse>(ctx, 9)(ctx, less, IntPtr.Zero, 0); Marshal.WriteIntPtr(few, onto); output(ctx, 1, few, IntPtr.Zero); area[2] = w; area[3] = h; port(ctx, 1, area); draw(ctx, 3, 0);
    Marshal.WriteIntPtr(few, IntPtr.Zero); output(ctx, 1, few, IntPtr.Zero); Drop(onto); Fn<DUse>(ctx, 9)(ctx, paint, IntPtr.Zero, 0); if (was != null) Bind(was); return t;
  }
  void Send(float[] v) { Array.Copy(v, sent, Math.Min(v.Length, sent.Length)); var g = GCHandle.Alloc(sent, GCHandleType.Pinned); try { fill(ctx, values, 0, IntPtr.Zero, g.AddrOfPinnedObject(), 0, 0); } finally { g.Free(); } }
  public void Bind(Tex[] art) { bound = art; for (int i = 0; i < art.Length; i++) Marshal.WriteIntPtr(few, i * IntPtr.Size, art[i] == null ? IntPtr.Zero : art[i].View); Fn<DMany>(ctx, 8)(ctx, 0, art.Length, few); }
  /** 画一格，交上去。wait 等屏幕几格 */
  public void Paint(float[] v, int wait) {
    Send(v);
    Marshal.WriteIntPtr(few, target); output(ctx, 1, few, IntPtr.Zero); area[2] = W; area[3] = H; port(ctx, 1, area); draw(ctx, 3, 0); Ok(show(swap, wait, 0), "present");
  }
  protected delegate void DCopy(IntPtr c, IntPtr to, IntPtr from); protected delegate int DMap(IntPtr c, IntPtr res, int sub, int how, int flags, IntPtr to); protected delegate void DUnmap(IntPtr c, IntPtr res, int sub);
  /** 检查时用：画一格，不交上去，把颜色读回来（一点四个字节：蓝、绿、红、透明） */
  public byte[] Read(float[] v) {
    Send(v);
    Marshal.WriteIntPtr(few, target); output(ctx, 1, few, IntPtr.Zero); area[2] = W; area[3] = H; port(ctx, 1, area); draw(ctx, 3, 0);
    return Back();
  }
  /** 把画布上现在的样子读回来 */
  protected byte[] Back() {
    var d = new TexDesc { W = W, H = H, Mips = 1, Array = 1, Format = Bgra, Count = 1, Usage = 3, Cpu = 0x20000 }; IntPtr tex, back; Ok(Fn<DTex>(dev, 5)(dev, ref d, IntPtr.Zero, out tex), "staging"); Ok(Fn<DBuffer>(swap, 9)(swap, 0, ref ITexture, out back), "buffer"); Fn<DCopy>(ctx, 47)(ctx, tex, back); Drop(back);
    var m = Marshal.AllocHGlobal(16); try { Ok(Fn<DMap>(ctx, 14)(ctx, tex, 0, 1, 0, m), "map"); var from = Marshal.ReadIntPtr(m); int row = Marshal.ReadInt32(m, 8); var r = new byte[W * H * 4]; for (int y = 0; y < H; y++) Marshal.Copy(new IntPtr(from.ToInt64() + (long)y * row), r, y * W * 4, W * 4); Fn<DUnmap>(ctx, 15)(ctx, tex, 0); return r; } finally { Marshal.FreeHGlobal(m); Drop(tex); }
  }
  public void Dispose() { Drop(target); target = IntPtr.Zero; if (ctx != IntPtr.Zero) { try { Fn<DOne>(ctx, 110)(ctx); Fn<DOne>(ctx, 111)(ctx); } catch (Exception) { } } for (int i = kept.Count - 1; i >= 0; i--) Drop(kept[i]); kept.Clear(); dev = ctx = swap = factory = IntPtr.Zero; }
}
