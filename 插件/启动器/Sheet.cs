// 没有显卡时用的薄片：画好一张交给系统，系统叠到桌面上。
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

/** 贴在别的窗口上面的一张薄片。颜色按“预乘”写：透明度 0、颜色照写，就是只加光不盖 */
class Sheet : Form {
  [StructLayout(LayoutKind.Sequential)] struct Blend { public byte Op, Flags, Alpha, Format; }
  [StructLayout(LayoutKind.Sequential)] struct Head { public int Size, W, H; public short Planes, Bits; public int Pack, Bytes, Dx, Dy, Used, Key; }
  [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc, ref Head head, uint use, out IntPtr bits, IntPtr section, uint offset);
  [StructLayout(LayoutKind.Sequential)] struct Info { public int Size; public IntPtr Screen, At, Big, From, Src; public int Key; public IntPtr How; public int Flags; public IntPtr Dirty; }
  [DllImport("user32.dll", SetLastError = true)] static extern bool UpdateLayeredWindowIndirect(IntPtr h, ref Info i);
  [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
  [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
  [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
  [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
  [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
  [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
  [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint cmd);

  IntPtr dc, map, old, bits; readonly IntPtr few = Marshal.AllocHGlobal(64); int w, h; public bool On;
  public Sheet(string name) { Text = name; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; Bounds = new Rectangle(-32000, -32000, 1, 1); CreateHandle(); }
  protected override bool ShowWithoutActivation { get { return true; } }
  protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x80000 | 0x20 | 0x80 | 0x8000000; return c; } }      // 分层、点得穿、不进任务栏、不抢焦点
  /** 换上一张 nw×nh 的画，左上角放在屏幕的 x,y。只动了一小块的话说一声是哪块，别的地方就不用重算 */
  public bool Put(int x, int y, int nw, int nh, byte[] px, int alpha, Rectangle? part = null) {
    var s = GetDC(IntPtr.Zero); try {
      if (dc == IntPtr.Zero) dc = CreateCompatibleDC(s);
      if (nw != w || nh != h) { part = null; Free(); var head = new Head { Size = 40, W = nw, H = -nh, Planes = 1, Bits = 32 }; map = CreateDIBSection(s, ref head, 0, out bits, IntPtr.Zero, 0); old = SelectObject(dc, map); w = nw; h = nh; }
      if (part == null) Marshal.Copy(px, 0, bits, w * h * 4); else for (int r = part.Value.Y; r < part.Value.Bottom; r++) { int o = (r * w + part.Value.X) * 4; Marshal.Copy(px, o, bits + o, part.Value.Width * 4); }
      int n = 0; foreach (var v in new[] { x, y, w, h, 0, 0, (int)alpha << 16 | 1 << 24, part == null ? 0 : part.Value.X, part == null ? 0 : part.Value.Y, part == null ? w : part.Value.Right, part == null ? h : part.Value.Bottom }) { Marshal.WriteInt32(few, n, v); n += 4; }
      var i = new Info { Screen = s, At = few, Big = few + 8, From = dc, Src = few + 16, How = few + 24, Flags = 2, Dirty = part == null ? IntPtr.Zero : few + 28 }; i.Size = Marshal.SizeOf(i);
      return UpdateLayeredWindowIndirect(Handle, ref i);
    } finally { ReleaseDC(IntPtr.Zero, s); }
  }
  void Free() { if (map != IntPtr.Zero) { SelectObject(dc, old); DeleteObject(map); map = IntPtr.Zero; } w = h = 0; }
  protected override void Dispose(bool d) { Free(); if (dc != IntPtr.Zero) { DeleteDC(dc); dc = IntPtr.Zero; Marshal.FreeHGlobal(few); } base.Dispose(d); }
  /** 露出来，紧贴在 under 上面一层 */
  public void Raise(IntPtr under) {
    var up = GetWindow(under, 3); if (On && up == Handle) return;
    Win.SetWindowPos(Handle, up == Handle ? GetWindow(Handle, 3) : up, 0, 0, 0, 0, On ? 0x13u : 0x53u); On = true;
  }
  public void Down() { if (On) { Win.ShowWindow(Handle, 0); On = false; } }
  public static byte[] Bytes(Bitmap b) {
    var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb); var r = new byte[b.Width * b.Height * 4]; Marshal.Copy(d.Scan0, r, 0, r.Length); b.UnlockBits(d); return r;
  }
}
