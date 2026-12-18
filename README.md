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
- 待机自动归位：一段时间没有互动后自动回到停靠位置，**归位方式二选一**——「贴屏幕边缘」自动走到当前显示器最近的边缘并沿边小范围活动，或「自选停靠区」回到指定位置附近小范围活动（把桌宠拖到目标位置后在桌宠页点「以桌宠当前位置为停靠区」保存，可清除重设）；等待时间可调（3–120 秒，默认 10 秒）
- 全屏应用时隐藏：前台其他应用全屏（游戏、视频、浏览器全屏等）时自动隐藏桌宠，退出全屏后立即恢复显示；普通最大化窗口不触发，手动隐藏时不会被自动显示
- 左键互动增强：点击时可能触发压扁拉伸 / 拉伸 / 弹性晃动等形变互动，也有概率触发已有动作与更换图片；静态形象没有动作时也会有形变反馈
- **互动粒子特效**：点击、随机动作、提醒等场景会冒出矢量粒子（爱心 / 星星 / 水滴 / 音符），支持总开关、按场景开关、数量倍率，并可为每一类导入自己的 PNG / JPG / BMP / GIF 图片替代内置形状
- **气泡与文案自定义**：点击气泡台词可编辑，弹出概率、显示时长可调；拖拽导入成功提示可开关并自定义文案；气泡总开关
- **自定义提醒列表**：可添加多条提醒（最多 20 条），支持间隔重复与每日定时，每条可单独设置开关、名称、气泡台词、风格（通用 / 喝水 / 久坐 / 开心，对应不同动作与粒子）、提示音与「测试」预览；**每日提醒可按星期生效**（每天 / 工作日 / 周末或单独勾选周一至周日），**间隔提醒可设「仅在工作时段内提醒」**（如 09:00–18:00，支持跨夜，时段外到点不触发并自动对齐到下一次时段开始）；默认内置并开启喝水提醒（45 分钟）与久坐提醒（60 分钟）；提供「护眼 20-20-20」「肩颈拉伸」「深呼吸」「起身走动」「午间休息」快捷预设（默认关闭，添加后可改）
- **稍后提醒与免打扰**：提醒触发后，托盘菜单顶部会临时出现「稍后提醒」，点击后按设定延迟（5 / 10 / 15 分钟）再次提醒一次；可设置免打扰时段（支持跨夜，如 23:00–08:00）与「全局静音提醒」，时段内到点只记日志，不弹气泡、不响提示音、不做动作、不补发
- **健康与专注统计**：本地 `stats.json` 记录每日专注轮数 / 分钟与喝水 / 起身 / 护眼 / 拉伸提醒完成次数，保留 30 天；番茄钟窗口显示今日目标进度、今日专注、近 7 天合计、连续专注天数与近 7 天柱状图，提醒页显示今日健康次数，支持一键清空与「记录统计」开关；**统计详情窗口**支持近 7 / 30 天切换、柱状图、各类提醒次数与占比，并可**导出 CSV（近 30 天，UTF-8 带 BOM）**；统计随备份导出 / 恢复
- **隐藏时托盘通知**：手动隐藏桌宠时，提醒与番茄钟完成改用托盘气泡 + 提示音提醒，点击气泡可恢复桌宠或打开番茄钟窗口；全屏自动隐藏期间静默跳过不打扰；可在提醒页关闭「隐藏时托盘气泡通知」
- **自定义提示音**：点击互动、定时提醒、番茄钟完成三个提示音位均可独立开关、调整音量（0–100%），支持导入 WAV / MP3、试听与恢复内置提示音；新增**总音量**（0–100%，与槽位音量相乘），同时控制动作自带音效（改用 MediaPlayer 播放）；动作自带音效仍优先播放（文件存 `custom\sounds\`，随备份迁移；Windows 内置系统提示音不受总音量控制）
- **番茄钟**：独立小窗口（不在设置窗口内），从托盘右键菜单或桌宠右键菜单点击「番茄钟…」打开；专注 / 休息倒计时，支持暂停、继续、跳过、重置；专注与休息时长可调；**长休息**（每 N 轮专注后进入更长的休息，2–8 轮、5–45 分钟可调，默认 4 轮 / 15 分钟）；「专注结束自动进入休息」可关，「休息结束自动开始下一轮专注」可选（默认关）；**每日专注目标**（默认 4 轮，显示目标进度条，达成当天在完成提示中提醒一次）；完成台词可改、提示音可开关；开启「专注时保持安静」后专注期间暂停漫游与空闲自动互动（仍可点击互动）；**专注期间的定时提醒**可选照常提醒 / 静默（只记日志） / 延迟到休息时合并提示一次
- 自动轮播形象：开启后每隔设定时间（5–120 秒，默认 20 秒）自动切换到下一个可用形象（拖动、悬停或互动时暂停，默认关闭）
- 深色 Fluent 设置窗口（800×640）：左侧导航（桌宠 / 外观 / 互动 / 提醒 / 素材 / 系统，关于固定在底部）；页面切换即时显示、无过渡动画；外观 → 显示提供「GPU 加速」开关（默认开启，关闭后强制 WPF 软件渲染，即时生效）；启动日志记录渲染模式与硬件 Tier（默认硬件合成，无可用 GPU 时提示软件回退）
  - 统一界面结构：每页 2–3 个区块，一张卡承载一组同类设置行（细分隔线），控件与卡片间距统一
  - 桌宠页：按「形象 / 行为与归位 / 自动表现与场景」分组——当前形象卡片（支持标签）；行为与归位卡片合并自由活动与漫游速度、待机自动归位（贴屏幕边缘 / 自选停靠区二选一，可保存当前位置或清除）与等待时间、记住上次位置与重置；自动表现与场景卡片合并空闲自动互动、自动轮播与间隔、贴边动作、轻量跟视、全屏应用时隐藏
  - 外观页：新增「主题」卡——界面主题（深色 / 浅色 / 跟随系统）与 6 个强调色色块；「显示」卡含显示大小与动画播放速度（慢速 / 标准 / 快速档位；这里的帧/秒表示逐帧动画播放速率，不影响 WPF 界面渲染刷新）与「GPU 加速」开关；粒子特效卡含总开关、数量倍率与 2×2 粒子类型格（预览、独立开关、自定义图片导入与恢复内置）
  - 互动页：按「气泡 / 提示音效 / 导入反馈」分组——点击气泡合并为一张卡（开关、台词、概率、时长）；提示音效卡标题右侧为「互动音效」总开关，三个音效位（点击 / 提醒 / 番茄钟）紧凑排列（开关、状态、音量、试听、WAV / MP3 导入与恢复默认）；拖拽导入成功提示与文案
  - 提醒页：顺序为「定时提醒 → 免打扰与通知 → 今日健康」——可折叠提醒列表（每日星期勾选 / 间隔工作时段）、五个快捷预设（护眼 / 肩颈拉伸 / 深呼吸 / 起身走动 / 午间休息）；免打扰时段、稍后提醒延迟、全局静音、隐藏时托盘气泡通知四行一卡；今日健康次数、记录统计开关、查看统计 / 导出 CSV / 清空统计
  - 素材页（原「自定义」）：顶部一行搜索框 + 清空 + 检查素材；「素材包 / 自定义形象 / 当前形象动作」三张卡；导入素材包或高级导入向导；导入单个 PNG / JPG / BMP / GIF 或「批量导入图片 / GIF…」多选一次导入多个；当前形象动作支持「批量导入动作…」（多选图片 / GIF）与「从文件夹导入动作…」，每个动作行带首帧缩略图、启用 / 停用开关、出现权重（较少 / 普通 / 常驻）与导出 / 打开文件夹 / 删除；自定义形象与自定义动作可导出为 .zip 素材包；检查素材扫描缺帧 / 缺音效 / 损坏目录与缓存并可清理；支持拖拽多个 `.zip` 或图片 / GIF 批量导入；每个素材包、形象和动作都支持「打开文件夹」定位资源
  - 系统页：按「启动与托盘 / 全局快捷键 / 数据与维护」分组——开机自启、启动时自动检查更新与托盘说明；5 个快捷键动作（录制框、开关、清除）；配置路径与打开文件夹、完整备份 / 恢复 / 轻量备份导出、自动备份（开关、保留份数、状态摘要、立即备份 / 恢复自动备份 / 打开备份文件夹）、日志路径与「导出诊断包…」/ 打开日志文件夹
  - 关于页：版本信息、「检查更新」「查看更新日志」、简短简介与项目链接（GitHub 仓库 / 使用说明 / 提建议 / 反馈问题）
- **锁定与快捷控制**：托盘菜单可勾选「锁定桌宠（鼠标穿透）」，锁定后鼠标操作直接穿过桌宠、右键菜单失效，只能从托盘菜单或全局快捷键解除（不持久化，重启自动解除）；可记住上次窗口位置并在下次启动恢复（若记录的屏幕已断开则回到右下角）；5 个全局快捷键（显示 / 隐藏、切换形象、番茄钟开始 / 暂停、提醒静音、锁定 / 解锁）可录制并单独开关
- **轻量跟视与贴边动作**：光标靠近桌宠时身体朝光标方向轻微倾斜（≤4°，不依赖额外素材，可开关）；素材包可通过 `"edgeReaction"` 指定贴边动作（内置奶蛙为抱膝坐），桌宠贴边停留时播放，可开关
- 番茄钟独立小窗口（不在设置内）：从托盘或桌宠右键菜单「番茄钟…」打开，包含倒计时、本轮长休息进度、开始 / 暂停 / 跳过 / 重置、专注 / 休息 / 长休息时长、自动开始选项、专注期间提醒模式、每日目标与进度、完成台词、提示音与专注安静开关，以及「查看详情…」统计入口
- **自动备份与诊断**：`backups\` 每天自动保存一份仅含设置与统计的轻量备份（默认保留 5 份，3–20 可调）；可随时立即备份、从自动备份恢复；系统页「导出设置（轻量）…」只导出设置与统计；「导出诊断包…」打包最近 3 个日志、脱敏设置、统计摘要与版本 / 系统 / 渲染信息
- **主题与强调色**：外观页可选深色 / 浅色 / 跟随系统（随 Windows 应用模式自动切换），6 个强调色预设（天空蓝 / 罗兰紫 / 樱花粉 / 暖橙 / 薄荷绿 / 青碧）；设置页、番茄钟、统计窗口、桌宠气泡与右键菜单、托盘菜单均同步适配
- **启动时自动检查更新**：系统页可开启（默认关闭），启动约 10 秒后静默检查更新，发现新版本且未提示过该版本时用托盘气泡提示一次，点击气泡打开 Release 页面
- 拖拽导入：把 `.zip` 素材包或图片 / GIF 直接拖到「素材」页或桌宠身上即可导入
- 右键桌宠弹出深色快捷菜单：切换形象缩略图（带标签）、互动一下、番茄钟…（运行时显示阶段与剩余时间）、隐藏桌宠、快捷开关（自由活动 / 开机自启）、打开设置…（F1）、退出（危险色）；隐藏后可通过托盘右键菜单「显示 / 隐藏桌宠」再次显示
- 设置入口：右键桌宠 → 打开设置、托盘菜单、设置页（F1 仅在桌宠窗口聚焦时生效）；单击与连点只触发互动反应
- 系统托盘常驻：双击托盘图标打开设置；右键菜单（顶部状态栏、稍后提醒、显示 / 隐藏桌宠、互动一下、打开设置…、番茄钟子菜单、切换形象子菜单、自由活动、静音提醒、开机自启、锁定桌宠（鼠标穿透）、退出）；桌宠右键菜单也提供「隐藏桌宠」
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
      "edgeReaction": "my-pet.sit",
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
- `"edgeReaction"`（可选）：该形象贴近屏幕边缘停留时播放的点击动作 ID；`"badge"`（可选）：展示在形象卡片与切换菜单中的标签文字。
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
│   │   └── AppPaths.cs             # 运行数据目录集中定义（配置、统计、素材包、自定义素材、粒子图片、提示音、自动备份、内置资源、缓存）
│   ├── Models/                     # AppSettings、SoundSettings、HotkeySettings、StatsModels、PomodoroSettings、ReminderDefinition、PetDefinition、SpriteFrame、ReactionDefinition、PetPackManifest 等
│   ├── Services/
│   │   ├── System/                 # SettingsService、AutoStartService、SingleInstanceService、ShellService、FileDialogService、UpdateService、LogService、BackupService、AutoBackupService、DiagnosticService、SelfTestService、FullscreenWatcherService、HotkeyService
│   │   ├── Assets/                 # PackService（zip 导入）、CustomAssetService（图片 / GIF 导入）、ParticleAssetService（自定义粒子图片）、SoundAssetService（自定义提示音）、AssetExportService（导出素材包）、AssetCheckService（检查与清理）
│   │   ├── Pets/                   # SpriteLibrary、BuiltInAssetService、PetLibraryManager、WanderService、SoundService、ScreenGeometry、ReminderService、PomodoroService（番茄钟）、StatsService（统计）
│   │   └── UI/                     # TrayIconService、DarkMenuRenderer（深 / 浅色菜单渲染）、ThemeService（主题与强调色）、ParticleSystem（粒子运动）
│   ├── ViewModels/                 # SettingsViewModel、PetViewModel、ReminderOptionViewModel、PomodoroViewModel、StatsViewModel、ParticleOptionViewModel、SoundSlotViewModel、HotkeyOptionViewModel、PetOptionViewModel、ReactionOptionViewModel、AccentOptionViewModel、PackOptionViewModel、AssetGroupViewModels
│   └── Views/                      # PetWindow、SettingsWindow、PomodoroWindow、StatsWindow、AdvancedImportWindow、Pages/*、Controls/ParticleLayer（粒子矢量绘制）
├── THIRD_PARTY_NOTICES.md          # 第三方素材与许可说明
├── LICENSE                         # GPL-3.0（仅覆盖程序代码）
└── README.md
```

