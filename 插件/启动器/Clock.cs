// 天色按哪个时区的钟点走：四点清晨、八点白天、十六点傍晚、二十点夜里。
// 记在 ~/.claude/sunflower-clock.json 里，像 {"utc":8}；没有就是 8。在开屏海报左下角改，或者在 Claude 里输 /startup utc+9。
using System;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

static class Clock {
  static double zone = 8; static DateTime looked; static readonly object gate = new object();
  public static string Kept = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude", "sunflower-clock.json");      // 检查时换成别处的
  static bool Good(double v) { return v >= -12 && v <= 14; }
  /** 比 UTC 早几小时。隔几秒重看一眼文件，别处改了也跟得上 */
  public static double Zone {
    get {
      lock (gate) {
        if ((DateTime.UtcNow - looked).TotalSeconds < 4) return zone; looked = DateTime.UtcNow;
        try { var m = Regex.Match(File.ReadAllText(Kept), "\"utc\"\\s*:\\s*(-?[0-9.]+)"); double v; zone = m.Success && double.TryParse(m.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && Good(v) ? v : 8; } catch (Exception) { zone = 8; }
        return zone;
      }
    }
    set { if (!Good(value)) return; lock (gate) { zone = value; looked = DateTime.UtcNow; try { File.WriteAllText(Kept, "{\"utc\":" + value.ToString(CultureInfo.InvariantCulture) + "}"); } catch (Exception) { } } }
  }
  /** 那边现在几点，带小数 */
  public static double Hour { get { var t = DateTime.UtcNow.AddHours(Zone); return t.Hour + t.Minute / 60.0; } }
  /** 写在网址里、标题里的那种：8、5.5、-3 */
  public static string Text { get { return Zone.ToString(CultureInfo.InvariantCulture); } }
}
