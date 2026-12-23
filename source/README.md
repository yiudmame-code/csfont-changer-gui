# CS2 字体更改器 · 图形版

原版 CS2 Font Changer 3.10 是把字体文件拖到 exe 上、在 CMD 里按数字键操作的命令行工具。
这个版本把同样的核心功能做成了 Windows 图形界面，逻辑与 Rust 3.10 版保持一致（生成的
`fonts.conf` / `42-repl-global.conf`、备份文件格式都相同），不需要 Rust 工具链，双击即用。

> **非官方项目**：本项目基于 [Cairl/CS2FontChanger](https://github.com/Cairl/CS2FontChanger) 3.10
> 的核心逻辑与配置模板制作，与原作者及 Valve 无隶属关系；采用 MIT 许可，署名与第三方许可见
> [NOTICE.md](NOTICE.md)。

![界面截图](screenshot.png)

## 下载

前往 [Releases](../../releases) 下载最新版本：

- `CS2FontChangerGUI.exe`：主程序，双击即可运行
- `CS2FontChanger-GUI-3.10.0.zip`：完整包（程序、源码、说明、自测）
- `SHA256.txt`：主程序校验值

## 功能

- **选择字体**：点击“选择字体…”或直接把 `.ttf` / `.otf` 拖进窗口；程序会自动解析字体族名并显示将部署的文件名。
- **选择游戏目录**：启动时自动从注册表探测 CS2 安装路径；探测失败或路径不对时可手动选择，并对路径做实时校验。
- **一键替换**：点击“应用字体”即完成旧字体清理、复制字体、生成两份 fontconfig 配置和结果校验。
- **一键还原**：首次应用时会自动在游戏根目录生成 `backup_original_fonts.zip`，之后点击“一键还原默认字体”即可恢复。
- **从备份文件还原**：可手动选择任意备份 zip 进行还原。
- **字体缩放（可选）**：0.50–2.00，默认 1.00，作用与命令行版第 3 项相同。
- **日志**：界面下方显示完整操作日志，可一键复制到剪贴板。
- **运行中提示**：检测到 `cs2.exe` 正在运行时会先提示再继续。

## 使用

1. 双击 `CS2FontChangerGUI.exe`（需要 .NET Framework 4.x，Windows 10/11 自带）。
2. 点击“选择字体…”选择字体文件，或把字体文件拖到窗口上。
3. 确认“游戏目录”正确（一般会自动填好 `...\Counter-Strike Global Offensive`）。
4. 可选：调整字体缩放倍率。
5. 点击“应用字体”，等待提示“字体应用完成”，然后启动 CS2。
6. 想换回默认字体时，点击“一键还原默认字体”。

> **建议先关闭 CS2 再操作。** 程序只修改
> `game\csgo\panorama\fonts\` 下的字体文件与 `fonts.conf`、`game\core\panorama\fonts\conf.d\42-repl-global.conf`。
> 如果游戏安装在受保护目录（如 `C:\Program Files (x86)`），可能需要右键“以管理员身份运行”。

## 与原命令行版的行为对应

| 原版菜单 | 图形版 |
| --- | --- |
| `1` 选择/重新导入字体 | “选择字体…”按钮，或拖放字体文件 |
| `2` 选择游戏路径 | “选择目录…”按钮，自动探测 + 手动校验 |
| `3` 调整 UI 缩放 | “字体缩放（可选）”输入框 |
| `0` 恢复默认字体 | “一键还原默认字体” / “从备份文件还原…” |
| 回车开始替换 | “应用字体”按钮 |

## 比命令行版多做的小改进

- 备份先写临时文件再改名，生成失败不会留下半成品 zip。
- 还原时先把备份完整解压到临时目录、校验路径安全后才改动游戏目录；损坏的备份不会破坏现有字体。
- 字体族名用于文件名前会做非法字符消毒，避免路径穿越和非法文件名。
- 备份 zip 里含 `../` 等不安全路径会被拒绝。
- 字体族名优先读取 Windows 英文（`0x0409`）记录，避免中文系统下取到本地化名称导致文件名不一致。

## 从源码构建

只需要 Windows 自带的 .NET Framework 4.x C# 编译器（`csc.exe`），不需要 Visual Studio、.NET SDK 或联网：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1
```

生成 `CS2FontChangerGUI.exe`（约 44 KB）。若脚本因 PowerShell 执行策略被拦截，请使用上面带
`-ExecutionPolicy Bypass` 的命令，或执行 `Set-ExecutionPolicy -Scope CurrentUser RemoteSigned`。

源码：

- `CS2FontChangerGui.cs`：WinForms 界面与交互。
- `Core.cs`：路径校验、注册表探测、字体解析、备份、部署、还原等核心逻辑。
- `tests/SelfTest.cs`：不显示界面的核心逻辑自测（字体解析、备份、部署、还原、恶意 zip 防护）。
- `build.ps1` / `test.ps1`：构建脚本 / 自测脚本。

运行自测：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File test.ps1
```

## 打不开怎么办

1. **Windows 提示“已保护你的电脑”/SmartScreen 拦截**：点“更多信息”，再点“仍要运行”。
2. **浏览器提示不安全的下载**：改为下载 `CS2FontChanger-GUI-3.10.0.zip`，解压后运行其中的 exe；
   如果 exe 属性里有“解除锁定”，勾选后再运行。
3. **双击没有任何反应**：新版会在启动失败时弹出错误框并写入
   `%TEMP%\cs2fontchanger_gui_error.log`，把内容发给开发者即可定位。
4. **提示缺少 .NET Framework**：安装 .NET Framework 4.8（Windows 10/11 通常已自带）。
5. 可以用 `SHA256.txt` 校验下载的文件是否完整（`certutil -hashfile CS2FontChangerGUI.exe SHA256`）。

## 注意

- 仅支持 Windows。
- 只处理游戏根目录名为 `Counter-Strike Global Offensive` 且包含 `game\bin\win64\cs2.exe` 的安装。
- 与原版一致：字体文件统一部署为 `<字体族名>.ttf`；请备份好你自己的字体和游戏文件。
- 本软件仅供学习交流使用，使用风险自负。

## 发布信息

- Release 说明：[RELEASE_NOTES.md](RELEASE_NOTES.md)
- 发布步骤：[RELEASE_GUIDE.md](RELEASE_GUIDE.md)

## 许可与致谢

本项目采用 MIT 许可，详见 [LICENSE](LICENSE)；上游署名与商标声明见 [NOTICE.md](NOTICE.md)。

核心思路、fontconfig 配置模板与备份格式来自 [Cairl/CS2FontChanger](https://github.com/Cairl/CS2FontChanger)（MIT）。
与 Valve、Counter-Strike 2 官方及原项目作者无隶属关系；CS2 相关商标归 Valve 所有。
