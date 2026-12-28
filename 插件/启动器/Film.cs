// 整段的片子：出场是“从时空裂隙里爬出来”那段视频（画/intro.bin，怎么做的见 dev/桌宠/帧/出场.js），拔剑是 画/pull.bin（见 dev/剑/）。
// 另开一个线程提前解几帧放着，画的时候按时间取；解不过来就跳帧，不拖慢。放完整个丢掉。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;

class Film : IDisposable {
  class Pic { public int At; public byte[] Px; }
  readonly Reel reel; readonly Queue<Pic> ready = new Queue<Pic>(); readonly Stack<byte[]> spare = new Stack<byte[]>(); readonly Thread worker; volatile int want; volatile bool over; volatile bool failed;
  public static bool Exists { get { return Assembly.GetExecutingAssembly().GetManifestResourceInfo("intro") != null; } }
  public int W { get { return reel.Wide; } } public int H { get { return reel.High; } } public int Fps { get { return reel.Steps; } } public int Count { get { return reel.Count; } }
  public int FeetX { get { return reel.FeetX; } } public int FeetY { get { return reel.FeetY; } } public int Figure { get { return reel.Figure; } }
  public bool Failed { get { return failed; } }
  public Film(Reel from = null) { reel = from ?? new Reel("intro"); worker = new Thread(Work) { IsBackground = true, Priority = ThreadPriority.AboveNormal }; worker.Start(); }
  void Work() {
    try {
      for (int i = 0; i < reel.Count && !over; i++) {
        while (!over) { lock (ready) if (ready.Count < 8) break; Thread.Sleep(3); }
        if (i < want - 1 && i < reel.Count - 1) continue;      // 落后了就跳过去
        byte[] buffer; lock (ready) buffer = spare.Count > 0 ? spare.Pop() : null; if (buffer == null) buffer = new byte[W * H * 4]; reel.Into(i.ToString(), buffer, W, H); lock (ready) ready.Enqueue(new Pic { At = i, Px = buffer });
      }
    } catch (Exception) { failed = true; }
  }
  /** 放到第 i 帧了：回不晚于 i 的最新一张和它是第几帧；还没解出来回 null。回来的这块下一次 Take 之前不会被改 */
  public byte[] Take(int i, out int at) {
    want = i; at = -1; lock (ready) {
      while (ready.Count > 1) { var e = ready.GetEnumerator(); e.MoveNext(); e.MoveNext(); if (e.Current.At > i) break; spare.Push(ready.Dequeue().Px); }
      if (ready.Count == 0 || ready.Peek().At > i) return null; at = ready.Peek().At; return ready.Peek().Px;
    }
  }
  public void Dispose() { over = true; worker.Join(500); }
}
