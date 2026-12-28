// 桌宠的画面：画好的关键动作和主机显卡补出来的中间帧，装在 画/reel.bin 里（怎么做的见 dev/桌宠/帧/）。
//   · Reel 管取图：按要显示的大小解开、缩好、交给显卡，用过的留着，太多了丢掉最久没用的
//   · Poses 管怎么走：关键动作连成一棵树（base 是根），要到哪个动作就顺着树一帧帧走过去，中途改主意就原路退回来，不会突然换画
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

/** 飘着的小东西：花瓣、星、z */
class Bit { public string Kind; public double X, Y, Size, Turn, Alpha; public bool AtRift; }      // AtRift：位置从裂隙算，不跟着她

/** 缩好、交给显卡的一张画。X、Y 是它左上角离脚底多远（屏幕像素），Alpha 点在身上用 */
class Cell { public Card.Tex Tex; public int W, H; public double X, Y; public byte[] Alpha; public long Used; }

class Reel {
  class Raw { public int X, Y, W, H, Color, ColorLen, Mask, MaskLen; }
  readonly Stream box; readonly Dictionary<string, Raw> raw = new Dictionary<string, Raw>(); readonly Dictionary<string, Cell> cells = new Dictionary<string, Cell>();
  public readonly int FeetX, FeetY, Figure, Steps, Wide, High; public double Scale; long tick, held; public long Room = 72L << 20;
  public Reel(string resource = "reel") {
    box = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource); var r = new BinaryReader(box); if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "C1RL") throw new InvalidDataException("reel");
    Steps = r.ReadInt32(); FeetX = r.ReadInt32(); FeetY = r.ReadInt32(); Figure = r.ReadInt32(); int n = r.ReadInt32();
    for (int i = 0; i < n; i++) { var name = Encoding.UTF8.GetString(r.ReadBytes(r.ReadByte())); var q = new Raw { X = r.ReadInt16(), Y = r.ReadInt16(), W = r.ReadInt16(), H = r.ReadInt16() }; q.ColorLen = r.ReadInt32(); q.Color = (int)r.BaseStream.Position; r.BaseStream.Position += q.ColorLen; q.MaskLen = r.ReadInt32(); q.Mask = (int)r.BaseStream.Position; r.BaseStream.Position += q.MaskLen; raw[name] = q; Wide = Math.Max(Wide, q.X + q.W); High = Math.Max(High, q.Y + q.H); }
  }
  /** 从程序文件里现取这一小段，不把整包抄进内存 */
  MemoryStream Cut(int at, int len) { var b = new byte[len]; lock (box) { box.Position = at; int got = 0, n; while (got < len && (n = box.Read(b, got, len - got)) > 0) got += n; } return new MemoryStream(b); }
  /** 不缩放，整幅解到 full（宽 fw 高 fh，预乘的 BGRA），没东西的地方清成透明。出场视频用，可以在别的线程里叫 */
  public void Into(string name, byte[] full, int fw, int fh) {
    var q = raw[name]; var mask = new byte[q.W * q.H]; using (var z = new DeflateStream(Cut(q.Mask, q.MaskLen), CompressionMode.Decompress)) { int at = 0, got; while (at < mask.Length && (got = z.Read(mask, at, mask.Length - at)) > 0) at += got; }
    Array.Clear(full, 0, full.Length); using (var ms = Cut(q.Color, q.ColorLen)) using (var im = new Bitmap(ms)) {
      var s = im.LockBits(new Rectangle(0, 0, q.W, q.H), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb); var row = new byte[s.Stride];
      for (int y = 0; y < q.H; y++) { Marshal.Copy(new IntPtr(s.Scan0.ToInt64() + (long)y * s.Stride), row, 0, s.Stride); int to = ((q.Y + y) * fw + q.X) * 4; for (int x = 0; x < q.W; x++, to += 4) { byte a = mask[y * q.W + x]; if (a == 0) continue; full[to] = row[x * 3] < a ? row[x * 3] : a; full[to + 1] = row[x * 3 + 1] < a ? row[x * 3 + 1] : a; full[to + 2] = row[x * 3 + 2] < a ? row[x * 3 + 2] : a; full[to + 3] = a; } }
      im.UnlockBits(s);
    }
  }
  public bool Has(string name) { return raw.ContainsKey(name); }
  public int Count { get { return raw.Count; } }
  public void Clear() { foreach (var c in cells.Values) Card.Free(c.Tex); cells.Clear(); held = 0; }
  public Cell Get(Stage stage, string name) {
    Cell c; if (cells.TryGetValue(name, out c)) { c.Used = ++tick; return c; }
    var q = raw[name]; var mask = new byte[q.W * q.H]; using (var z = new DeflateStream(Cut(q.Mask, q.MaskLen), CompressionMode.Decompress)) { int at = 0, got; while (at < mask.Length && (got = z.Read(mask, at, mask.Length - at)) > 0) at += got; }
    using (var full = new Bitmap(q.W, q.H, PixelFormat.Format32bppPArgb)) {
      var d = full.LockBits(new Rectangle(0, 0, q.W, q.H), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
      using (var ms = Cut(q.Color, q.ColorLen)) using (var im = new Bitmap(ms)) {
        var s = im.LockBits(new Rectangle(0, 0, q.W, q.H), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb); var row = new byte[s.Stride]; var outRow = new byte[q.W * 4];
        for (int y = 0; y < q.H; y++) { Marshal.Copy(new IntPtr(s.Scan0.ToInt64() + (long)y * s.Stride), row, 0, s.Stride); for (int x = 0; x < q.W; x++) { byte a = mask[y * q.W + x]; outRow[x * 4] = row[x * 3] < a ? row[x * 3] : a; outRow[x * 4 + 1] = row[x * 3 + 1] < a ? row[x * 3 + 1] : a; outRow[x * 4 + 2] = row[x * 3 + 2] < a ? row[x * 3 + 2] : a; outRow[x * 4 + 3] = a; } Marshal.Copy(outRow, 0, new IntPtr(d.Scan0.ToInt64() + (long)y * d.Stride), q.W * 4); }
        im.UnlockBits(s);
      }
      full.UnlockBits(d);
      double k = Scale; int w = (int)Math.Ceiling(q.W * k) + 2, h = (int)Math.Ceiling(q.H * k) + 2;
      using (var small = new Bitmap(w, h, PixelFormat.Format32bppPArgb)) {
        using (var g = Graphics.FromImage(small)) using (var ia = new ImageAttributes()) { ia.SetWrapMode(WrapMode.TileFlipXY); g.CompositingMode = CompositingMode.SourceCopy; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(full, new[] { new PointF(1, 1), new PointF((float)(1 + q.W * k), 1), new PointF(1, (float)(1 + q.H * k)) }, new RectangleF(0, 0, q.W, q.H), GraphicsUnit.Pixel, ia); }
        c = new Cell { W = w, H = h, X = (q.X - FeetX) * k - 1, Y = (q.Y - FeetY) * k - 1, Alpha = new byte[w * h], Used = ++tick };
        var p = small.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb); var line = new byte[w * 4]; for (int y = 0; y < h; y++) { Marshal.Copy(new IntPtr(p.Scan0.ToInt64() + (long)y * p.Stride), line, 0, w * 4); for (int x = 0; x < w; x++) c.Alpha[y * w + x] = line[x * 4 + 3]; }
        c.Tex = stage.Make(w, h, 4, false); stage.Fill(c.Tex, p.Scan0, p.Stride, false); small.UnlockBits(p);
      }
    }
    cells[name] = c; held += c.W * c.H * 4L;
    while (held > Room && cells.Count > 4) { string old = null; long best = long.MaxValue; foreach (var kv in cells) if (kv.Value.Used < best) { best = kv.Value.Used; old = kv.Key; } var gone = cells[old]; Card.Free(gone.Tex); held -= gone.W * gone.H * 4L; cells.Remove(old); }
    return c;
  }
}

