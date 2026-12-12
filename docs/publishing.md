# 私有仓库与发布准备

[返回首页](../README.md) · [权限说明](../NOTICE.md)

**建议仓库名**　TouchLens

**一句话介绍**　非官方 Live2DViewerEX 桌宠扩展，支持触点识别、阶段导航、动画控制和点击回退。

## 导入 GitHub 私有仓库

1. 解压源码包，进入能看到 `README.md`、`src` 和 `tests` 的目录。不要提交整个下载目录或 Windows 运行包。
2. 在 GitHub 新建名为 TouchLens 的空仓库，选择 **Private**。保留空仓库，不要预先创建 README、.gitignore 或许可证。
3. 在项目目录打开 PowerShell，先检查 Git 的提交姓名与邮箱。在意隐私时，使用 GitHub 账户设置中提供的隐私邮箱。
4. 运行下面的命令，把远端地址中的 `YOUR-ACCOUNT` 换成自己的用户名。提交之前检查 `git status` 列出的文件。若已在带提交记录的本地仓库里，从核对远端地址开始。

```powershell
git init -b main
git add .
git status --short
git commit -m "Prepare TouchLens 1.4.0 for private review"
git remote add origin https://github.com/YOUR-ACCOUNT/TouchLens.git
git remote -v
git push -u origin main
```

仓库内应直接看到中文首页。若首页外面又套了一层 TouchLens 文件夹，请核对执行命令时所在的目录。

## 公开之前

- [ ] 分别核对宿主、平台与依赖的许可范围。保存书面答复，不把私人邮件提交进仓库。
- [ ] 根据实际权限决定是否公开源码、是否允许分发 Windows 包、是否适用开源协议。暂不明确时保持私有。
- [ ] 检查 Git 记录和待发布文件。排除模型、宿主 DLL、SDK、日志、密钥、用户名和私人截图。
- [ ] 用干净的源码包构建，核对安装、升级、卸载和主机版本，记录无法验证的场景。
- [ ] 仅在确认允许的情况下创建对应版本标签，按授权范围附上运行包、说明与 SHA-256。不要上传整个 build 文件夹。

## 给 Pavo Studio 的询问草稿

收件地址见[官方文档](https://live2d.pavostudio.com/doc/zh-cn/)。以下内容供编辑，尚未发送。

**主题**　咨询 Live2DViewerEX 非官方扩展 TouchLens 的开发和分发许可

您好！

我整理了一款个人使用的 Windows 扩展 TouchLens，提供触点提示、动画播放控制、阶段导航和点击回退。我希望在 GitHub 上免费分享，想先确认哪些内容可以发布。

为实现内置面板，开发时查看了本机托管程序集的类型与方法实现。扩展依赖内部接口，安装时会添加 TouchLens.dll，并在 ScriptingAssemblies.json 和 RuntimeInitializeOnLoads.json 中登记加载项。它没有采用纯 ExAPI 方案。计划分享的文件不包含 Live2DViewerEX 本体、SDK、工坊模型或音频。

请问是否允许按此方式开发，以及分别公开扩展源码和编译后的免费安装程序？若需要限定功能、注明兼容范围、补充声明或改用指定接口，也请告知。若还需要联系其他权利方，希望您能指明方向。

感谢您的时间！
