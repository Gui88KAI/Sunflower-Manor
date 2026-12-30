# 葵园 Sunflower Manor

给 Claude 桌面端的一座庄园：开屏是进门，半边脸是她在看你，石中剑立在园里，桌宠是她出来走走。

*A manor for the Claude desktop app: an opening, a living half-face theme, a sword in the stone, and the girl who lives there.*

<p align="center">
  <a href="https://github.com/Gui88KAI/Sunflower-Manor/raw/materials/%E5%AE%A3%E5%8F%91/%E8%91%B5%E5%9B%AD.mp4">
    <picture>
      <source media="(prefers-reduced-motion: reduce)" srcset="https://raw.githubusercontent.com/Gui88KAI/Sunflower-Manor/materials/%E5%AE%A3%E5%8F%91/%E5%B0%81%E9%9D%A2.jpg">
      <source type="image/avif" srcset="https://raw.githubusercontent.com/Gui88KAI/Sunflower-Manor/materials/%E5%AE%A3%E5%8F%91/%E8%91%B5%E5%9B%AD.avif">
      <img src="https://raw.githubusercontent.com/Gui88KAI/Sunflower-Manor/materials/%E5%AE%A3%E5%8F%91/%E5%B0%81%E9%9D%A2.jpg" width="100%" alt="四十二秒逛完葵园：换皮前后，推开门，四个钟点四处地方，半边脸，拔剑，选模型，桌宠">
    </picture>
  </a>
  <br>
  <a href="https://github.com/Gui88KAI/Sunflower-Manor/raw/materials/%E5%AE%A3%E5%8F%91/%E8%91%B5%E5%9B%AD.mp4">下载有声音的版本</a>（42 秒，10 MB）
</p>

![开屏的四个时段：清晨、白天、傍晚、夜里](图/四个时段.jpg)

## 里面有什么

**开屏动画**　点桌面图标先放动画，Claude 在后面加载。背景跟着钟点走：4 点礼拜堂的回廊，8 点花园，16 点露台，20 点藏书馆。点她的头、书、头发、裙子和靴子，她都有反应。

**半边脸主题**　窗口里是她的半边脸：头发轻轻飘，瞳孔跟着鼠标，描线的金边也跟着鼠标流。有字的地方，画自己让开。

**选模型**　俳句、十四行诗、作品、寓言，四个模型四幅图案，思考强度是五朵花，旁边写着套餐额度用了多少。和应用自己的菜单同步。

![选模型：四幅图案对应四个模型](图/选模型.jpg)

**石中剑**　点「换一个」，那几个字的正上方长出一堆石头，上面插着一把剑。她跳过来把剑拔走，选模型的画面随着金光展开；收起来，剑自己飞回石头里。

![石头长出来，她跳过来拔剑，剑再飞回去](图/石中剑.jpg)

**桌宠**　她站在任务栏上陪着 Claude 干活：Claude 在写，她看书；等你点头，她招手；没事就在任务栏上四处走走，久了没人理就打瞌睡。点她会挥手，按住能拎起来，放在屏幕边上只露半个身子。

<p align="center">
  <img src="图/挥手.webp" height="200" alt="挥手">　<img src="图/看书.webp" height="200" alt="看书">　<img src="图/走路.webp" height="200" alt="走路">　<img src="图/拎起.webp" height="200" alt="被拎起来">
</p>

## 装上

只有 Windows 版，要先装好 Claude 桌面端。

**1. 装插件**　在桌面端点输入框旁边的 **+** → **Plugins** → **Add marketplace**，填 `Gui88KAI/Sunflower-Manor`，再点 **Add plugin**。在终端里用 Claude Code 的话，输入：

```
/plugin install sunflower-startup --marketplace Gui88KAI/Sunflower-Manor
```

要下 120 MB 左右。网慢、两分钟没下完会失败：先在 PowerShell 里运行 `setx CLAUDE_CODE_PLUGIN_GIT_TIMEOUT_MS 600000`，重开 Claude 再装。

**2. 放一个桌面图标**　开屏动画从图标进。在 PowerShell 里运行，桌面上会多一个「Sunflower Manor」；插件更新以后再运行一遍。

```powershell
$exe = Get-ChildItem "$env:USERPROFILE\.claude\plugins\cache\sunflower-manor\sunflower-startup\*\sunflower.exe" | Sort-Object LastWriteTime | Select-Object -Last 1
$link = (New-Object -ComObject WScript.Shell).CreateShortcut([Environment]::GetFolderPath('Desktop') + '\Sunflower Manor.lnk')
$link.TargetPath = $exe.FullName; $link.Save()
```

**3. 告诉她你叫什么**　打开同一个文件夹里的 `play.html`，找到 `name: ''`，填上你的名字。空着就叫你「朋友」。

## 常用的几句

| 在 Claude 里输入 | 做什么 |
|---|---|
| `/startup` | 再放一遍开屏。`/startup utc+9` 改时区，默认 UTC+8 |
| `/pick` | 选模型和思考强度 |
| `/face 亮`、`/face 暗` | 半边脸调亮、调暗。`/face off` 关掉，`/face on` 打开 |
| `/pet` | 叫桌宠出来。`/pet off` 收起来 |

每一样怎么用、怎么卸载，写在 [sunflower-startup/README.md](sunflower-startup/README.md)。

## 自己改

要有 Git Bash 和 Python 3；编译用的是 Windows 自带的 .NET Framework 4。在仓库根目录里：

```bash
bash 插件/启动器/装上.sh sunflower-startup/sunflower.exe      # 编 sunflower.exe
python -X utf8 dev/测试/sync.py                              # 改了 claude-startup 里的 js 以后
python -X utf8 插件/打包.py sunflower-startup/play.html       # 打包开屏页面
claude plugin test sunflower-startup                         # 插件的测试
```

| 文件夹 | 里面是什么 |
|---|---|
| `sunflower-startup/` | 插件本体，装的就是它 |
| `插件/启动器/` | `sunflower.exe` 的源码（C#）和画：启动器、窗口里的半边脸、桌宠、石中剑。`检查/` 里是不露面的检查 |
| `claude-startup/` | 开屏动画的网页，双击 `index.html` 就能看 |
| `人物设定/`、`提示词/` | 她长什么样，画她和背景用的提示词 |
| `dev/` | 本地预览和开屏的测试 |

原片、原图和做素材的脚本在 [`materials`](https://github.com/Gui88KAI/Sunflower-Manor/tree/materials) 分支，不需要就不用下：只要主分支，用 `git clone --single-branch`。

## 出处

- 人物是 Gui88KAI 二次创作的角色，版权归 Gui88KAI 所有。
- 画和视频用 Gemini 生成，抠像、剪接、补帧（[RIFE](https://github.com/nihui/rife-ncnn-vulkan)）以后才进程序。
- 最早的灵感来自 [dsh-startup-screen](https://github.com/6shenhonghong9/dsh-startup-screen)。
- 这是个人做的非官方作品，和 Anthropic 没有关系。Claude 是 Anthropic 的商标。
