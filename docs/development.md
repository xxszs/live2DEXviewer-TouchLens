# 本地开发与验证

[首页](../README.md) · [使用指南](guide.md)

## 环境

Windows x64 桌面会话，PowerShell 5.1 或 7，以及系统 .NET Framework 4.x 的 `Framework64\v4.0.30319\csc.exe`。源码以 UTF-8 编译，使用 C# 5 语法。正式构建从本机兼容的 Steam 安装目录读取引用，不下载依赖。

在根目录运行以下命令。第二条使用默认安装路径，第三条适用于自定义路径，二选一。

```powershell
.\tests\check.ps1
.\src\build.ps1
.\src\build.ps1 -Viewer 'D:\SteamLibrary\steamapps\common\Live2DViewerEX'
```

`build\TouchLens.exe` 是含扩展资源的控制台。`build\TouchLens.dll` 是中间产物。编译不会自动安装。项目没有设置向外部服务上传构建产物的任务。

## 测试层次

| 入口 | 验证范围 |
| --- | --- |
| `tests/check.ps1` | 使用模拟数据测试清单登记、重复登记与移除、检索、控制指令、阶段按钮和回退。输出预览图到 `build/checks/panel.png`。无需宿主。 |
| `.\src\build.ps1 -CompileTests` | 在正常构建之外编译 `tests/Tests.cs`，生成 `build/integration/TouchLens.dll`。该选项只编译，不运行集成测试。 |
| 独立测试环境 | 集成测试依赖 Unity 运行时和模拟模型。成功标记为 `TOUCHLENS_TESTS_OK`。测试入口会主动退出所在进程，禁止装进日用桌宠。 |

在兼容的隔离环境中做回归时，覆盖模型切换、倍率还原、连续点击、阶段分支、手势等待、超时和取消。真实模型行为须单独验证。面板检查不覆盖实际文件写入、宿主输入转发和工坊模型。

## 代码结构

| 文件 | 责任 |
| --- | --- |
| `src/Engine.cs` | Unity 启动入口、宿主模型、触点收集和轨道播放 |
| `src/Dock.cs` | 内置面板绘制与输入 |
| `src/Stages.cs`、`src/Navigation.cs` | 识别可用触点组合、规划和确认路径 |
| `src/Undo.cs` | 短点击记录、动画与开关恢复 |
| `src/Shared.cs` | 本地共享内存通道及请求、快照格式 |
| `src/Panel.cs`、`src/Setup.cs` | Windows 控制台与安装、移除逻辑 |
| `tests/PanelChecks.cs`、`tests/Tests.cs` | 清单与界面检查、宿主集成测试 |

## 维护版本

`VERSION` 使用三段版本号。更新时同步控制台标题、升级提示、README 与更新记录。修改共享内存格式时评估是否需要更新通道后缀。保留实际分发的构建文件及校验值，不能靠重编译推断旧文件的哈希。
