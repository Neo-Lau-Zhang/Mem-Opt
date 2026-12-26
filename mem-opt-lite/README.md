# MemOpt Lite

> 极简内存优化：只做三件事 —— **立即优化、自动优化、开机管理员自启**。

MemOpt Lite 是完整版 [MemOpt](../mem-opt/) 的精简分支，新开在独立的 `mem-opt-lite` 文件夹中，可以和完整版同时安装、同时运行（计划任务、快捷方式、配置文件名均独立）。

![MemOpt Lite 主界面](preview-lite.png)

English 界面（自动切换为重新排版的 580 宽体布局）：

![MemOpt Lite English 主界面](preview-lite-en.png)

节日彩蛋（v1.0.2；中秋节主题、English 国庆节彩蛋与共用设置窗口）：

![Lite 中秋节彩蛋](preview-lite-midautumn.png)

![Lite English 国庆节彩蛋](preview-lite-nationalday-en.png)

![Lite 节日彩蛋设置](preview-lite-festival-settings.png)

安装时先选择语言，再进入安装界面：

![选择安装语言](preview-language.png)

主界面新增“赞助me!”与“鸣谢榜单”按钮；鸣谢榜单显示爱发电公开名单并与同目录 `鸣谢名单.txt` 合并去重：

![Lite 鸣谢榜单（本地名单示例）](preview-thanks.png)

![Lite 鸣谢榜单 English](preview-thanks-en.png)

## 保留的功能

- **立即优化**：一键回收当前所有进程的工作集（`EmptyWorkingSet`，失败时回退 `SetProcessWorkingSetSize`）。
- **自动优化**：每秒钟检查一次内存占用；达到阈值（50%–99%，默认 80%）且距离上次优化超过最短间隔（1–240 分钟，默认 15 分钟）时自动执行。
- **开机自启（管理员权限）**：通过 Windows 计划任务 `MemOptLite`，登录后延迟 8 秒以最高权限后台静默启动（`--minimized`），不弹 UAC。
- **系统托盘常驻**：关闭窗口即隐藏到托盘，托盘菜单可打开主界面、立即优化、开关自动优化、退出。
- **界面语言即时切换**：主界面右上角“语言 / Language”下拉框可在简体中文与 English 之间切换，立即刷新主窗口、托盘菜单、鸣谢弹窗、状态文字与提示气泡。中文沿用原来的 460 宽紧凑布局；英文使用重新排版的 580 宽加宽布局（鸣谢弹窗 460 → 600），卡片、标签、输入框、进度条刻度与底部按钮一并重排，避免英文文案溢出或重叠。所选语言保存在配置文件的 `Language` 项（`zh-CN` / `en-US`，旧配置缺省为 `zh-CN`）。
- **赞助与鸣谢榜单**：主界面“赞助me!”按钮打开作者爱发电主页 `https://www.afdian.com/a/Neo_L_Z`；“鸣谢榜单”按钮打开独立弹窗，显示爱发电公开赞助者昵称，并合并 exe 同目录的 `鸣谢名单.txt`（每行一个昵称，`#` 注释，空行忽略，按不区分大小写去重）。弹窗支持“打开爱发电主页”“刷新”“关闭”；网络失败或公开名单为空时给出清晰说明。
- **节日彩蛋（v1.0.2 新增）**：完整版与 Lite 版同时新增按本机本地日期自动切换的节日主题与彩蛋，Lite 采用降级动效与静态资源优先策略；详见下文“节日彩蛋”。

## 节日彩蛋

Lite 版与完整版共用 `FestivalCore.cs` / `FestivalUi.cs` 的日期判定与安全逻辑。UI 中的“节日彩蛋…”按钮、标题区节日徽章入口与托盘菜单项已隐藏；节日期间标题区不再显示节日徽章，也不提供设置入口。中英文界面均支持；所有效果只作用于显示层，不修改系统设置、不伪造系统告警、不影响内存优化真实数值。

