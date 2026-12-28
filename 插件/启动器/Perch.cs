// 桌宠要用的三样窗口：她站的那一块、说话的纸条、右键菜单。都不进任务栏，点了也不抢焦点。
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

/** 她站的那一块。画由显卡直接交上去（Stage.cs）；鼠标不在她身上时整块都点得穿 */
class Perch : Form {
  [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, int key, byte alpha, int how);
  [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static extern IntPtr GetLong(IntPtr h, int i);
  [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] static extern IntPtr SetLong(IntPtr h, int i, IntPtr v);
  public Func<bool> Veto; public event Action<string> Told; bool solid; public bool On, Grab;
  public Perch(string name) { Text = name; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; Bounds = new Rectangle(-32000, -32000, 8, 8); CreateHandle(); SetLayeredWindowAttributes(Handle, 0, 255, 2); }
  protected override bool ShowWithoutActivation { get { return true; } }
  protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x80000 | 0x20 | 0x80 | 0x8000000 | 0x200000; return c; } }      // 分层、点得穿、不进任务栏、不抢焦点、画面不留底
  /** 点了也不抢焦点（菜单用） */
  public static void NoFocus(ToolStripDropDown m) { m.HandleCreated += (s, e) => SetLong(m.Handle, -20, new IntPtr(GetLong(m.Handle, -20).ToInt64() | 0x8000000L)); }
  /** 鼠标在她身上才接鼠标 */
  public bool Solid { get { return solid; } set { if (solid == value) return; solid = value; long s = GetLong(Handle, -20).ToInt64(); SetLong(Handle, -20, new IntPtr(value ? s & ~0x20L : s | 0x20L)); } }
  Rectangle seat; public void Put(int x, int y, int w, int h) { var to = new Rectangle(x, y, w, h); if (On && to == seat) return; seat = to; Win.SetWindowPos(Handle, IntPtr.Zero, x, y, w, h, On ? 0x14u : 0x54u); On = true; }
  /** 放到所有窗口上面，或者放回普通的一层 */
  public void Lift(bool top) { Win.SetWindowPos(Handle, new IntPtr(top ? -1 : -2), 0, 0, 0, 0, 0x13); if (top && !Win.Pinned(Handle)) { Win.SetWindowPos(Handle, new IntPtr(-2), 0, 0, 0, 0, 0x13); Win.SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13); } }      // 程序的头一扇窗，直接放到最前不作数，要先放下来再放上去（检查/hitme.cs 试出来的）
  public void Down() { if (On) { Win.ShowWindow(Handle, 0); On = false; } }
  void Say(string s) { if (Told != null) Told(s); }
  // 菜单开着的时候：别处点了一下（WM_INPUT，只是知道，不拦也不拖慢鼠标）、按了 Esc（只在这一会儿占着，免得传到 Claude 那边把它打断）
  [StructLayout(LayoutKind.Sequential)] struct Raw { public ushort Page, Usage; public int Flags; public IntPtr To; }
  [DllImport("user32.dll")] static extern bool RegisterRawInputDevices(Raw[] d, int n, int size);
  [DllImport("user32.dll")] static extern int GetRawInputData(IntPtr h, int what, byte[] to, ref int size, int head);
  [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, int mods, int key);
  [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
  bool alert; public int Heard; public bool Alert { get { return alert; } set {
    if (alert == value) return; alert = value; RegisterRawInputDevices(new[] { new Raw { Page = 1, Usage = 2, Flags = value ? 0x100 : 1, To = value ? Handle : IntPtr.Zero } }, 1, Marshal.SizeOf(typeof(Raw)));
    if (value) RegisterHotKey(Handle, 1, 0x4000, 0x1B); else UnregisterHotKey(Handle, 1);
  } }
  /** 这一条鼠标消息里有没有哪个键按下去 */
  bool IsPress(IntPtr raw) { int head = IntPtr.Size == 8 ? 24 : 16, n = 64; var b = new byte[n]; Heard++; return GetRawInputData(raw, 0x10000003, b, ref n, head) > 0 && BitConverter.ToInt32(b, 0) == 0 && (BitConverter.ToUInt16(b, head + 4) & 0x155) != 0; }
  protected override void WndProc(ref Message m) {
    switch (m.Msg) {
      case 0x21: m.Result = new IntPtr(3); return;             // 点她，焦点还在原来的窗口
      case 0x84: if (Veto != null && Veto()) { m.Result = new IntPtr(-1); return; } break;      // 菜单开着：就算她盖在上面，点的也是菜单
      case 0x201: Capture = true; Say("down"); return; case 0x203: Capture = true; Say("twice"); return; case 0x202: Say("up"); Capture = false; return; case 0x205: Say("menu"); return;
      case 0x204: case 0x206: case 0x207: case 0x208: case 0x209: return;      // 右键按下去别交给窗口自己处理：它会把鼠标一直抓在手里，菜单就收不到鼠标，要点第二下
      case 0xFF: if (IsPress(m.LParam)) Say("elsewhere"); break; case 0x312: Say("esc"); return;
      case 0x215: if (m.LParam != Handle) Say("up"); break;
      case 0x20: Cursor.Current = Grab ? Cursors.SizeAll : Cursors.Hand; m.Result = new IntPtr(1); return;
    }
    base.WndProc(ref m);
  }
}

