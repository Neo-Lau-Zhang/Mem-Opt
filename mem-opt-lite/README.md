# MemOpt Lite

> 极简内存优化：只做三件事 —— **立即优化、自动优化、开机管理员自启**。

MemOpt Lite 是完整版 [MemOpt](../README.md) 的精简分支，新开在独立的 `mem-opt-lite` 文件夹中，可以和完整版同时安装、同时运行（计划任务、快捷方式、配置文件名均独立）。

![MemOpt Lite 主界面](preview-lite.png)

English 界面（自动切换为重新排版的 580 宽体布局）：

![MemOpt Lite English 主界面](preview-lite-en.png)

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

## 砍掉的功能

设置中心（主题/深浅色/磨砂玻璃/进度条外观/调色板/玻璃调校滑块）、全局快捷键、免打扰时段、优化历史与趋势、高级与维护（预设/排除列表/细粒度进程规则/每日定点/锁屏唤醒/诊断）、自定义预设、账号/更新检查等全部移除；界面语言仅保留简体中文 / English 两种，由主界面下拉框切换。

> 说明：公开感谢榜接口已验证可返回真实赞助者昵称；本账号目前尚无赞助者，所以名单为空是正常现象，出现赞助者后点击“刷新”即可显示。程序不会展示虚构昵称；也可以将真实赞助者昵称写入 `鸣谢名单.txt`，弹窗会一并读取。

## 配置文件

exe 同目录的 `MemOptLiteSetting.ini`，共 6 项：

```ini
AutoOptimize=True
ThresholdPercent=80
IntervalMinutes=15
StartupInitialized=True
LastOptimizeUtcTicks=0
Language=zh-CN
```

修改阈值、间隔、自动优化、开机自启或界面语言后立即保存。旧版本配置没有 `Language` 项时按 `zh-CN` 处理，其余各项原值保留；未知语言值回退为 `zh-CN`。首次运行（已是管理员）会自动注册计划任务 `MemOptLite`。

测试时可用环境变量 `MEMOPT_LITE_DATA_DIR`（优先）或 `MEMOPT_DATA_DIR` 覆盖数据目录，使配置与名单读写到隔离目录而不影响真实安装。

可选数据文件 `鸣谢名单.txt`（exe 同目录，UTF-8）：每行一个爱发电赞助者昵称，`#` 开头为注释；安装包会附带空白模板，覆盖安装不会删除已填写的名单。

## 构建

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
├─ src/                 主程序源码（C# WinForms；含 Localization.cs 中英语言、ThanksForm.cs 鸣谢弹窗、SponsorDirectory.cs 名单合并）
├─ assets/icon/         应用图标 memopt.ico
├─ installer/           安装器源码与清单（内置语言选择）
├─ build.ps1            编译 MemOptLite.exe
├─ build-installer.ps1  编译 MemOptLiteSetup.exe
├─ preview-lite.png     界面预览
├─ preview-lite-en.png  English 加宽布局预览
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
