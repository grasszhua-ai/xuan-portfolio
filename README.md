# 五人桌宠巡游（WPF / .NET 8）

一个可配置的 Windows 独立桌宠原型。五个临时占位角色会在屏幕底部自动巡游，随机切换行走、待机和睡眠，并自动进行“排泄 → 追逐 → 吃完 → 下一位”的接力循环。鼠标不动时动画仍会继续。

> 当前版本刻意只使用程序生成的彩色占位角色，不会处理或发布照片中真实人物的肖像。替换为真人素材前，请取得照片中每个人对具体呈现方式的明确同意。

## 功能

- 透明、无边框、始终置顶、不会出现在任务栏中的 WPF 窗口。
- 五名角色沿工作区底部巡游，支持行走、待机、睡眠、拖动和双击唤醒。
- 自动巡游接力：当前领队排泄，后继者依次追逐并吃掉目标，然后成为下一位领队。
- 右键菜单：喂正常食物、强制排泄、清理排泄物、暂停/继续活动、退出。
- `pet-config.json` 控制尺寸、速度、时长、台词、颜色和每个动作的帧路径。
- 启动时会验证五个角色是否都声明了完整的 `Walk / Idle / Sleep / Drag / Poop / Chase / Eat` 动作；缺失素材会安全回退到动态占位画面。

## 在 Windows 下载当前分支

### 方法一：直接下载 ZIP（最省事）

1. 打开本项目的 GitHub 页面。
2. 点击左上角分支选择器，选择当前分支 **`work`**。
3. 点击 **Code → Download ZIP**。
4. 下载完成后右键 ZIP，选择“全部解压”。不要直接在压缩包中运行程序。

### 方法二：使用 Git

已经安装 [Git for Windows](https://git-scm.com/download/win) 时，在 PowerShell 中运行：

```powershell
git clone --branch work --single-branch <本项目的 GitHub 仓库地址>
cd xuan-portfolio
```

`<本项目的 GitHub 仓库地址>` 可从 GitHub 页面 **Code → HTTPS** 复制。如果分支名称以后发生变化，将命令中的 `work` 换成 GitHub 分支选择器显示的名称。

## 最简单的运行方法（无需安装 .NET）

每次推送后，GitHub Actions 都会在真正的 Windows 环境中编译项目，并生成包含 exe 和配置文件的下载包：

1. 打开 GitHub 项目页面的 **Actions** 标签。
2. 左侧选择 **Windows build**，打开最新一条带绿色对勾的运行记录。
3. 在页面底部 **Artifacts** 区域下载 **`DesktopPets-win-x64`**。
4. 解压下载的 ZIP，保持 `DesktopPets.exe` 和 `pet-config.json` 在同一目录。
5. 双击 **`DesktopPets.exe`**。这是自包含版本，不需要预装 .NET；如果 Windows SmartScreen 提示未知发布者，可在确认下载来源是本仓库后选择“更多信息 → 仍要运行”。

如果当前分支还没有构建记录，可进入 **Actions → Windows build → Run workflow**，选择 `work` 分支并手动运行。GitHub 登录用户必须对仓库具有运行工作流的权限。构建产物默认保留 30 天。

## 从源代码运行（开发者方式）

需要 Windows 10/11 和 [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)：

```powershell
dotnet restore
dotnet run --project DesktopPets.csproj
```

配置文件必须和 exe 位于同一目录。修改 JSON 后重启程序即可生效。图片路径相对于配置文件目录；支持 PNG/JPG。每个动作可放多张帧，程序按 `AnimationFps` 播放。空帧数组会显示内置占位角色。

## 替换角色素材

1. 为每个人制作透明背景 PNG 帧，例如 `Assets/Pet2/walk-01.png`。
2. 在 `pet-config.json` 对应角色的 `Animations` 中填写相对路径。
3. 为全部七种动作提供至少一帧；启动时的检查结果会显示在调试输出中。
4. 建议所有帧采用相同画布大小和脚底基线，以避免动画抖动。

## 在本机生成 Windows exe

在 Windows PowerShell 中执行：

```powershell
dotnet publish DesktopPets.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true
```

输出位于 `bin\Release\net8.0-windows\win-x64\publish\DesktopPets.exe`。`pet-config.json` 会自动复制到发布目录；它保持外置，方便无需重新编译就调整素材和数值。若只在已安装 .NET 8 Desktop Runtime 的电脑运行，可将 `--self-contained` 改为 `false` 以减小体积。

## GitHub Actions Windows 编译验证

`.github/workflows/windows-build.yml` 会在以下情况自动运行：

- 向任意分支推送代码；
- 创建或更新 Pull Request；
- 在 GitHub Actions 页面手动触发。

工作流使用 `windows-latest` 和 .NET 8，依次执行依赖还原、Release 编译、自包含 `win-x64` 单文件发布，然后通过 Actions Artifact 上传完整运行目录。任何编译错误都会让工作流显示红色失败标记，因此绿色对勾同时代表项目已通过 Windows WPF 编译验证。