### 数据目录与资源定位

所有运行数据集中在 `%APPDATA%\DesktopPet\`（集中定义于 `src/Core/AppPaths.cs`）：

```
%APPDATA%\DesktopPet\
├── settings.json                   # 程序设置
├── stats.json                      # 专注与健康提醒统计（保留最近 30 天）
├── packs\<素材包id>\               # 导入的素材包（manifest.json + 素材目录）
├── custom\pets\<id>\               # 单独导入的自定义形象
├── custom\reactions\<id>\          # 单独导入的自定义动作
├── custom\particles\<kind>.png     # 用户导入的自定义粒子图片（heart / sparkle / droplet / note）
├── custom\sounds\<slot>.wav|mp3    # 自定义提示音（click / reminder / pomodoro）
├── backups\auto-yyyyMMdd.zip       # 每日自动备份（仅设置与统计，保留最近 N 份）
├── builtin\                        # 内置形象资源（首次启动自动释放）
├── logs\                           # 运行日志（按天、2 MB 滚动、保留 14 天）
└── cache\                          # 缓存文件
```

界面「素材」页中，每个素材包、自定义形象和点击动作都提供「打开文件夹」按钮，点击即可在资源管理器中定位到对应资源目录（程序效果类动作会定位到当前形象所在目录）。

## 使用

- **拖动**：按住鼠标左键在桌宠上拖动，拖动时会晃动；松手落地回弹，松手后不会立刻跑开
- **点击**：轻点桌宠播放随机反应（爱心 / 星星粒子随之冒出），连续点击会连续切换反应（不会误开设置）
- **滚轮**：光标悬停在桌宠上滚动滚轮调整大小
- **右键 → 互动一下**：快捷触发一次随机反应
- **自动轮播**：设置 → 桌宠 → 「自动轮播形象」，开启后按设定间隔（5–120 秒）切换形象
- **提醒**：设置 → 提醒 → 添加/编辑提醒（间隔或每日定时、台词、风格、提示音、测试）；默认已开启喝水提醒（45 分钟）与久坐提醒（60 分钟）
- **番茄钟**：托盘右键菜单或桌宠右键菜单 → 「番茄钟…」打开独立窗口，可开始专注、暂停、跳过与重置；可设置长休息（每 N 轮）、自动开始选项、每日目标、专注期间提醒模式（照常 / 静默 / 延迟到休息）；窗口底部显示目标进度、今日专注与近 7 天统计，「查看详情…」打开统计窗口
- **稍后提醒与免打扰**：设置 → 提醒 → 免打扰时段 / 稍后提醒延迟 / 全局静音提醒；提醒弹出后可从托盘菜单顶部点击「稍后提醒」
- **提醒排程**：编辑提醒时，每日类型可选生效星期（每天 / 工作日 / 周末或逐日勾选）；间隔类型可勾选「仅在工作时段内提醒」并设置起止时间（支持跨夜）
- **统计与导出**：番茄钟窗口「查看详情…」或提醒页「查看统计…」打开统计窗口，切换近 7 / 30 天、查看各类提醒占比，点「导出 CSV（近 30 天）…」导出表格
- **自动备份与诊断**：系统 → 数据与维护，可「立即备份」「恢复自动备份…」；「导出设置（轻量）…」只含设置与统计；「导出诊断包…」用于反馈问题时附上日志与脱敏信息
- **主题与强调色**：外观 → 主题，切换深色 / 浅色 / 跟随系统并选择强调色，即时生效
- **自定义提示音**：设置 → 互动 → 提示音效，可试听、导入 WAV / MP3、调整音量与开关；动作自带 WAV 仍优先
- **全局快捷键与锁定**：设置 → 系统 → 全局快捷键，点击输入框后按下组合键录制并打开开关；托盘菜单勾选「锁定桌宠（鼠标穿透）」，锁定后从托盘或快捷键解除
- **素材管理**：设置 → 素材 → 搜索框按名称 / 分组 / ID 过滤，分组标题可折叠；自定义形象 / 动作可「导出」为 .zip；「导入形象」旁可「批量导入图片 / GIF…」多选一次导入多个；动作区可「批量导入动作…」或「从文件夹导入动作…」，每行动作可启停、设置出现权重（较少 / 普通 / 常驻）并显示首帧缩略图；「检查素材…」扫描缺帧、缺音效、损坏目录与缓存并可一键清理
- **隐藏时提醒**：手动隐藏桌宠后，提醒与番茄钟完成通过托盘气泡 + 提示音提醒，点击气泡可恢复桌宠或打开番茄钟；全屏自动隐藏期间不打扰
- **旧配置迁移**：从旧版本升级时，原来的喝水 / 久坐间隔与开关自动迁移为提醒列表并默认开启，新增统计 / 音效 / 快捷键 / 排程 / 主题等设置自动补齐默认值（Schema v4）
- **粒子自定义**：设置 → 外观 → 互动粒子特效，可分别开关各类粒子、调整数量，并为任意一类导入自己的图片（PNG / JPG / BMP / GIF 首帧，纯色背景自动抠除）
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

> 打包前先清理旧版本产物，`dist` 只保留当前版本的便携包与安装包（示例素材包 `DesktopPet-PetPack-1.2.0.zip` 除外）；`dist/publish` 仅作临时目录，上传发布后删除。

```powershell
# 清理 dist 旧版本产品
Remove-Item dist\DesktopPet-Portable-*.zip, dist\DesktopPet-Setup-*.exe -Force -ErrorAction SilentlyContinue
Remove-Item dist\publish -Recurse -Force -ErrorAction SilentlyContinue
# 清理 bin 残留（如改名前的旧 exe / 旧 win-x64 目录）并确认只剩当前 exe
Remove-Item bin\Release\net10.0-windows\win-x64 -Recurse -Force -ErrorAction SilentlyContinue
Get-ChildItem bin\Release\net10.0-windows -Filter *.exe
```

发布自包含单文件 exe（程序包含内置 dot 画风奶蛙素材）：

```powershell
dotnet restore DesktopPet.csproj -r win-x64
dotnet publish DesktopPet.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -p:DebugType=none -p:DebugSymbols=false `
  -o dist/publish
```