/** 她现在是哪个姿势、要去哪儿 */
class Poses {
  class Leg { public string Key; public double Hold, Speed; }
  // 子姿势 → 父姿势、走一步要几秒
  static readonly Dictionary<string, string> Up = new Dictionary<string, string>(); static readonly Dictionary<string, double> Long = new Dictionary<string, double>();
  static void Edge(string child, string parent, double seconds) { Up[child] = parent; Long[child] = seconds; }
  static Poses() {
    Edge("shut", "base", .07); Edge("happy", "base", .2); Edge("wave0", "base", .13); Edge("wave1", "wave0", .13); Edge("wave2", "wave1", .13); Edge("wave3", "wave2", .17);
    Edge("bookS", "base", .24); Edge("bookM", "bookS", .16); Edge("book0", "bookM", .2); Edge("book1", "book0", .32); Edge("book2", "book1", .24); Edge("held", "base", .1); Edge("land", "base", .09); Edge("jump", "land", .09);
    Edge("stretch0", "base", .32); Edge("stretch", "stretch0", .30); Edge("sleep", "base", 1.4); Edge("sway", "base", 1.1); Edge("lookL", "base", .14); Edge("lookR", "base", .14);
    Edge("turn34", "base", .14); Edge("turn60", "turn34", .08); Edge("side", "turn60", .08); Edge("walkA1", "side", .07); Edge("walkA", "walkA1", .07); Edge("walkB", "walkA1", .07);
    Edge("turnR", "base", .14); Edge("turnR60", "turnR", .08); Edge("sideR", "turnR60", .08); Edge("walkAR1", "sideR", .07); Edge("walkAR", "walkAR1", .07); Edge("walkBR", "walkAR1", .07);
  }
  public static IEnumerable<string> Keys { get { yield return "base"; foreach (var k in Up.Keys) yield return k; } }
  public static string ParentOf(string k) { string p; return Up.TryGetValue(k, out p) ? p : null; }
  readonly Reel reel; readonly Queue<Leg> plan = new Queue<Leg>(); public string From = "base", To = "base"; double u = 1, rest; Leg now; bool looping; string[] loop;
  public Poses(Reel reel) { this.reel = reel; }
  public bool Moving { get { return u < 1; } }
  public bool Idle { get { return u >= 1 && plan.Count == 0 && rest <= 0 && !looping; } }
  public string At { get { return To; } }
  /** 要做一串：Then("wave1",0).Then("wave2",.1)…；Start 清掉还没做的 */
  public Poses Start() { Stop(); return this; }
  /** 一下子就是这个姿势（出场时她本来就在半空） */
  public void Snap(string key) { plan.Clear(); looping = false; loop = null; now = null; rest = 0; From = To = reel.Has(key) ? key : "base"; u = 1; }
  public Poses Then(string key, double hold = 0, double speed = 1) { if (reel.Has(key)) plan.Enqueue(new Leg { Key = key, Hold = hold, Speed = speed }); return this; }
  /** 走路那样来回转圈的一串，直到下一次 Start */
  public void Loop(params string[] keys) { Stop(); var ok = new List<string>(); foreach (var k in keys) if (reel.Has(k)) ok.Add(k); if (ok.Count == 0) return; loop = ok.ToArray(); looping = true; }
  int step;
  void Stop() {
    plan.Clear(); looping = false; loop = null; rest = 0; step = 0; now = null;
    if (u < .5) { var t = From; From = To; To = t; u = 1 - u; }      // 刚出发就改主意了，退回去
  }
  static List<string> Line(string k) { var r = new List<string> { k }; string p; while (Up.TryGetValue(k, out p)) { r.Add(p); k = p; } return r; }
  /** 树上相邻的下一个 */
  static string Hop(string a, string b) { var down = Line(b); int at = down.IndexOf(a); if (at > 0) return down[at - 1]; string p; return Up.TryGetValue(a, out p) ? p : down[down.Count - 1]; }
  /** 从 a 往 b 走的下一站。路上还没画出来的姿势直接跨过去，不停在上面 */
  string Next(string a, string b) { var n = a; for (int i = 0; i < 12 && n != b; i++) { n = Hop(n, b); if (reel.Has(n)) return n; } return b; }
  public void Step(double dt) {
    if (u < 1) { var child = Up.ContainsKey(To) && Up[To] == From ? To : Up.ContainsKey(From) && Up[From] == To ? From : To; double secs; if (!Long.TryGetValue(child, out secs)) secs = .15; u += dt * (now == null ? 1 : now.Speed) / secs; if (u < 1) return; u = 1; }
    if (rest > 0) { rest -= dt; return; }
    if (now == null) {
      if (looping) now = new Leg { Key = loop[step++ % loop.Length], Speed = 1 }; else if (plan.Count > 0) now = plan.Dequeue(); else return;
    }
    if (To == now.Key) { rest = now.Hold; now = null; return; }
    From = To; To = Next(From, now.Key); u = 0;
  }
  static double Ease(double t) { return t * t * (3 - 2 * t); }
  /** 这一刻该放哪张 */
  public string Frame() {
    if (u >= 1 || From == To) return reel.Has(To) ? To : "base";
    int m = reel.Steps, i = (int)Math.Round(Ease(Math.Max(0, Math.Min(1, u))) * m); if (i <= 0) return reel.Has(From) ? From : "base"; if (i >= m) return reel.Has(To) ? To : "base";
    bool isDown = ParentOf(To) == From;
    // 有的格子故意没要（补出来是糊的），有的段整段不补（差得太远，直接换）：就近取一格，只往前不往回
    for (int d = 0; d < m; d++) { int first = i * 2 < m ? i - d : i + d, other = i * 2 < m ? i + d : i - d; foreach (var j in new[] { first, other }) { if (j <= 0) { if (reel.Has(From)) return From; } else if (j >= m) { if (reel.Has(To)) return To; } else { var name = (isDown ? From + "-" + To : To + "-" + From) + "/" + (isDown ? j : m - j); if (reel.Has(name)) return name; } } }
    return "base";
  }
}
