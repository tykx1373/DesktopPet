# 开发与发布

面向维护者：环境、构建、自检、项目结构、数据目录、打包发布与更新检查原理。返回 [项目首页](../README.md) · 查看 [使用说明](usage.md)

## 环境与构建

需要 **.NET 10 SDK**（Windows Desktop）。

```powershell
dotnet build DesktopPet.csproj
# 或同时构建解决方案
dotnet build DesktopPet.slnx -c Debug
dotnet build DesktopPet.slnx -c Release
```

NuGet 依赖：

- `WPF-UI` 4.3.0
- `CommunityToolkit.Mvvm` 8.4.2

如果默认 NuGet 源不可用，可指定镜像源还原：

```powershell
dotnet restore DesktopPet.csproj --source https://repo.huaweicloud.com/repository/nuget/v3/index.json
```

> `DesktopPet.csproj` 设置了 `<NuGetAudit>false</NuGetAudit>`：在无法访问 `api.nuget.org` 漏洞库数据源的环境中，关闭还原期漏洞审计以避免 `NU1900` 警告。在可访问 nuget.org 的环境可删除该项，并用 `dotnet list package` 的 vulnerable 选项做安全审计。

### 自检与命令行参数

```powershell
bin\Release\net10.0-windows\DesktopPet.exe --selftest
```

在临时目录中运行配置迁移（v3→v4）、提醒星期 / 工作时段排程、长休息判定、统计与 CSV、轻量备份恢复、自动备份轮换、诊断包脱敏、主题与权重等检查；逐项结果写入日志与 `%TEMP%\DesktopPet-selftest.txt`，全部通过退出码为 0。