- **圣诞节**（12/24–12/26）：红绿主题、圣诞图标与静态雪花徽章；Lite **不启用点击落雪与粒子**。
- **万圣节**（10/31–11/2）：蛛网、南瓜灯、静态蜡烛；启动约 1.5 秒后显示非阻塞、可关闭的“Trick or Treat / 不给糖就捣蛋”弹窗（每会话最多一次，可“今日不再提醒”）。给糖打开爱发电主页；不给糖先显示至少 5 秒免责提示，经用户确认后随机打开一个网站：填写白名单时只从白名单中选择；留空则不启用白名单，直接从内置随机站点（Bing、Wikipedia、哔哩哔哩、MemOpt GitHub 仓库、哔哩哔哩个人空间、哔哩哔哩视频页、360）中随机跳转。完整版与 Lite 均有弹窗。
- **春节**（农历除夕至正月十五，按农历库计算）：红金主题、灯笼、福字与启动烟花（3–10 秒、最多 40 个粒子、可点击跳过、每会话最多一次、静音、非阻塞）；开启“减少动画”后仅保留静态主题。
- **愚人节**（4/1 当天）：只在显示层随机化内存进度条显示值与颜色并标注“愚人节效果”，偏差更小、变色频率更低、不修改真实数据。
- **国庆节**（默认 10/1–10/5，结束日可配置）：红金主题、红灯笼与国庆问候徽章；Lite 静态展示灯笼。顶部横幅出现时标题自动下移，避免遮挡。
- **中秋节**（默认农历八月十五当天，可切换为八月十四至十六）：月色渐变主题、桂花与玉兔徽章；点击月亮显示祝福卡，Lite 不启用桂花粒子。
- **重叠优先级**：春节 > 中秋 > 国庆 > 万圣 > 圣诞 > 愚人节；Lite 只加载主主题。两版均默认启用总开关与六个单节日开关。
- **节日配置**：总开关、六个单节日开关、减少动画、国庆结束月/日、中秋仅八月十五、万圣节随机网站白名单（仅接受完整 http/https 地址，分号/逗号/换行分隔；留空则直接从内置随机站点随机跳转）。UI 设置入口已隐藏，可手动编辑 `MemOptLiteSetting.ini` 的 `festival.*` 键并重启生效。
- **素材**：`assets/festival/` 附带六个节日的 256×256 可缩放 SVG 图标；绘制逻辑不依赖联网资源。

## 砍掉的功能

设置中心（主题/深浅色/磨砂玻璃/进度条外观/调色板/玻璃调校滑块）、全局快捷键、免打扰时段、优化历史与趋势、高级与维护（预设/排除列表/细粒度进程规则/每日定点/锁屏唤醒/诊断）、自定义预设、账号/更新检查等全部移除；界面语言仅保留简体中文 / English 两种，由主界面下拉框切换。

> 说明：公开感谢榜接口已验证可返回真实赞助者昵称；本账号目前尚无赞助者，所以名单为空是正常现象，出现赞助者后点击“刷新”即可显示。程序不会展示虚构昵称；也可以将真实赞助者昵称写入 `鸣谢名单.txt`，弹窗会一并读取。

## 配置文件

exe 同目录的 `MemOptLiteSetting.ini`，基础 6 项：

```ini
AutoOptimize=True
ThresholdPercent=80
IntervalMinutes=15
StartupInitialized=True
LastOptimizeUtcTicks=0
Language=zh-CN
```

另有节日彩蛋配置（`festival.*`，保存在 `MemOptLiteSetting.ini` 中，手动修改并重启后生效；UI 入口已隐藏，默认值见下表）：

| 键 | 默认值 | 说明 |
| --- | --- | --- |
| `festival.masterSwitch` | `True` | 节日彩蛋总开关 |
| `festival.christmas` | `True` | 圣诞节开关 |
| `festival.halloween` | `True` | 万圣节开关 |
| `festival.springFestival` | `True` | 春节开关 |
| `festival.aprilFools` | `True` | 愚人节效果开关 |
| `festival.nationalDay` | `True` | 国庆节开关 |
| `festival.midAutumn` | `True` | 中秋节开关 |
| `festival.reduceMotion` | `False` | 减少动画：关闭烟花、摆动、进度条动画等，只保留静态主题 |
| `festival.halloween.randomWebsiteWhitelist` | 空 | 万圣节“不给糖”白名单，只接受完整 `http://` / `https://` 地址；留空 = 不启用白名单，直接从内置随机站点随机跳转 |
| `festival.halloween.dismissDate` | 空 | “今日不再提醒”日期（`yyyy-MM-dd`，内部记录） |
| `festival.nationalDay.endMonth` | `10` | 国庆结束月份（10–12） |
| `festival.nationalDay.endDay` | `5` | 国庆结束日（1–31，按当月天数收束） |
| `festival.midAutumn.singleDay` | `True` | 仅农历八月十五启用；`False` 为农历八月十四至十六 |

