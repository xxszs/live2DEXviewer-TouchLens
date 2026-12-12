<p align="center"><img src="assets/touchlens.svg" width="88" alt="TouchLens"></p>
<h1 align="center">TouchLens</h1>
<p align="center">Find interactive areas, follow model transitions and undo recent taps.</p>
<p align="center"><a href="README.md">简体中文</a> · <b>English</b> · <a href="NOTICE.md">Distribution status</a></p>

'm just sick and tired of Live2DViewerEX's painfully slow animations and ridiculously long, unskippable animation locks!!!

Made with AI (literally everything except these two sentences was written by AI).
✨ Key Features
- Real-time detection of interactive areas
- Automatic recognition of taps, swipes, and long presses
- Switch between centered buttons and bounding boxes
- Adjustable animation speed from 0.25× to 4×
- Pause, replay, seek, and stop animations
- Stage analysis and navigation
- Undo the last 1–3 clicks
- Built-in floating control panel
I wouldn't recommend reading anything below this point..............................

## Quick start

From the repository root in PowerShell, run the panel checks with the 64-bit .NET Framework 4.x compiler. The production build also needs a compatible local viewer installation.

```powershell
.\tests\check.ps1
.\src\build.ps1
# Example for a custom Steam library
.\src\build.ps1 -Viewer 'D:\SteamLibrary\steamapps\common\Live2DViewerEX'
```

1. Exit the viewer from the system tray and close any previous TouchLens controller.
2. Run `build\TouchLens.exe`. Verify the directory at the bottom. Use **选择目录** to change it.
3. Choose **安装扩展** (install) or **升级扩展** (upgrade). Restart the viewer. **Ctrl + Alt + T** toggles the embedded panel.
4. To uninstall, close the viewer and select **移除扩展** in the same controller. Keep that executable, especially for a custom build.

## Controls

| Panel label | Purpose |
| --- | --- |
| 中心按钮 / 区域框 / 隐藏 | Switch between numbered centers, bounds and hidden markers. Purple supports drags or strokes. |
| 阶段导航 | Inspect routes between sets of active hotspots. Orange routes are predictions. Some steps require a gesture. |
| 取消导航 | Stop future steps. Actions already sent may continue. |
| 回退 1 / 2 / 3 次 | Restore the state before the selected tap. Up to 24 short taps are kept in memory for the current model. |
| 动画播放 | Set track, speed (0.25–4×), pause or seek. |
| 解卡 / 结束动画 | Release a detected wait or stop an active motion. Recovery can stop model audio. |

<details>
<summary>Controller preview with synthetic data</summary>

<img src="assets/panel.png" width="430" alt="Sample session showing stage navigation, undo and playback controls">

</details>

A stage is identified by available interactions. Story branches with the same interactions can look identical. Undo attempts to restore animation positions and switches. It cannot reliably restore script variables, saved progress, audio or physics. Switching or reloading a model clears history.

The installer checks the viewer assembly hash, embeds its own plugin and registers it in `ScriptingAssemblies.json` and `RuntimeInitializeOnLoads.json`. The repository excludes viewer binaries, models and SDKs. See [development notes](docs/development.md) and [release checklist](docs/publishing.md) in Chinese.