其他参数见 [使用说明 · 命令行参数](usage.md#命令行参数可选)：`--settings`、`--pomodoro`、`--stats`、`--clear-autostart`。

## 项目结构

```
├── App.xaml / App.xaml.cs          # 应用入口与服务组装、主题 / GPU 应用、启动检查更新
├── DesktopPet.csproj              # .NET 10 WPF 项目
├── DesktopPet.slnx
├── app.manifest                    # PerMonitorV2 DPI 感知
├── CHANGELOG.md                    # 更新日志
├── docs/                           # 使用说明 / 素材 / FAQ / 开发文档
├── assets/
│   ├── app.ico                     # 应用图标（薄荷果冻桌宠精灵，深蓝底 + 星星 + 指针尾巴）
│   └── builtin/                    # 内置 dot 画风奶蛙素材（manifest.json + pets / reactions / audio）
│       ├── manifest.json
│       ├── files.txt               # 内置资源释放清单
│       ├── pets/                   # 奶蛙（含眨眼 / 眼神）与奶蛙·原版
│       ├── reactions/              # 点击动作帧与长序列大笑
│       └── audio/                  # 互动音效
├── installer/
│   └── DesktopPet.iss             # Inno Setup 安装脚本
├── src/
│   ├── Core/
│   │   └── AppPaths.cs             # 运行数据目录集中定义
│   ├── Models/                     # AppSettings、SoundSettings、HotkeySettings、StatsModels、PomodoroSettings、ReminderDefinition、PetDefinition、SpriteFrame、ReactionDefinition、PetPackManifest 等
│   ├── Services/
│   │   ├── System/                 # SettingsService、AutoStartService、SingleInstanceService、ShellService、FileDialogService、UpdateService、LogService、BackupService、AutoBackupService、DiagnosticService、SelfTestService、FullscreenWatcherService、HotkeyService
│   │   ├── Assets/                 # PackService（zip 导入）、CustomAssetService（图片 / GIF 导入）、ParticleAssetService、SoundAssetService、AssetExportService、AssetCheckService
│   │   ├── Pets/                   # SpriteLibrary、BuiltInAssetService、PetLibraryManager、WanderService、SoundService、ScreenGeometry、ReminderService、PomodoroService、StatsService
│   │   └── UI/                     # TrayIconService、DarkMenuRenderer（深 / 浅色菜单渲染）、ThemeService（主题与强调色）、ParticleSystem
│   ├── ViewModels/                 # SettingsViewModel、PetViewModel、ReminderOptionViewModel、PomodoroViewModel、StatsViewModel、ParticleOptionViewModel、SoundSlotViewModel、HotkeyOptionViewModel、PetOptionViewModel、ReactionOptionViewModel、AccentOptionViewModel、PackOptionViewModel、AssetGroupViewModels
│   └── Views/                      # PetWindow、SettingsWindow、PomodoroWindow、StatsWindow、AdvancedImportWindow、Pages/*、Controls/ParticleLayer
├── THIRD_PARTY_NOTICES.md
├── LICENSE                         # GPL-3.0（仅覆盖程序代码）
└── README.md
```

## 数据目录

所有运行数据集中在 `%APPDATA%\DesktopPet\`（集中定义于 `src/Core/AppPaths.cs`）：

```
%APPDATA%\DesktopPet\
├── settings.json                   # 程序设置（Schema v4）
├── stats.json                      # 专注与健康提醒统计（保留最近 30 天）
├── packs\<素材包id>\               # 导入的素材包（manifest.json + 素材目录）
├── custom\pets\<id>\               # 单独导入的自定义形象
├── custom\reactions\<id>\          # 单独导入的自定义动作
├── custom\particles\<kind>.png     # 自定义粒子图片（heart / sparkle / droplet / note）
├── custom\sounds\<slot>.wav|mp3    # 自定义提示音（click / reminder / pomodoro）
├── backups\auto-yyyyMMdd.zip       # 每日自动备份（仅设置与统计，保留最近 N 份）
├── builtin\                        # 内置形象资源（首次启动自动释放）
├── logs\                           # 运行日志（按天、2 MB 滚动、保留 14 天）
└── cache\                          # 缓存文件
```

## 配置结构（Schema v4）要点

- 版本字段 `SchemaVersion`：`0/1` 旧结构 → `2` 内置健康提醒默认开启 → `3` 统计 / 音效 / 快捷键 / 停靠区 → `4` 排程增强 / 番茄钟扩展 / 自动备份 / 主题等；`SettingsService.Load` 逐级迁移，未知字段忽略，损坏文件另存为 `settings.json.corrupt` 后回退默认设置。
- 枚举：`Theme`（`Dark/Light/System`，枚举类型名为 `AppThemeMode` 以避免与 WPF `ThemeMode` 冲突）、`ReminderStyle`、`ReminderCategory`、`ReminderType`、`Weekdays`（`WeekdayMask` 位掩码，序列化为字符串）、`FocusReminderMode`、`ReactionWeight` 均带 `JsonStringEnumConverter`；`Pomodoro`、`Sounds`、`Hotkeys`、`Reminders` 等嵌套对象在 `Clamp()` 中补齐缺失项并校验范围。
- 关键默认值：粒子层留白 `DisplayHeight + 128`；提醒间隔 1–240 分钟；免打扰默认关（23:00–08:00）；稍后提醒 5 分钟；统计开；总音量 100；自动备份开、保留 5 份；自动检查更新关；主题深色、强调色 `#60A5FA`；长休息开（4 轮 / 15 分钟）、每日目标开（4 轮）；专注期间提醒 `Normal`；DockMode `Edge`（自定义停靠 ±36/±26、容差 52）；全局快捷键预填但默认关闭。

## 发布与打包

> 打包前先清理旧版本产物，`dist` 只保留当前版本的便携包与安装包（吉伊角色包 `DesktopPet-PetPack-1.3.0.zip` 除外）；`dist/publish` 仅作临时目录，上传发布后删除。

```powershell
# 清理 dist 旧版本产品
Remove-Item dist\DesktopPet-Portable-*.zip, dist\DesktopPet-Setup-*.exe -Force -ErrorAction SilentlyContinue
Remove-Item dist\publish -Recurse -Force -ErrorAction SilentlyContinue
# 清理 bin 残留（如改名前的旧 exe / 旧 win-x64 目录）并确认只剩当前 exe
Remove-Item bin\Release\net10.0-windows\win-x64 -Recurse -Force -ErrorAction SilentlyContinue
Get-ChildItem bin\Release\net10.0-windows -Filter *.exe
```

1. 同步版本号（见下方检查清单）并更新 `CHANGELOG.md`、本文档中涉及版本的示例。
2. 构建 Debug / Release 并运行 `--selftest`。
3. 发布自包含单文件 exe（内置 dot 画风奶蛙素材）：

```powershell
dotnet publish DesktopPet.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -p:DebugType=none -p:DebugSymbols=false `
  -o dist/publish
```

4. 便携版：把 `dist/publish/DesktopPet.exe` 压缩为 `dist/DesktopPet-Portable-<版本>-win-x64.zip`（如 `DesktopPet-Portable-1.13.1-win-x64.zip`），用 `Compress-Archive -CompressionLevel Optimal`。
5. 安装包（需安装 Inno Setup 6）：

```powershell
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" installer\DesktopPet.iss
```

生成 `dist/DesktopPet-Setup-<版本>.exe`（如 `DesktopPet-Setup-1.13.1.exe`）：为所有用户安装到 `C:\Program Files\DesktopPet`，创建开始菜单快捷方式，可选桌面快捷方式与开机自启，带卸载项。安装脚本中 `PrivilegesRequired=admin` 与 HKCU 自启项混用会出现 Inno Setup 提示，属预期现象。

6. 角色包另行分发（**不在本仓库内**）：`dist/DesktopPet-PetPack-1.3.0.zip`（吉伊角色包，含「吉伊·雨衣」「吉伊·微笑」2 套形象与 4 个点击动作，不含已内置的奶蛙）。
7. 冒烟启动发布版 `dist/publish/DesktopPet.exe --settings`，确认版本号、日志与主题 / 渲染 Tier 正常；随后提交、打标签并推送，创建 GitHub Release 上传两个附件，最后删除 `dist/publish`、`bin\Release\net10.0-windows\win-x64` 与临时文件。

### 发布检查清单

- [ ] `DesktopPet.csproj` 的 `<Version>`
- [ ] `installer/DesktopPet.iss` 的 `MyAppVersion` 与 `VersionInfoVersion`（`x.y.z.0`）
- [ ] `SettingsViewModel.VersionText` 的兜底版本字符串
- [ ] `CHANGELOG.md` 新增当前版本条目
- [ ] `README.md` / `docs/` 中如有版本示例同步
- [ ] Debug 与 Release 构建 0 警告 0 错误；`--selftest` 全通过
- [ ] 产物版本 `FileVersion=x.y.z.0`、`ProductVersion=x.y.z`（csproj 已设 `IncludeSourceRevisionInInformationalVersion=false`）
- [ ] `dist` 仅保留当前版本 zip、Setup 与示例素材包

## 检查更新原理

- 关于页「检查更新」与启动自动检查（可选）都请求 `https://api.github.com/repos/tykx1373/DesktopPet/releases/latest`，读取 `tag_name` 去掉 `v` 前缀后与当前程序集版本比较；有更新时弹窗提示并可打开对应 Release 页面。
- 启动自动检查：开启后启动约 10 秒静默执行；发现新版本且与 `LastNotifiedUpdateVersion` 不同时，用托盘气泡提示一次并记录该版本号，点击气泡打开 Release 页面。
- 发布新版本时需按上方检查清单同步版本号并创建 Release（含两个附件），否则客户端无法检测到更新。

## 已知限制与设计约定

- 单桌宠；多显示器按工作区换算支持，但不支持同时显示多只桌宠。
- 拖拽抛掷物理、陪伴值（亲密度）已刻意移除，不再计划加入。
- 页面切换不做过渡动画；`Fps` 设置仅表示逐帧动画播放速度，不是渲染刷新率。
- Windows 内置系统提示音音量由系统控制，总音量只作用于导入的自定义音频与动作自带 WAV。
- 自动备份只保存设置与统计，不打包素材；完整备份才包含素材。