/** 她头顶的纸条：深底、金线、衬线字。点它就去那个会话 */
class Word : Sheet {
  public Action Hit; double shown; int w, h; byte[] px; public string Now = ""; readonly double dpi; int tail; public Bitmap Look() { var b = new Bitmap(w, h, PixelFormat.Format32bppPArgb); var d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, b.PixelFormat); Marshal.Copy(px, 0, d.Scan0, px.Length); b.UnlockBits(d); return b; }      // Look 检查时用
 
  public Word(double dpi) : base("Claude 桌宠的话") { this.dpi = dpi; }
  protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle &= ~0x20; c.ExStyle |= 8; return c; } }
  protected override void WndProc(ref Message m) { if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; } if (m.Msg == 0x202) { if (Hit != null) Hit(); return; } if (m.Msg == 0x20) { Cursor.Current = Cursors.Hand; m.Result = new IntPtr(1); return; } base.WndProc(ref m); }
  static Font Serif(float px, FontStyle s) { foreach (var n in new[] { "Noto Serif SC SemiBold", "Noto Serif SC", "Source Han Serif SC", "FangSong", "SimSun" }) { var f = new Font(n, px, s, GraphicsUnit.Pixel); if (f.Name == n) return f; f.Dispose(); } return new Font("Microsoft YaHei UI", px, s, GraphicsUnit.Pixel); }
  /** who 是哪个会话，太长就截断；what 是怎么了 */
  public void Set(string who, string what) {
    Now = who + what; float k = (float)dpi; using (var big = Serif(15 * k, FontStyle.Regular)) using (var probe = new Bitmap(1, 1)) using (var pg = Graphics.FromImage(probe)) {
      var how = StringFormat.GenericTypographic; Func<string, float> wide = s => pg.MeasureString(s, big, 4000, how).Width; string name = who; while (name.Length > 2 && wide(name) > 210 * k) name = name.Substring(0, name.Length - 2).TrimEnd() + "…";
      bool two = name != ""; float tw = Math.Max(wide(name), wide(what)), line = 22 * k, pad = 14 * k; int foot = (int)(9 * k); w = (int)Math.Ceiling(tw + pad * 2 + 6 * k); h = (int)Math.Ceiling(line * (two ? 2 : 1) + 18 * k) + foot + 4; tail = w / 2;
      using (var b = new Bitmap(w, h, PixelFormat.Format32bppPArgb)) using (var g = Graphics.FromImage(b)) {
        g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit; float r = 9 * k, x0 = 2, y0 = 2, x1 = w - 3, y1 = h - foot - 3; using (var p = new GraphicsPath()) {
          p.AddArc(x0, y0, r * 2, r * 2, 180, 90); p.AddArc(x1 - r * 2, y0, r * 2, r * 2, 270, 90); p.AddArc(x1 - r * 2, y1 - r * 2, r * 2, r * 2, 0, 90); p.AddLine(tail + 7 * k, y1, tail, y1 + foot); p.AddLine(tail, y1 + foot, tail - 7 * k, y1); p.AddArc(x0, y1 - r * 2, r * 2, r * 2, 90, 90); p.CloseFigure();
          using (var br = new LinearGradientBrush(new RectangleF(0, 0, w, h), Color.FromArgb(246, 27, 24, 37), Color.FromArgb(246, 13, 13, 23), 90f)) g.FillPath(br, p); using (var pen = new Pen(Color.FromArgb(200, 201, 150, 74), Math.Max(1, k))) g.DrawPath(pen, p);
        }
        using (var gold = new SolidBrush(Color.FromArgb(255, 217, 138))) using (var pale = new SolidBrush(Color.FromArgb(246, 234, 219))) { float y = 10 * k; if (two) { g.DrawString(name, big, pale, new PointF((w - wide(name)) / 2, y), how); y += line; } g.DrawString(what, big, gold, new PointF((w - wide(what)) / 2, y), how); }
        px = new byte[w * h * 4]; var d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb); Marshal.Copy(d.Scan0, px, 0, px.Length); b.UnlockBits(d);
      }
    }
  }
  /** 尖角指着 x,y；浓淡慢慢变 */
  public void Follow(int x, int y, Rectangle room, double want, double dt) {
    shown += (want - shown) * (1 - Math.Exp(-dt / .09)); if (px == null || want == 0 && shown < .02) { shown = 0; if (On) Down(); Now = want == 0 ? "" : Now; return; }
    int l = Math.Max(room.Left + 4, Math.Min(room.Right - w - 4, x - tail)), t = Math.Max(room.Top + 4, y - h - (int)((1 - shown) * -6 * dpi)); Put(l, t, w, h, px, (int)(255 * Math.Min(1, shown * 1.02))); if (!On) { Win.SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x53); On = true; }
  }
}