修改阈值、间隔、自动优化、开机自启或界面语言后立即保存；节日设置点击窗口“应用”后保存。旧版本配置没有 `Language` 项时按 `zh-CN` 处理，其余各项原值保留；未知语言值回退为 `zh-CN`。首次运行（已是管理员）会自动注册计划任务 `MemOptLite`。

测试时可用环境变量 `MEMOPT_LITE_DATA_DIR`（优先）或 `MEMOPT_DATA_DIR` 覆盖数据目录，使配置与名单读写到隔离目录而不影响真实安装。

可选数据文件 `鸣谢名单.txt`（exe 同目录，UTF-8）：每行一个爱发电赞助者昵称，`#` 开头为注释；安装包会附带空白模板，覆盖安装不会删除已填写的名单。

## 构建

最新发行包下载：[GitHub Releases](https://github.com/Neo-Lau-Zhang/Mem-Opt/releases)

```powershell
# 编译主程序（需要 .NET Framework 4.x 自带的 csc.exe）
powershell -ExecutionPolicy Bypass -File .\build.ps1

# 编译 exe 安装包（首步选择简体中文 / English）
powershell -ExecutionPolicy Bypass -File .\build-installer.ps1
```

生成的 `MemOptLiteSetup.exe` 是自包含安装器：先弹出语言选择（简体中文/English），再进入对应语言的安装界面。支持静默参数 `--silent --lang=en|zh --dir=<路径> --no-desktop --no-startmenu --no-startup --no-launch`。安装负载包含 `MemOptLite.exe`、README、图标、预览图与 `鸣谢名单.txt` 模板。

## 安装位置与卸载

- 安装器默认安装到 `%ProgramFiles%\MemOptLite`，安装 `MemOptLite.exe`、README、图标与预览图；启动时先选择安装语言（简体中文 / English），再显示安装界面。
- 可选创建桌面快捷方式 `MemOptLite.lnk`、开始菜单 `MemOptLite` 快捷方式、注册计划任务 `MemOptLite`。
- 卸载：退出 MemOpt Lite（托盘右键“退出程序”），在任务计划程序删除 `MemOptLite` 任务，删除安装目录及快捷方式即可。

## 目录结构

```
mem-opt-lite/
├─ src/                 主程序源码（C# WinForms；含 Localization.cs 中英语言、ThanksForm.cs 鸣谢弹窗、SponsorDirectory.cs 名单合并、FestivalCore.cs / FestivalUi.cs 节日彩蛋）
├─ assets/icon/         应用图标 memopt.ico
├─ assets/festival/     六个节日的 SVG 图标素材（与完整版共用）
├─ installer/           安装器源码与清单（内置语言选择）
├─ build.ps1            编译 MemOptLite.exe
├─ build-installer.ps1  编译 MemOptLiteSetup.exe
├─ preview-lite.png     界面预览
├─ preview-lite-en.png  English 加宽布局预览
├─ preview-lite-midautumn.png / preview-lite-nationalday-en.png / preview-lite-festival-settings.png 节日彩蛋预览
├─ 鸣谢名单.txt          可选鸣谢昵称模板（每行一个昵称）
└─ README.md
```

## 与完整版的区别

| 项目 | 完整版 MemOpt | Lite 版 MemOpt Lite |
| --- | --- | --- |
| 可执行文件 | `MemOpt.exe` | `MemOptLite.exe` |
| 配置文件 | `MemOptSetting.ini` | `MemOptLiteSetting.ini` |
| 计划任务 | `MemOpt` | `MemOptLite` |
| 安装器 | `MemOptSetup.exe` | `MemOptLiteSetup.exe` |
| 安装目录默认值 | `%ProgramFiles%\MemOpt` | `%ProgramFiles%\MemOptLite` |
| 功能 | 全部 | 立即优化/自动优化/管理员自启/中英语言切换/赞助与鸣谢榜单 |
