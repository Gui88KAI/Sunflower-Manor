# 葵园：原片和做素材的脚本

[`main`](https://github.com/Gui88KAI/Sunflower-Manor) 分支是装得上、编得出的那一套；这里是做它用的原片、原图、提示词和脚本。两边的文件夹对得上，放到一起就能接着做：

```bash
git clone --single-branch https://github.com/Gui88KAI/Sunflower-Manor.git
cd Sunflower-Manor
git fetch origin materials
git checkout FETCH_HEAD -- dev 素材 人物设定
```

| 文件夹 | 里面是什么 | 做出来的是 |
|---|---|---|
| `dev/影/` | 她的动作：原片 `原/`、提示词 `词/`、剪和抠像的脚本、压好的片子 `成/`。桌宠的原片也在 `原/宠_*.mp4` | `claude-startup/film.js` |
| `dev/背景/` | 开屏四个时段的背景：原图 `图/`、成品 `成/`、着色器 | `claude-startup/splash.js` 里的画 |
| `dev/桌宠/` | `整段/` 是现在用的动作，`帧/` 是早一版的关键姿势（往右看、落地还在用） | `插件/启动器/画/` 里的 `moves.bin`、`reel.bin` |
| `dev/剑/` | 石中剑：石堆、剑、拔剑的片子 | `stones.png`、`pull.bin`、`arms.bin` |
| `dev/主题/` | 窗口里的半边脸：线稿、眼睛、四幅图案 | 插件的 `hooks/scene.ts`，启动器的 `face.jpg`、`light.png` 等 |
| `素材/出场视频/` | 桌宠从裂隙里爬出来那一段 | `intro.bin` |
| `宣发/` | 四十二秒的宣发片：`葵园.mp4` 有声音，`葵园.avif` 没声音、会自己放 | `main` 首页最上面那段 |
| `人物设定/参考/逐帧/` | 一帧一帧画的动作，现在只当参考 | |

每个文件夹里的 `说明.md` 写着怎么一步步做、踩过哪些坑。脚本都在仓库根目录里跑，先建好放中间结果的文件夹，再开本地预览：

```bash
mkdir -p dev/影/剪 dev/影/补 dev/影/成/记 dev/桌宠/整段/段
node dev/server.js
```

- 让 Gemini 出图、出视频的那几个脚本绑着作者的电脑，没有放。文档里提到 `dev/gemini/`、`生.sh` 的地方，换成你自己的办法，把结果放到 `dev/影/原/` 就行。
- 补帧接的是自己的脚本：环境变量 `RIFE_PS1` 是脚本的位置，`RIFE_OUT` 是它存结果的文件夹。