/** 右键菜单的样子，和主题一套：深底、金字、衬线 */
class Dark : ToolStripRenderer {
  static readonly Color Ground = Color.FromArgb(20, 19, 30), Lit = Color.FromArgb(46, 38, 44), Gold = Color.FromArgb(255, 217, 138), Pale = Color.FromArgb(246, 234, 219), Line = Color.FromArgb(74, 60, 52);
  protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e) { using (var b = new SolidBrush(Ground)) e.Graphics.FillRectangle(b, e.AffectedBounds); }
  protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e) { using (var p = new Pen(Color.FromArgb(120, 92, 56))) e.Graphics.DrawRectangle(p, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1); }
  protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }
  protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e) { if (!e.Item.Selected) return; using (var b = new SolidBrush(Lit)) e.Graphics.FillRectangle(b, 3, 0, e.Item.Width - 6, e.Item.Height); }
  protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) { e.TextColor = e.Item.Selected ? Gold : Pale; base.OnRenderItemText(e); }
  protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e) { e.ArrowColor = Gold; base.OnRenderArrow(e); }
  protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e) { using (var p = new Pen(Line)) e.Graphics.DrawLine(p, 12, e.Item.Height / 2, e.Item.Width - 12, e.Item.Height / 2); }
  protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e) {                                 // 选中的画一颗罗盘星
    var r = e.ImageRectangle; float x = r.X + r.Width / 2f, y = r.Y + r.Height / 2f, a = Math.Min(r.Width, r.Height) * .44f, c = a * .24f; e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; using (var b = new SolidBrush(Gold)) e.Graphics.FillPolygon(b, new[] { new PointF(x, y - a), new PointF(x + c, y - c), new PointF(x + a, y), new PointF(x + c, y + c), new PointF(x, y + a), new PointF(x - c, y + c), new PointF(x - a, y), new PointF(x - c, y - c) });
  }
}
