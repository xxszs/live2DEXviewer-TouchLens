<p align="center">
  <img src="assets/touchlens.svg" width="88" alt="TouchLens">
</p>
<h1 align="center">TouchLens</h1>
<p align="center">在桌宠上找到可点击的位置，查看下一步能去哪里，点错时退回去。</p>
<p align="center"><b>简体中文</b> · <a href="README.en.md">English</a> · <a href="docs/guide.md">使用指南</a> · <a href="CHANGELOG.md">更新记录</a></p>

**1.4.0　·　Windows x64　·　Steam 版 Live2DViewerEX 2026.11.20 指定构建**

TouchLens 是非官方桌宠扩展。内置面板和独立控制台共用一份模型状态。装好扩展后，关掉控制台也能在桌宠上操作。

> **分发状态**　当前按私有项目整理。源码依赖宿主内部接口，安装时会更改两份加载清单。公开分发授权尚未确认，请先阅读[权限与第三方说明](NOTICE.md)。

## 从第一个触点开始

1. 在「中心按钮」模式下，点一个绿色编号。紫色区域支持滑动或抚摸，白线表示方向。
2. 打开「阶段导航」。如果出现 S2，点阶段名查看路径，再决定是否前往。橙色代表推测路径。
3. 连续点击 A、B、C 后选择「回退 2 次」，程序会尝试恢复到点 B 之前，保留 A 的结果。

<table>
<tr>
<td width="46%" align="center"><img src="assets/panel.png" width="360" alt="外部控制台示例，显示阶段、回退和动画播放控件"><br><sub>控制台示例 · 模拟数据</sub></td>
<td valign="top">

### 触点

在中心编号、区域框与隐藏之间切换。按区域名、动作名或去向检索。

### 阶段

按当前可用触点区分阶段。逐步确认路线，遇到滑动或长按时等待手动操作。

### 播放

选择轨道，使用 0.25× 至 4× 倍速、暂停、定位、重播、解卡或结束动画。

### 回退

保存最近 24 次短点击。每次可回退 1、2 或 3 次，切换模型会清空记录。

</td>
</tr>
</table>

## 运行与测试

从仓库根目录打开 PowerShell。界面测试只需要 Windows 桌面和 64 位 .NET Framework 4.x 编译器。编译正式程序还需要本地安装的兼容版本。

```powershell
.\tests\check.ps1
.\src\build.ps1
```

程序生成在 `build\TouchLens.exe`。先从系统托盘完全退出桌宠，再运行它，核对安装目录，点「安装扩展」或「升级扩展」，然后重启桌宠。按 **Ctrl + Alt + T** 切换内置面板。

- [安装、非默认路径、升级与卸载](docs/guide.md)
- [构建、测试与代码结构](docs/development.md)
- [私有仓库导入与发布前核对](docs/publishing.md)

## 能恢复什么

回退尝试恢复触点开关、动画轨道和播放位置。模型脚本、声音、存档和物理状态可能继续变化。阶段按可用触点命名，S1 是这次观察的起点。相同触点组合背后的剧情分支可能无法区分。
