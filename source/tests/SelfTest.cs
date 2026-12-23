// 核心逻辑自测：用临时目录模拟游戏安装目录，验证字体解析 / 备份 / 部署 / 还原。
// 用法：test.ps1；结果写入参数指定的文件（或临时目录）。

using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using Cs2FontChangerGui;

internal static class SelfTest
{
    private static int failures = 0;
    private static readonly StringBuilder report = new StringBuilder();

    private static void Check(bool cond, string name)
    {
        report.AppendLine((cond ? "PASS " : "FAIL ") + name);
        if (!cond) failures++;
    }

    private static int Main(string[] args)
    {
        string outPath = args.Length > 0 ? args[0] : Path.Combine(Path.GetTempPath(), "cs2fc_selftest.txt");
        string root = Path.Combine(Path.GetTempPath(), "cs2fc_test_" + Guid.NewGuid().ToString("N"));
        string install = Path.Combine(root, "Counter-Strike Global Offensive");

        try
        {
            Directory.CreateDirectory(root);

            // ---------- 字体族名解析 ----------
            string fontDir = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
            string arial = Path.Combine(fontDir, "arial.ttf");
            string family = Core.GetFontFamilyName(arial);
            Check(!string.IsNullOrEmpty(family), "读取 Arial 字体族名（得到：" + family + "）");
            Check(family == "Arial", "Arial 字体族名为 Arial");

            string consola = Path.Combine(fontDir, "consola.ttf");
            string consolasFamily = Core.GetFontFamilyName(consola);
            Check(!string.IsNullOrEmpty(consolasFamily), "读取 Consolas 字体族名（得到：" + consolasFamily + "）");

            string simsun = Path.Combine(fontDir, "simsun.ttc");
            if (File.Exists(simsun))
            {
                string simsunFamily = Core.GetFontFamilyName(simsun);
                Check(!string.IsNullOrEmpty(simsunFamily), "读取 TTC 字体族名（得到：" + simsunFamily + "）");
            }

            string bogus = Path.Combine(root, "bogus.ttf");
            File.WriteAllText(bogus, "not a font");
            Check(Core.GetFontFamilyName(bogus) == null, "拒绝非法字体文件");

            // ---------- 模拟游戏目录 ----------
            Directory.CreateDirectory(Path.Combine(install, "game", "bin", "win64"));
            File.WriteAllText(Path.Combine(install, "game", "bin", "win64", "cs2.exe"), "");
            string csgoFonts = Core.CsgoFontsDir(install);
            string coreFonts = Core.CoreFontsDir(install);
            Directory.CreateDirectory(csgoFonts);
            Directory.CreateDirectory(coreFonts);

            File.WriteAllText(Path.Combine(csgoFonts, "original.ttf"), "ORIGINAL-TTF");
            File.WriteAllText(Path.Combine(csgoFonts, "stratum2.uifont"), "ORIGINAL-UIFONT");
            File.WriteAllText(Path.Combine(csgoFonts, "fonts.conf"), "ORIGINAL-CONF");
            File.WriteAllText(Path.Combine(coreFonts, "42-repl-global.conf"), "ORIGINAL-REPL");

            Check(Core.ValidateInstallLocation(install) == null, "校验合法游戏目录");
            Check(Core.ValidateInstallLocation(root) != null, "拒绝非法游戏目录");
            Check(Core.ValidateInstallLocation(Path.Combine(install, "game")) != null, "拒绝游戏子目录");

            // ---------- 备份 ----------
            StringBuilder log = new StringBuilder();
            Action<string> logf = delegate(string s) { log.AppendLine(s); };

            Core.CreateBackupIfMissing(install, logf);
            string backup = Path.Combine(install, Core.BackupFileName);
            Check(File.Exists(backup), "创建备份 zip");
            Check(!File.Exists(backup + ".tmp"), "临时备份文件已清理");
            using (ZipArchive za = ZipFile.OpenRead(backup))
            {
                Check(za.GetEntry("csgo_fonts/original.ttf") != null, "备份包含 csgo 原始字体");
                Check(za.GetEntry("csgo_fonts/stratum2.uifont") != null, "备份包含 uifont");
                Check(za.GetEntry("core_fonts/42-repl-global.conf") != null, "备份包含全局配置");
            }

            // ---------- 部署 ----------
            Core.Deploy(install, arial, family, 1.1, logf);
            string target = Path.Combine(csgoFonts, Core.SanitizeFileName(family) + ".ttf");
            Check(File.Exists(target), "部署目标字体存在");
            Check(!File.Exists(Path.Combine(csgoFonts, "original.ttf")), "部署时移除旧 ttf");
            Check(!File.Exists(Path.Combine(csgoFonts, "stratum2.uifont")), "部署时移除 uifont");

            string conf = File.ReadAllText(Path.Combine(csgoFonts, "fonts.conf"));
            Check(conf.Contains("<string>" + Core.XmlEscape(family) + "</string>"), "fonts.conf 含字体族名");
            Check(conf.Contains("<double>1.1</double>"), "fonts.conf 含缩放倍率 1.1");
            Check(!conf.Contains("__FAMILY__") && !conf.Contains("__SCALE__"), "fonts.conf 无残留占位符");
            Check(conf.Contains("</fontconfig>"), "fonts.conf 完整");

            string repl = File.ReadAllText(Path.Combine(coreFonts, "42-repl-global.conf"));
            Check(repl.Contains("<string>" + Core.XmlEscape(family) + "</string>"), "repl.conf 含字体族名");
            Check(repl.Contains("<double>1.1</double>"), "repl.conf 含缩放倍率 1.1");
            Check(repl.Contains("</fontconfig>") && !repl.Contains("__FAMILY__"), "repl.conf 完整且无占位符");
            Check(repl.Contains("<string>noto</string>"), "repl.conf 包含 noto 映射");

            // ---------- 还原 ----------
            Core.RestoreBackup(install, backup, logf);
            Check(File.ReadAllText(Path.Combine(csgoFonts, "original.ttf")) == "ORIGINAL-TTF", "还原原始字体文件");
            Check(File.ReadAllText(Path.Combine(csgoFonts, "stratum2.uifont")) == "ORIGINAL-UIFONT", "还原 uifont");
            Check(File.ReadAllText(Path.Combine(csgoFonts, "fonts.conf")) == "ORIGINAL-CONF", "还原 fonts.conf");
            Check(File.ReadAllText(Path.Combine(coreFonts, "42-repl-global.conf")) == "ORIGINAL-REPL", "还原 repl 配置");
            Check(!File.Exists(target), "还原后移除自定义字体");

            // ---------- 恶意备份：路径穿越 ----------
            string evil = Path.Combine(root, "evil.zip");
            using (ZipArchive za = ZipFile.Open(evil, ZipArchiveMode.Create))
            {
                ZipArchiveEntry e = za.CreateEntry("csgo_fonts/../../outside.txt");
                using (StreamWriter w = new StreamWriter(e.Open())) w.Write("evil");
            }
            bool rejected = false;
            try { Core.RestoreBackup(install, evil, logf); }
            catch { rejected = true; }
            Check(rejected, "拒绝包含 ../ 的恶意备份");
            Check(!File.Exists(Path.Combine(root, "outside.txt")), "未向备份外写入文件");
            Check(File.ReadAllText(Path.Combine(csgoFonts, "original.ttf")) == "ORIGINAL-TTF", "恶意备份未破坏现有字体");

            // ---------- 文件名消毒 ----------
            Check(Core.SanitizeFileName("..\\..\\evil") == ".._.._evil", "文件名消毒：路径分隔符替换为下划线");
            Check(Core.SanitizeFileName("CON") == "_CON", "文件名消毒：保留设备名");
        }
        catch (Exception ex)
        {
            failures++;
            report.AppendLine("EXCEPTION " + ex.ToString());
        }
        finally
        {
            try { if (Directory.Exists(root)) Directory.Delete(root, true); }
            catch { }
        }

        report.AppendLine(failures == 0 ? "ALL PASS" : ("FAILURES: " + failures));
        File.WriteAllText(outPath, report.ToString(), new UTF8Encoding(false));
        Console.WriteLine(report.ToString());
        return failures == 0 ? 0 : 1;
    }
}
