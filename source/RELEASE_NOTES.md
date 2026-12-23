# CS2 字体更改器 · 图形版 v3.10.0

把 Counter-Strike 2 的字体替换做成图形界面：**选字体 → 确认游戏目录 → 点一下应用**；想恢复时随时一键还原。

> 本项目是 [Cairl/CS2FontChanger](https://github.com/Cairl/CS2FontChanger) 3.10 的非官方图形界面版，
> 生成的 `fonts.conf`、`42-repl-global.conf` 与备份文件格式和原版兼容。

<!-- 发布时把下面的 OWNER/REPO 换成你的 GitHub 用户名和仓库名，或直接在 Release 编辑器中拖入 screenshot.png -->
![界面截图](https://raw.githubusercontent.com/OWNER/REPO/main/screenshot.png)

## ✨ 功能

- **自主选择字体**：支持 `.ttf` / `.otf`，可点击按钮选择，也可直接把字体文件拖进窗口；程序会自动解析字体族名。
- **自主选择游戏目录**：启动时自动从注册表探测 CS2 安装路径，也可手动选择，并实时校验目录是否正确。
- **一键应用字体**：清理旧字体、复制字体、生成两份 fontconfig 配置，并自动校验结果。
- **一键还原**：首次应用时在游戏根目录自动创建 `backup_original_fonts.zip`，之后可一键恢复默认字体。
- **从备份文件还原**：也可以手动选择任意一份备份 zip 进行还原。
- **字体缩放**：0.50–2.00（默认 1.00），作用与原命令行版第 3 项相同。
- **运行提示与日志**：检测到 CS2 正在运行会先提醒；操作日志可一键复制到剪贴板。

## 📥 下载

| 文件 | 说明 |
| --- | --- |
| `CS2FontChangerGUI.exe` | 主程序，双击运行 |
| `CS2FontChanger-GUI-3.10.0.zip` | 完整包：程序、源码、说明、自测 |
| `SHA256.txt` | 主程序 SHA-256 校验值 |

**系统要求**：Windows 10 / 11；.NET Framework 4.x（Windows 自带）。无需安装 Rust、.NET SDK 或其他运行库。

## 🚀 使用方法

1. 运行 `CS2FontChangerGUI.exe`。
2. 点击“选择字体…”，或者把 `.ttf` / `.otf` 文件拖进窗口。
3. 确认游戏目录（通常会自动填好 `...\Counter-Strike Global Offensive`）。
4. 按需调整字体缩放倍率。
5. 点击“应用字体”，等待提示“字体应用完成”，然后启动 CS2。
6. 想换回默认字体时，点击“一键还原默认字体”。

> **建议操作前先关闭 CS2。** 如果游戏安装在受保护目录（如 `C:\Program Files (x86)`），可能需要右键选择“以管理员身份运行”。

## 🆕 更新内容（v3.10.0）

- 首个图形界面版本，核心逻辑与 CS2FontChanger 3.10 保持一致。
- 全新的 Windows 窗口界面：字体选择、游戏目录选择、一键应用、一键还原。
- 支持拖放字体、手动从备份 zip 还原、实时校验路径与字体文件、复制日志。
- 改进备份与还原安全性：
  - 备份先写入临时文件再改名，生成失败不会留下半成品；
  - 还原前先完整解压到临时目录并校验，损坏的备份不会破坏现有字体；
  - 拒绝包含 `../` 等不安全路径的备份（zip-slip 防护）；
  - 字体族名用作文件名前会消毒非法字符；
  - 字体族名优先读取 Windows 英文记录，避免中文系统下名称不一致。
- 新增启动异常提示与错误日志（`%TEMP%\cs2fontchanger_gui_error.log`），方便排查打不开的问题。

## 🧾 校验

```powershell
certutil -hashfile CS2FontChangerGUI.exe SHA256
```

正常应得到：

```text
721c9942cbba9617eb1cf0e58e0faa11c9e05eef79afb3276472aff11d3582ad
```

（也可以直接查看压缩包里的 `SHA256.txt`。）

## ❓ 常见问题

- **Windows 提示“已保护你的电脑”**：点“更多信息”，再点“仍要运行”。
- **双击没有反应 / 启动失败**：查看 `%TEMP%\cs2fontchanger_gui_error.log`，并把内容提交到 Issues。
- **找不到游戏目录**：点击“选择目录…”，选中 `Counter-Strike Global Offensive` 根目录（需包含 `game\bin\win64\cs2.exe`）。
- **一键还原提示没有备份**：备份在首次应用字体时自动创建；也可以使用“从备份文件还原…”选择之前保存的 `backup_original_fonts.zip`。
- **字体没有生效**：确认操作前已关闭游戏，然后重新启动 CS2；部分字体可能不包含游戏所需的字符集（例如中文）。

## 🤝 致谢与许可

- 核心思路、fontconfig 配置模板与备份格式来自 [Cairl/CS2FontChanger](https://github.com/Cairl/CS2FontChanger)（MIT）。
- 本项目同样采用 MIT 许可，详见 [LICENSE](LICENSE)；署名与第三方许可见 [NOTICE.md](NOTICE.md)。
- 与 Valve、Counter-Strike 2 官方及原项目作者无隶属关系；CS2 相关商标归 Valve 所有。
- 本软件仅供学习交流使用，使用风险自负。

<details>
<summary>English</summary>

# CS2 Font Changer GUI v3.10.0

A Windows GUI for replacing Counter-Strike 2 fonts, based on the core logic of
[Cairl/CS2FontChanger](https://github.com/Cairl/CS2FontChanger) 3.10. The generated
`fonts.conf`, `42-repl-global.conf` and backup zip are compatible with the original tool.

## Features

- Choose a `.ttf` / `.otf` font with a button or drag-and-drop; the family name is detected automatically.
- Auto-detect the CS2 install folder from the registry, or select it manually with live validation.
- One-click apply: removes old fonts, deploys the new font, writes both fontconfig files and verifies the result.
- One-click restore from `backup_original_fonts.zip` (created automatically on first apply), or restore from any backup zip.
- Font scale from 0.50 to 2.00 (default 1.00).
- Running-game warning and copyable operation log.

## Download

- `CS2FontChangerGUI.exe` — main application
- `CS2FontChanger-GUI-3.10.0.zip` — full package (app, source, docs, self-test)
- `SHA256.txt` — SHA-256 checksum of the main executable

**Requirements:** Windows 10 / 11 with .NET Framework 4.x (included with Windows). No Rust or .NET SDK needed.

## Usage

1. Run `CS2FontChangerGUI.exe`.
2. Select or drag a `.ttf` / `.otf` file into the window.
3. Confirm the game folder (`...\Counter-Strike Global Offensive`).
4. Click **应用字体 (Apply font)**, then launch CS2.
5. Use **一键还原默认字体 (Restore default fonts)** to revert.

> Close CS2 before applying. Run as administrator if the game is installed in a protected folder such as `Program Files`.

## Notes

- This is an unofficial GUI build and is not affiliated with Valve or the original author.
- MIT licensed; see [LICENSE](LICENSE). Use at your own risk.

</details>
