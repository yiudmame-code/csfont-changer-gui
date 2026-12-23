# GitHub 发布操作清单（v3.10.0）

下面的 `<OWNER>` 请换成你的 GitHub 用户名，仓库名以 `CS2FontChanger-GUI` 为例。

## 0. 发布前替换占位符

- `README.md` 里的下载链接用的是相对地址 `../../releases`，在 GitHub 上会自动指向本仓库的 Releases，一般无需修改。
- `RELEASE_NOTES.md` 里截图地址的 `OWNER/REPO` 改成实际地址。
  - 也可以在 GitHub Release 编辑器里直接把 `screenshot.png` 拖进去，再用生成的图片地址替换。
  - 不需要截图的话，删除那一行即可。

## 1. 初始化并推送仓库

在 `CS2FontChanger-GUI` 文件夹内执行：

```powershell
git init
git add .
git commit -m "feat: initial CS2 Font Changer GUI v3.10.0"
git branch -M main
git remote add origin https://github.com/<OWNER>/CS2FontChanger-GUI.git
git push -u origin main
```

`.gitignore` 已忽略 `CS2FontChangerGUI.exe`、`*.zip` 和测试产物——发布用的二进制通过 Release 附件上传。
如果想把 exe 也提交进仓库，删掉 `.gitignore` 里的 `/CS2FontChangerGUI.exe`。

## 2. 创建 Release

### 方式 A：网页操作

1. 打开仓库的 **Releases → Draft a new release**。
2. Tag：`v3.10.0`（Create new tag on publish）。
3. Release title：`CS2 Font Changer GUI v3.10.0`。
4. 把 `RELEASE_NOTES.md` 的内容粘贴到描述框。
5. 上传附件：
   - `CS2FontChangerGUI.exe`
   - `CS2FontChanger-GUI-3.10.0.zip`
   - `SHA256.txt`
6. 勾选 **Set as the latest release**，点击 **Publish release**。

### 方式 B：命令行（需安装 GitHub CLI `gh` 并登录）

```powershell
git tag v3.10.0
git push origin v3.10.0

gh release create v3.10.0 `
  .\CS2FontChangerGUI.exe `
  .\CS2FontChanger-GUI-3.10.0.zip `
  .\SHA256.txt `
  --title "CS2 Font Changer GUI v3.10.0" `
  --notes-file RELEASE_NOTES.md
```

## 3. 发布后检查

- [ ] `RELEASE_NOTES.md` 里的 `OWNER/REPO` 已经全部替换，README 的 Releases 链接能正常打开。
- [ ] Release 附件能正常下载，exe 双击能打开。
- [ ] `SHA256.txt` 中的哈希与下载的 exe 一致（`certutil -hashfile CS2FontChangerGUI.exe SHA256`）。
- [ ] Release 已设为 Latest。
- [ ] 建议给仓库添加 topics：`counter-strike-2`、`cs2`、`font`、`windows`、`winforms`、`csharp`、`game-tools`。

## 4. 版本说明

- Release tag / 标题使用 `v3.10.0`，与程序文件版本 `3.10.0.0` 对应。
- 这个版本号表示它基于上游 CS2FontChanger 3.10 的核心逻辑；本项目是独立的图形界面实现，并非上游官方发布。
- 之后修改了功能再发新版时，同步更新 `RELEASE_NOTES.md`、`README.md`，以及 `CS2FontChangerGui.cs` 里的 `AssemblyVersion` / `AssemblyFileVersion`。