- 便携版：`dist/publish/DesktopPet.exe` 压缩为 `dist/DesktopPet-Portable-1.13.0-win-x64.zip`
- 安装包（需安装 Inno Setup 6）：

```powershell
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" installer\DesktopPet.iss
```

生成 `dist/DesktopPet-Setup-1.13.0.exe`：为所有用户安装到 `C:\Program Files\DesktopPet`，创建开始菜单快捷方式，可选桌面快捷方式与开机自启，带卸载项。

- 素材包（另行分发，**不在本仓库内**）：`dist/DesktopPet-PetPack-1.2.0.zip`（仅包含额外形象素材，不含已内置的奶蛙）。

### 检查更新原理

「检查更新」请求 `https://api.github.com/repos/tykx1373/DesktopPet/releases/latest`，读取 `tag_name` 并去掉 `v` 前缀后与当前程序集版本比较；若有更新则弹出提示并可打开对应 Release 页面。发布新版本时请同步更新 `DesktopPet.csproj` 的 `<Version>`、`installer/DesktopPet.iss` 的 `MyAppVersion` 与本文件。

## 素材与许可

- 程序内置 dot 画风奶蛙示例形象、动作帧与音频（`assets/builtin/`），其版权归各自权利人及原作者所有，仅供个人非商业使用；其余导入素材的版权归各自权利人所有。
- **程序代码**采用 GPL-3.0 许可证，详见 [LICENSE](LICENSE)；该许可仅覆盖代码，不覆盖任何角色素材与音频。
- 许可与来源说明见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)，更新内容见 [CHANGELOG.md](CHANGELOG.md)。

## 致谢

- 本项目的桌宠交互与呈现思路借鉴了 [yugh6/Naiwa](https://github.com/yugh6/Naiwa.git)，感谢原作者的开源分享。
