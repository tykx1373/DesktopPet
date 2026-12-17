# 桌面宠物（DesktopPet）

[![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![WPF](https://img.shields.io/badge/WPF-Windows-512BD4)](https://github.com/dotnet/wpf)
[![License](https://img.shields.io/badge/License-GPL%203.0-blue.svg)](LICENSE)

基于 C# / .NET 10 / WPF 的 2D 桌面宠物程序，使用 WPF-UI 提供 Fluent 深色界面，使用 CommunityToolkit.Mvvm 实现 MVVM。

> 项目地址：[tykx1373/DesktopPet](https://github.com/tykx1373/DesktopPet)

[GitHub 仓库](https://github.com/tykx1373/DesktopPet) · [提建议 / 反馈问题](https://github.com/tykx1373/DesktopPet/issues/new/choose) · [更新日志](CHANGELOG.md) · [第三方素材与许可说明](THIRD_PARTY_NOTICES.md)

> **素材声明**：本仓库与程序内置 dot 画风奶蛙示例形象素材（位于 `assets/builtin/`）；其余角色素材不内置，需通过素材包（`.zip`）或「自定义」功能由用户自行导入。所有素材的版权归各自权利人及原作者所有，仅供个人非商业使用，请勿商用或二次分发。

## 功能

- **开箱即用**：内置 dot 画风奶蛙 2 套形象——合并后的「奶蛙」（基础立绘采用悠闲站立，抱臂、招手等作为点击动作保留）与带「含音效」标签的「奶蛙·原版」（眼神 / 眨眼、长序列大笑与笑声），无需导入素材包即可使用；素材包可通过 `badge` 字段给形象加区分标签
- **素材包导入**：可在「设置 → 自定义 → 导入素材包（.zip）」导入额外形象素材；素材包保存在 `%APPDATA%\DesktopPet\packs`，可在页面中查看和删除
- 支持素材包内的丰富能力：
  - 多套可切换形象（帧动画 / 静态图）
  - 点击互动反应（静态图、帧动画、长序列动画、程序效果如蹦跳 / 摇头晃脑）
  - 眼神注视与自然眨眼
  - 互动音效（WAV）与序列结束后保持最后帧（如躺姿停留）
  - 「打开文件夹」：素材包、自定义形象与所有点击动作均可一键打开对应资源所在文件夹，方便查找原图、帧序列与音效文件
- 透明无边框、始终置顶的桌宠窗口，透明区域点击穿透到桌面
- 左键按住拖动移动，跟随光标不跳位，拖动时轻微晃动；松手后会在原地停留一段时间再继续活动
- 悬停在桌宠上滚动鼠标滚轮可调整大小（100–400，每次 10px）
- 自由活动：自己在桌面上随机走动、停下休息（可开关、可调速度）；光标悬停在桌宠上会暂时停住，方便点击或拖动
- 空闲自动互动：长时间没有操作时偶尔自己做一个小动作（可开关）
- 待机自动贴边：一段时间没有互动后自动走到当前显示器最近的边缘并停留，沿边缘小范围活动，避免遮挡内容；等待时间可调（3–120 秒，默认 10 秒）
- 全屏应用时隐藏：前台其他应用全屏（游戏、视频、浏览器全屏等）时自动隐藏桌宠，退出全屏后立即恢复显示；普通最大化窗口不触发，手动隐藏时不会被自动显示
- 左键互动增强：点击时可能触发压扁拉伸 / 拉伸 / 弹性晃动等形变互动，也有概率触发已有动作与更换图片；静态形象没有动作时也会有形变反馈
- **互动粒子特效**：点击、随机动作、提醒等场景会冒出矢量粒子（爱心 / 星星 / 水滴 / 音符），支持总开关、按场景开关、数量倍率，并可为每一类导入自己的 PNG / JPG / BMP / GIF 图片替代内置形状
- **气泡与文案自定义**：点击气泡台词可编辑，弹出概率、显示时长可调；拖拽导入成功提示可开关并自定义文案；气泡总开关
- **自定义提醒列表**：可添加多条提醒（最多 20 条），支持间隔重复与每日定时，每条可单独设置开关、名称、气泡台词、风格（通用 / 喝水 / 久坐 / 开心，对应不同动作与粒子）、提示音与「测试」预览；默认内置并开启喝水提醒（45 分钟）与久坐提醒（60 分钟），可随时关闭或修改间隔
- **番茄钟**：独立小窗口（不在设置窗口内），从托盘右键菜单或桌宠右键菜单点击「番茄钟…」打开；专注 / 休息倒计时，支持暂停、继续、跳过、重置；专注与休息时长可调，专注结束自动进入休息并提醒，休息结束提示后回到待机；完成台词可改、提示音可开关；开启「专注时保持安静」后专注期间暂停漫游与空闲自动互动（仍可点击互动）
- 自动轮播形象：开启后每隔设定时间（5–120 秒，默认 20 秒）自动切换到下一个可用形象（拖动、悬停或互动时暂停，默认关闭）
- 深色 Fluent 设置窗口（800×640）：左侧导航（桌宠 / 外观 / 互动 / 提醒 / 素材 / 系统，关于固定在底部）
  - 桌宠页：按「形象 / 行为 / 自动表现 / 场景」分组——当前形象卡片（支持标签）、自由活动与漫游速度、待机自动贴边与等待时间、自动轮播与间隔、空闲自动互动、互动音效、全屏应用时隐藏
  - 外观页：显示大小与帧率滑块 + 快捷预设；互动粒子特效总开关、数量倍率，四类粒子以两列卡片呈现（预览、独立开关、自定义图片导入与恢复内置）
  - 互动页：点击气泡（开关、台词、概率、时长）、拖拽导入成功提示（开关与文案）
  - 提醒页：可折叠的定时提醒列表（增删改、开关、测试；默认开启喝水 / 久坐健康提醒）
  - 素材页（原「自定义」）：导入 / 删除素材包；导入单个 PNG / JPG / BMP / GIF 作为自定义形象或点击动作；**高级导入向导**（帧文件夹 / 图片 / GIF、眨眼帧、长序列动作、WAV 音效、保持最后一帧，自动生成素材包并可导出 zip）；支持拖拽 `.zip` 或图片 / GIF 导入；管理并删除任意动作（素材包动作可通过「恢复默认动作」找回）；每个素材包、形象和动作都支持「打开文件夹」定位资源；导入同 ID 素材包会提示版本检查
  - 系统页：开机自启、托盘说明、配置文件路径与「打开配置文件夹」、备份与迁移（导出 / 恢复设置与素材，含自定义粒子图片）、运行日志路径与「打开日志文件夹」
  - 关于页：版本信息、「检查更新」「查看更新日志」、简短简介与项目链接（GitHub 仓库 / 使用说明 / 提建议 / 反馈问题）
- 番茄钟独立小窗口（不在设置内）：从托盘或桌宠右键菜单「番茄钟…」打开，包含倒计时、开始 / 暂停 / 跳过 / 重置、专注与休息时长、完成台词、提示音与专注安静开关
- 拖拽导入：把 `.zip` 素材包或图片 / GIF 直接拖到「素材」页或桌宠身上即可导入
- 右键桌宠弹出深色快捷菜单：切换形象缩略图（带标签）、互动一下、番茄钟…（运行时显示阶段与剩余时间）、隐藏桌宠、快捷开关（自由活动 / 开机自启）、打开设置…（F1）、退出（危险色）；隐藏后可通过托盘右键菜单「显示 / 隐藏桌宠」再次显示
- 设置入口：右键桌宠 → 打开设置、托盘菜单、设置页（F1 仅在桌宠窗口聚焦时生效）；单击与连点只触发互动反应
- 系统托盘常驻：双击托盘图标打开设置；右键菜单（顶部状态栏、显示 / 隐藏桌宠、互动一下、打开设置…、番茄钟子菜单、切换形象子菜单、自由活动、开机自启、退出）；桌宠右键菜单也提供「隐藏桌宠」
- 单实例运行：重复启动不会多开，而是唤醒已有实例并打开设置窗口
- 不出现在 Win+Tab 任务视图与 Alt+Tab 切换列表中
- 开机自启：写入 / 移除当前用户 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 启动项
- 检查更新：读取 GitHub Releases 最新版本并与当前版本比较
- 运行日志：按天写入 `%APPDATA%\DesktopPet\logs`，记录启动、资源加载、导入操作、检查更新与未处理异常（含堆栈），超过 2 MB 自动滚动、保留 14 天、用户名脱敏；反馈 Bug 时可附带日志
- 配置保存到 `%APPDATA%\DesktopPet\settings.json`（滑块调整时合并写入，避免拖动卡顿）

## 内置形象与导入素材包

程序内置 dot 画风奶蛙形象：合并后的「奶蛙」（基础立绘采用悠闲站立，抱臂、招手作为点击动作）与带「含音效」标签的「奶蛙·原版」，首次启动即可直接使用，无需导入素材包；内置资源会释放到 `%APPDATA%\DesktopPet\builtin`，可在「素材」页定位对应文件夹。

如需更多角色素材：

1. 获取素材包压缩包（例如 `DesktopPet-PetPack-1.2.0.zip`，**不随本仓库分发**）。
2. 启动程序，打开「设置 → 自定义」。
3. 点击「导入素材包（.zip）…」选择压缩包；导入成功后到「桌宠」页即可切换形象（已内置的形象不会重复显示）。

也可以在「自定义」页直接导入单张 PNG / JPG / GIF 作为自己的形象或点击动作（透明底图片保留透明，纯色背景会自动抠除）。

### 素材包格式（`manifest.json` + 资源目录）

压缩包根目录需包含 `manifest.json`（`format` 必须为 `1`），例如：

```json
{
  "format": 1,
  "id": "my-pet-pack",
  "name": "我的素材包",
  "version": "1.0.0",
  "author": "作者名",
  "description": "素材包说明",
  "pets": [
    {
      "id": "my-pet",
      "name": "我的形象",
      "group": "自定义",
      "framesDir": "pets/my-pet",
      "lookDir": null,
      "blinkLowDir": null,
      "blinkHighDir": null,
      "blinkFps": 30,
      "reactions": [
        { "id": "my-pet.wave", "name": "挥手", "effect": "Pop", "duration": 1.5, "framesDir": "reactions/wave" },
        { "id": "my-pet.hop", "name": "蹦跳", "effect": "HopBig", "duration": 1.2 }
      ]
    }
  ]
}
```

- 帧文件统一命名为 `000.png`、`001.png`…（3 位数字递增，PNG 透明底），`framesDir` / `lookDir` / `blinkLowDir` / `blinkHighDir` / `sequenceDir` 为相对压缩包根目录的路径。
- `effect` 可选：`Pop`、`Hop`、`HopBig`、`Wobble`、`None`。
- 长序列 / 动图可用 `"sequenceDir"` + `"sequenceFrames"` + `"sequenceFps"` 按需懒加载；`"sound"` 指向包内 `.wav` 文件（可选）；`"holdLastFrame": true` 表示序列结束后保持最后一帧。
- 素材包会解压到 `%APPDATA%\DesktopPet\packs\<id>`；导入时会校验路径安全、格式与大小（≤600 MB）。

## 项目结构

```
├── App.xaml / App.xaml.cs          # 应用入口与服务组装
├── DesktopPet.csproj              # .NET 10 WPF 项目
├── DesktopPet.slnx
├── app.manifest                    # PerMonitorV2 DPI 感知
├── CHANGELOG.md                    # 开发日志 / 更新记录
├── assets/
│   ├── app.ico                     # 通用宠物爪印图标（暖橙渐变 + 星光，不绑定特定角色）
│   └── builtin/                    # 内置 dot 画风奶蛙素材（manifest.json + pets / reactions / audio）
│       ├── manifest.json
│       ├── files.txt               # 内置资源释放清单
│       ├── pets/                   # 捧橘 / 抱臂 / 招手 / 原版（look / blink）
│       ├── reactions/              # 点击动作帧与长序列大笑
│       └── audio/                  # 互动音效
├── installer/
│   └── DesktopPet.iss             # Inno Setup 安装脚本
├── src/
│   ├── Core/
│   │   └── AppPaths.cs             # 运行数据目录集中定义（配置、素材包、自定义素材、粒子图片、内置资源、缓存）
│   ├── Models/                     # AppSettings、PomodoroSettings、ReminderDefinition、PetDefinition、SpriteFrame、ReactionDefinition、PetPackManifest 等
│   ├── Services/
│   │   ├── System/                 # SettingsService、AutoStartService、SingleInstanceService、ShellService、FileDialogService、UpdateService、LogService、BackupService、FullscreenWatcherService
│   │   ├── Assets/                 # PackService（zip 导入）、CustomAssetService（图片 / GIF 导入）、ParticleAssetService（自定义粒子图片）
│   │   ├── Pets/                   # SpriteLibrary、BuiltInAssetService、PetLibraryManager、WanderService、SoundService、ScreenGeometry、ReminderService、PomodoroService（番茄钟）
│   │   └── UI/                     # TrayIconService、DarkMenuRenderer、ParticleSystem（粒子运动）
│   ├── ViewModels/                 # SettingsViewModel、PetViewModel、ReminderOptionViewModel、PomodoroViewModel、ParticleOptionViewModel、PetOptionViewModel、ReactionOptionViewModel、PackOptionViewModel
│   └── Views/                      # PetWindow、SettingsWindow、PomodoroWindow、Pages/*、Controls/ParticleLayer（粒子矢量绘制）
├── THIRD_PARTY_NOTICES.md          # 第三方素材与许可说明
├── LICENSE                         # GPL-3.0（仅覆盖程序代码）
└── README.md
```

### 数据目录与资源定位

所有运行数据集中在 `%APPDATA%\DesktopPet\`（集中定义于 `src/Core/AppPaths.cs`）：

```
%APPDATA%\DesktopPet\
├── settings.json                   # 程序设置
├── packs\<素材包id>\               # 导入的素材包（manifest.json + 素材目录）
├── custom\pets\<id>\               # 单独导入的自定义形象
├── custom\reactions\<id>\          # 单独导入的自定义动作
├── custom\particles\<kind>.png     # 用户导入的自定义粒子图片（heart / sparkle / droplet / note）
├── builtin\                        # 内置形象资源（首次启动自动释放）
├── logs\                           # 运行日志（按天、2 MB 滚动、保留 14 天）
└── cache\                          # 缓存文件
```

界面「自定义」页中，每个素材包、自定义形象和点击动作都提供「打开文件夹」按钮，点击即可在资源管理器中定位到对应资源目录（程序效果类动作会定位到当前形象所在目录）。

## 使用

- **拖动**：按住鼠标左键在桌宠上拖动，拖动时会晃动；松手落地回弹，松手后不会立刻跑开
- **点击**：轻点桌宠播放随机反应（爱心 / 星星粒子随之冒出），连续点击会连续切换反应（不会误开设置）
- **滚轮**：光标悬停在桌宠上滚动滚轮调整大小
- **右键 → 互动一下**：快捷触发一次随机反应
- **自动轮播**：设置 → 桌宠 → 「自动轮播形象」，开启后按设定间隔（5–120 秒）切换形象
- **提醒**：设置 → 提醒 → 添加/编辑提醒（间隔或每日定时、台词、风格、提示音、测试）；默认已开启喝水提醒（45 分钟）与久坐提醒（60 分钟）
- **番茄钟**：托盘右键菜单或桌宠右键菜单 → 「番茄钟…」打开独立窗口，可开始专注、暂停、跳过与重置
- **旧配置迁移**：从旧版本升级时，原来的喝水 / 久坐间隔自动迁移并开启默认健康提醒（可在提醒列表关闭）；更早的配置与备份恢复均自动兼容
- **粒子自定义**：设置 → 外观 → 互动粒子特效，可分别开关各类粒子、调整数量，并为任意一类导入自己的图片（PNG / JPG / BMP / GIF 首帧，纯色背景自动抠除）
- **旧配置迁移**：从旧版本升级时，原来的喝水 / 久坐提醒开关与间隔会自动迁移为提醒列表中的两条提醒
- **打开设置**：右键桌宠 → 「打开设置」，或使用托盘菜单
- **托盘**：程序常驻系统托盘，关闭设置窗口只会隐藏，不会退出
- **检查更新 / 更新日志**：设置 → 关于 → 「检查更新」「查看更新日志」
- 设置改动即时生效并自动保存

## 反馈与建议

- 使用建议、功能需求、Bug 反馈：欢迎到 [GitHub Issues](https://github.com/tykx1373/DesktopPet/issues/new/choose) 按模板分类提交（Bug 反馈 / 功能建议 / 使用咨询）；Bug 反馈建议附上「设置 → 系统 → 打开日志文件夹」里的最近日志。
- 版权 / 素材问题或下架请求：同样可通过 GitHub Issues 联系，我们会在核实后尽快处理。
- 仓库已配置中文标签分类（如 `bug`、`enhancement`、`question`、`needs-info`、`confirmed`、`assets` 等），方便跟踪处理进度。
- 程序内「设置 → 关于」提供了检查更新、查看更新日志、GitHub 仓库与提建议 / 反馈问题按钮。
- 仓库地址：<https://github.com/tykx1373/DesktopPet>

## 开发与构建

需要 .NET 10 SDK（Windows Desktop）。

```powershell
dotnet build DesktopPet.csproj
```

依赖 NuGet 包：

- `WPF-UI` 4.3.0
- `CommunityToolkit.Mvvm` 8.4.2

如果默认 NuGet 源不可用，可指定镜像源还原：

```powershell
dotnet restore DesktopPet.csproj --source https://repo.huaweicloud.com/repository/nuget/v3/index.json
```

> 项目在 `DesktopPet.csproj` 中设置了 `<NuGetAudit>false</NuGetAudit>`：当前网络无法访问 `api.nuget.org` 的漏洞库数据源，镜像也不提供该资源，关闭还原期漏洞审计以避免 NU1900 警告。在能访问 nuget.org 的环境可删除该项，并用 `dotnet list package` 的 vulnerable 选项做安全审计。

## 发布与打包

发布自包含单文件 exe（程序包含内置 dot 画风奶蛙素材）：

```powershell
dotnet restore DesktopPet.csproj -r win-x64
dotnet publish DesktopPet.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -p:DebugType=none -p:DebugSymbols=false `
  -o dist/publish
```

- 便携版：`dist/publish/DesktopPet.exe` 压缩为 `dist/DesktopPet-Portable-1.11.0-win-x64.zip`
- 安装包（需安装 Inno Setup 6）：

```powershell
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" installer\DesktopPet.iss
```

生成 `dist/DesktopPet-Setup-1.11.0.exe`：为所有用户安装到 `C:\Program Files\DesktopPet`，创建开始菜单快捷方式，可选桌面快捷方式与开机自启，带卸载项。

- 素材包（另行分发，**不在本仓库内**）：`dist/DesktopPet-PetPack-1.2.0.zip`（仅包含额外形象素材，不含已内置的奶蛙）。

### 检查更新原理

「检查更新」请求 `https://api.github.com/repos/tykx1373/DesktopPet/releases/latest`，读取 `tag_name` 并去掉 `v` 前缀后与当前程序集版本比较；若有更新则弹出提示并可打开对应 Release 页面。发布新版本时请同步更新 `DesktopPet.csproj` 的 `<Version>`、`installer/DesktopPet.iss` 的 `MyAppVersion` 与本文件。

## 素材与许可

- 程序内置 dot 画风奶蛙示例形象、动作帧与音频（`assets/builtin/`），其版权归各自权利人及原作者所有，仅供个人非商业使用；其余导入素材的版权归各自权利人所有。
- **程序代码**采用 GPL-3.0 许可证，详见 [LICENSE](LICENSE)；该许可仅覆盖代码，不覆盖任何角色素材与音频。
- 许可与来源说明见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)，更新内容见 [CHANGELOG.md](CHANGELOG.md)。

## 致谢

- 本项目的桌宠交互与呈现思路借鉴了 [yugh6/Naiwa](https://github.com/yugh6/Naiwa.git)，感谢原作者的开源分享。
