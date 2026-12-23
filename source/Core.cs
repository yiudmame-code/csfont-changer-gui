// CS2 Font Changer - 核心逻辑（C# 版，行为与 Rust 版 3.10 一致）
// 该文件与界面无关，可单独编译测试。

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using Microsoft.Win32;

namespace Cs2FontChangerGui
{
    internal static class Core
    {
        public const string BackupFileName = "backup_original_fonts.zip";

        // ---------------------------------------------------------------- 路径

        public static string CsgoFontsDir(string install)
        {
            return Path.Combine(install, "game", "csgo", "panorama", "fonts");
        }

        public static string CoreFontsDir(string install)
        {
            return Path.Combine(install, "game", "core", "panorama", "fonts", "conf.d");
        }

        public static string UiFontPath(string install)
        {
            return Path.Combine(CsgoFontsDir(install), "stratum2.uifont");
        }

        /// <summary>规范化目录路径（去掉末尾分隔符），无效时返回 null。</summary>
        public static string NormalizePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return null;
            try
            {
                string p = Path.GetFullPath(path.Trim());
                return p.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>返回 null 表示合法，否则返回给用户看的错误原因。</summary>
        public static string ValidateInstallLocation(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return "请选择游戏安装目录。";
            string p = NormalizePath(path);
            if (p == null) return "路径格式无效。";
            if (!Directory.Exists(p)) return "目录不存在：" + p;
            string dirName = Path.GetFileName(p);
            if (!string.Equals(dirName, "Counter-Strike Global Offensive", StringComparison.OrdinalIgnoreCase))
                return "目录名必须是 Counter-Strike Global Offensive，请选择 CS2 的安装根目录。";
            if (!File.Exists(Path.Combine(p, "game", "bin", "win64", "cs2.exe")))
                return "未找到 game\\bin\\win64\\cs2.exe，请选择正确的 CS2 安装根目录。";
            return null;
        }

        // ---------------------------------------------------------------- 注册表探测

        private static string ReadRegString(RegistryKey baseKey, string subKey, string valueName)
        {
            try
            {
                using (RegistryKey k = baseKey.OpenSubKey(subKey, false))
                {
                    if (k == null) return null;
                    return k.GetValue(valueName) as string;
                }
            }
            catch
            {
                return null;
            }
        }

        /// <summary>与 Rust 版一致的三段式探测：Valve\cs2、Steam App 730、Steam InstallPath。</summary>
        public static string DetectGamePath()
        {
            try
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                {
                    string[] cs2Keys = new string[]
                    {
                        @"SOFTWARE\WOW6432Node\Valve\cs2",
                        @"SOFTWARE\Valve\cs2"
                    };
                    foreach (string sub in cs2Keys)
                    {
                        string v = ReadRegString(baseKey, sub, "installpath");
                        if (!string.IsNullOrEmpty(v) && Directory.Exists(v)) return NormalizePath(v);
                    }

                    string[] uninstallKeys = new string[]
                    {
                        @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Steam App 730",
                        @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\Steam App 730"
                    };
                    foreach (string sub in uninstallKeys)
                    {
                        string v = ReadRegString(baseKey, sub, "InstallLocation");
                        if (!string.IsNullOrEmpty(v) && Directory.Exists(v)) return NormalizePath(v);
                    }

                    string[] steamKeys = new string[]
                    {
                        @"SOFTWARE\Valve\Steam",
                        @"SOFTWARE\WOW6432Node\Valve\Steam"
                    };
                    foreach (string sub in steamKeys)
                    {
                        string steam = ReadRegString(baseKey, sub, "InstallPath");
                        if (string.IsNullOrEmpty(steam)) continue;
                        string candidate = Path.Combine(steam, "steamapps", "common", "Counter-Strike Global Offensive");
                        if (Directory.Exists(candidate)) return NormalizePath(candidate);
                    }
                }
            }
            catch
            {
                // 忽略注册表访问异常，交给用户手动选择
            }
            return null;
        }

        public static bool IsGameRunning()
        {
            try
            {
                Process[] ps = Process.GetProcessesByName("cs2");
                bool found = ps.Length > 0;
                foreach (Process p in ps) p.Dispose();
                return found;
            }
            catch
            {
                return false;
            }
        }

        // ---------------------------------------------------------------- 字体族名解析

        private static int ReadU16(byte[] b, int off)
        {
            if (off < 0 || off + 2 > b.Length) return -1;
            return (b[off] << 8) | b[off + 1];
        }

        private static long ReadU32(byte[] b, int off)
        {
            if (off < 0 || off + 4 > b.Length) return -1;
            return ((long)b[off] << 24) | ((long)b[off + 1] << 16) | ((long)b[off + 2] << 8) | (long)b[off + 3];
        }

        private static string DecodeMacRoman(byte[] data, int start, int length)
        {
            try
            {
                return Encoding.GetEncoding(10000).GetString(data, start, length);
            }
            catch
            {
                return Encoding.UTF8.GetString(data, start, length);
            }
        }

        /// <summary>
        /// 从 TTF / OTF / TTC（取第一个字面）的 name 表读取字体族名（nameID = 1）。
        /// 优先 Windows 平台英文记录，其次 Windows 任意语言，最后 Mac 平台记录。
        /// </summary>
        public static string GetFontFamilyName(string path)
        {
            byte[] data;
            try
            {
                if (!File.Exists(path)) return null;
                data = File.ReadAllBytes(path);
            }
            catch
            {
                return null;
            }

            if (data.Length < 12) return null;

            long faceOffL = 0;
            if (ReadU32(data, 0) == 0x74746366L) // 'ttcf'
            {
                long numFonts = ReadU32(data, 8);
                if (numFonts <= 0) return null;
                faceOffL = ReadU32(data, 12);
            }
            if (faceOffL < 0 || faceOffL + 16 > data.Length) return null;
            int faceOff = (int)faceOffL;

            int numTables = ReadU16(data, faceOff + 4);
            if (numTables <= 0) return null;
            int tableDir = faceOff + 12;

            int nameOff = -1;
            int nameLen = 0;
            for (int i = 0; i < numTables; i++)
            {
                int rec = tableDir + i * 16;
                if (rec + 16 > data.Length) break;
                if (ReadU32(data, rec) == 0x6E616D65L) // 'name'
                {
                    long o = ReadU32(data, rec + 8);
                    long l = ReadU32(data, rec + 12);
                    if (o < 0 || l <= 0 || o + l > data.Length) return null;
                    nameOff = (int)o;
                    nameLen = (int)l;
                    break;
                }
            }
            if (nameOff < 0) return null;

            int count = ReadU16(data, nameOff + 2);
            int stringOffset = ReadU16(data, nameOff + 4);
            if (count <= 0 || stringOffset < 0) return null;

            int nameEnd = nameOff + nameLen;
            string winEnglish = null;
            string winAny = null;
            string other = null;

            for (int i = 0; i < count; i++)
            {
                int rec = nameOff + 6 + i * 12;
                if (rec + 12 > nameEnd) break;
                int platform = ReadU16(data, rec);
                int encoding = ReadU16(data, rec + 2);
                int language = ReadU16(data, rec + 4);
                int nameId = ReadU16(data, rec + 6);
                int length = ReadU16(data, rec + 8);
                int offset = ReadU16(data, rec + 10);
                if (nameId != 1 || length <= 0 || offset < 0) continue;

                int start = nameOff + stringOffset + offset;
                if (start < 0 || start + length > nameEnd) continue;

                string s = null;
                if (platform == 3 && (encoding == 1 || encoding == 10))
                    s = Encoding.BigEndianUnicode.GetString(data, start, length);
                else if (platform == 0)
                    s = Encoding.BigEndianUnicode.GetString(data, start, length);
                else if (platform == 1)
                    s = DecodeMacRoman(data, start, length);

                if (s == null) continue;
                s = s.Trim().Trim('\0');
                if (s.Length == 0) continue;

                if (platform == 3)
                {
                    if (language == 0x0409)
                    {
                        winEnglish = s;
                        break;
                    }
                    if (winAny == null) winAny = s;
                }
                else if (other == null)
                {
                    other = s;
                }
            }

            if (winEnglish != null) return winEnglish;
            if (winAny != null) return winAny;
            return other;
        }

        // ---------------------------------------------------------------- 文件名 / XML 处理

        public static string SanitizeFileName(string name)
        {
            if (string.IsNullOrEmpty(name)) name = "font";
            char[] invalid = Path.GetInvalidFileNameChars();
            StringBuilder sb = new StringBuilder(name.Length);
            foreach (char c in name)
            {
                sb.Append(Array.IndexOf(invalid, c) >= 0 ? '_' : c);
            }
            string s = sb.ToString().Trim().TrimEnd('.', ' ');
            if (s.Length == 0) s = "font";
            if (s.Length > 120) s = s.Substring(0, 120).TrimEnd('.', ' ');
            if (s.Length == 0) s = "font";

            string[] reserved = new string[]
            {
                "CON", "PRN", "AUX", "NUL",
                "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
                "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
            };
            string upper = s.ToUpperInvariant();
            foreach (string r in reserved)
            {
                if (upper == r) { s = "_" + s; break; }
            }
            return s;
        }

        public static string XmlEscape(string s)
        {
            if (s == null) return "";
            StringBuilder sb = new StringBuilder(s.Length + 8);
            foreach (char c in s)
            {
                switch (c)
                {
                    case '&': sb.Append("&amp;"); break;
                    case '<': sb.Append("&lt;"); break;
                    case '>': sb.Append("&gt;"); break;
                    case '"': sb.Append("&quot;"); break;
                    case '\'': sb.Append("&apos;"); break;
                    default: sb.Append(c); break;
                }
            }
            return sb.ToString();
        }

        // ---------------------------------------------------------------- 备份

        private static void AddDirectoryToZip(ZipArchive zip, string dir, string prefix)
        {
            if (!Directory.Exists(dir)) return;
            foreach (string file in Directory.GetFiles(dir, "*", SearchOption.AllDirectories))
            {
                string rel = file.Substring(dir.Length).TrimStart('\\', '/').Replace('\\', '/');
                ZipArchiveEntry entry = zip.CreateEntry(prefix + "/" + rel, CompressionLevel.Optimal);
                using (Stream es = entry.Open())
                using (FileStream fs = File.OpenRead(file))
                {
                    fs.CopyTo(es);
                }
            }
        }

        /// <summary>首次运行创建备份；已存在则跳过。先写临时文件再改名，失败不会留下半成品。</summary>
        public static void CreateBackupIfMissing(string install, Action<string> log)
        {
            string backupPath = Path.Combine(install, BackupFileName);
            if (File.Exists(backupPath)) return;

            log("正在备份原始字体文件…");
            string tmp = backupPath + ".tmp";
            try
            {
                if (File.Exists(tmp)) File.Delete(tmp);
                using (FileStream fs = new FileStream(tmp, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
                using (ZipArchive zip = new ZipArchive(fs, ZipArchiveMode.Create))
                {
                    AddDirectoryToZip(zip, CsgoFontsDir(install), "csgo_fonts");
                    AddDirectoryToZip(zip, CoreFontsDir(install), "core_fonts");
                }
                if (File.Exists(backupPath)) File.Delete(backupPath);
                File.Move(tmp, backupPath);
            }
            catch
            {
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
                throw;
            }
            log("备份已创建：" + backupPath);
        }

        // ---------------------------------------------------------------- 部署

        private static void WipeDirectoryContents(string dir)
        {
            foreach (string f in Directory.GetFiles(dir))
            {
                File.SetAttributes(f, FileAttributes.Normal);
                File.Delete(f);
            }
            foreach (string d in Directory.GetDirectories(dir))
            {
                Directory.Delete(d, true);
            }
        }

        private static void CopyDirectory(string source, string dest, bool overwrite)
        {
            Directory.CreateDirectory(dest);
            foreach (string dir in Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
            {
                string rel = dir.Substring(source.Length).TrimStart('\\', '/');
                Directory.CreateDirectory(Path.Combine(dest, rel));
            }
            foreach (string file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
            {
                string rel = file.Substring(source.Length).TrimStart('\\', '/');
                string target = Path.Combine(dest, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(file, target, overwrite);
            }
        }

        public static void Deploy(string install, string fontPath, string family, double scale, Action<string> log)
        {
            string csgoFonts = CsgoFontsDir(install);
            string coreFonts = CoreFontsDir(install);
            Directory.CreateDirectory(csgoFonts);
            Directory.CreateDirectory(coreFonts);

            string uiFont = UiFontPath(install);
            if (File.Exists(uiFont))
            {
                File.Delete(uiFont);
                log("已清理旧版 UI 字体索引文件（stratum2.uifont）");
            }

            foreach (string f in Directory.GetFiles(csgoFonts, "*.ttf"))
            {
                File.SetAttributes(f, FileAttributes.Normal);
                File.Delete(f);
                log("已移除旧字体文件：" + Path.GetFileName(f));
            }

            string safeFile = SanitizeFileName(family);
            string target = Path.Combine(csgoFonts, safeFile + ".ttf");
            File.Copy(fontPath, target, true);
            log("已部署字体文件：" + target);

            string escapedFamily = XmlEscape(family);
            string scaleText = scale.ToString("0.####", CultureInfo.InvariantCulture);
            string fontsConf = BuildFontsConf(escapedFamily, scaleText);
            string replConf = BuildReplConf(escapedFamily, scaleText);

            string fontsConfPath = Path.Combine(csgoFonts, "fonts.conf");
            string replConfPath = Path.Combine(coreFonts, "42-repl-global.conf");
            File.WriteAllText(fontsConfPath, fontsConf, new UTF8Encoding(false));
            log("已生成字体配置：" + fontsConfPath);
            File.WriteAllText(replConfPath, replConf, new UTF8Encoding(false));
            log("已生成全局字体映射：" + replConfPath);

            if (!File.Exists(target) || new FileInfo(target).Length == 0)
                throw new IOException("字体文件校验失败：目标文件不存在或大小为 0。");
            if (!File.Exists(fontsConfPath) || !File.Exists(replConfPath))
                throw new IOException("配置文件校验失败：必要的配置文件缺失。");
            log("校验完成，所有必要文件均已就绪。");
        }

        private static string BuildFontsConf(string escapedFamily, string scaleText)
        {
            string t = @"<?xml version='1.0'?>
<!DOCTYPE fontconfig SYSTEM 'fonts.dtd'>
<fontconfig>

	<dir prefix=""default"">../../csgo/panorama/fonts</dir>
	<dir>WINDOWSFONTDIR</dir>
	<dir>~/.fonts</dir>
	<dir>/usr/share/fonts</dir>
	<dir>/usr/local/share/fonts</dir>
	<dir prefix=""xdg"">fonts</dir>

	<fontpattern>Arial</fontpattern>
	<fontpattern>.uifont</fontpattern>
	<fontpattern>notosans</fontpattern>
	<fontpattern>notoserif</fontpattern>
	<fontpattern>notomono-regular</fontpattern>
	<fontpattern>__FAMILY__</fontpattern>
	<fontpattern>.ttf</fontpattern>
	<fontpattern>FONTFILENAME</fontpattern>
	
	<cachedir>WINDOWSTEMPDIR_FONTCONFIG_CACHE</cachedir>
	<cachedir>~/.fontconfig</cachedir>

	<!-- Vietnamese language support -->
	<match>
		<test name=""lang"">
			<string>vi-vn</string>
		</test>
		<test name=""family"" compare=""contains"">
			<string>Stratum2</string>
		</test>
		<test qual=""all"" name=""family"" compare=""not_contains"">
			<string>TF</string>
		</test>
		<test qual=""all"" name=""family"" compare=""not_contains"">
			<string>Mono</string>
		</test>
		<test qual=""all"" name=""family"" compare=""not_contains"">
			<string>ForceStratum2</string>
		</test>
		<edit name=""weight"" mode=""assign"">
			<if>
				<contains>
					<name>family</name>
					<string>Stratum2 Black</string>
				</contains>
				<int>210</int>
				<name>weight</name>
			</if>
		</edit>
		<edit name=""slant"" mode=""assign"">
			<if>
				<contains>
					<name>family</name>
					<string>Italic</string>
				</contains>
				<int>100</int>
				<name>slant</name>
			</if>
		</edit>
		<edit name=""pixelsize"" mode=""assign"">
			<if>
				<or>
					<contains>
						<name>family</name>
						<string>Condensed</string>
					</contains>
					<less_eq>
						<name>width</name>
						<int>75</int>
					</less_eq>
				</or>
				<times>
					<name>pixelsize</name>
					<double>0.7</double>
				</times>
				<times>
					<name>pixelsize</name>
					<double>0.9</double>
				</times>
			</if>
		</edit>
		<edit name=""family"" mode=""assign"" binding=""same"">
			<string>notosans</string>
		</edit>
	</match>

	<selectfont> 
		<rejectfont> 
			<pattern> 
				<patelt name=""fontformat"" > 
					<string>Type 1</string> 
				</patelt> 
			</pattern> 
		</rejectfont> 
	</selectfont> 

	<match target=""font"" >
		<edit name=""embeddedbitmap"" mode=""assign"">
			<bool>false</bool>
		</edit>
	</match>

	<match target=""pattern"" >
		<edit name=""prefer_outline"" mode=""assign"">
			<bool>true</bool>
		</edit>
	</match>

	<match target=""pattern"" >
		<edit name=""do_substitutions"" mode=""assign"">
			<bool>true</bool>
		</edit>
	</match>

	<match target=""font"">
		<edit name=""force_autohint"" mode=""assign"">
			<bool>false</bool>
		</edit>
	</match>

	<include>../../../core/panorama/fonts/conf.d</include>

	<!-- Adjust HUD font size (Money, Health, Ammo) -->
	<match target=""font"">
		<test name=""family"" compare=""contains"">
			<string>Stratum2</string>
		</test>
		<test name=""family"" compare=""contains"">
			<string>__FAMILY__</string>
		</test>
		<edit name=""pixelsize"" mode=""assign"">
			<times>
				<name>pixelsize</name>
				<double>__SCALE__</double>
			</times>
		</edit>
	</match>
	
	<!-- Custom fonts -->
	<match>
		<test name=""family"">
			<string>Stratum2</string>
		</test>
		<edit name=""family"" mode=""append"" binding=""strong"">
			<string>__FAMILY__</string>
		</edit>
	</match>
	
	<match>
		<test name=""family"">
			<string>Stratum2 Bold</string>
		</test>
		<edit name=""family"" mode=""append"" binding=""strong"">
			<string>__FAMILY__</string>
		</edit>
	</match>
	
	<match>
		<test name=""family"">
			<string>Arial</string>
		</test>
		<edit name=""family"" mode=""append"" binding=""strong"">
			<string>__FAMILY__</string>
		</edit>
	</match>
	
	<match>
		<test name=""family"">
			<string>Times New Roman</string>
		</test>
		<edit name=""family"" mode=""append"" binding=""strong"">
			<string>__FAMILY__</string>
		</edit>
	</match>
	
	<match>
		<test name=""family"">
			<string>Courier New</string>
		</test>
		<edit name=""family"" mode=""append"" binding=""strong"">
			<string>__FAMILY__</string>
		</edit>
	</match>

	<match>
		<test name=""family"">
			<string>notosans</string>
		</test>
		<edit name=""family"" mode=""append"" binding=""strong"">
			<string>__FAMILY__</string>
		</edit>
	</match>
	
	<match>
		<test name=""family"">
			<string>notoserif</string>
		</test>
		<edit name=""family"" mode=""append"" binding=""strong"">
			<string>__FAMILY__</string>
		</edit>
	</match>
	
	<match>
		<test name=""family"">
			<string>notomono-regular</string>
		</test>
		<edit name=""family"" mode=""append"" binding=""strong"">
			<string>__FAMILY__</string>
		</edit>
	</match>

	<!-- Custom fonts: catch-all for any Stratum2 variant (clan tag, nav bar, etc.) -->
	<match target=""pattern"">
		<test name=""family"" compare=""contains"">
			<string>Stratum2</string>
		</test>
		<edit name=""family"" mode=""assign"" binding=""strong"">
			<string>__FAMILY__</string>
		</edit>
	</match>

	<!-- Custom fonts: unconditional fallback, replace everything else -->
	<match target=""pattern"">
		<edit name=""family"" mode=""assign"" binding=""strong"">
			<string>__FAMILY__</string>
		</edit>
	</match>

</fontconfig>";
            return t.Replace("__FAMILY__", escapedFamily).Replace("__SCALE__", scaleText);
        }

        private static string BuildReplConf(string escapedFamily, string scaleText)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(@"<?xml version='1.0'?>
<!DOCTYPE fontconfig SYSTEM 'fonts.dtd'>
<fontconfig>

	<match target=""font"">
		<test name=""family"" compare=""contains""><string>Stratum2</string></test>
		<edit name=""pixelsize"" mode=""assign"">
			<times><name>pixelsize</name><double>__SCALE__</double></times>
		</edit>
	</match>
	<match target=""font"">
		<test name=""family"" compare=""contains""><string>__FAMILY__</string></test>
		<edit name=""pixelsize"" mode=""assign"">
			<times><name>pixelsize</name><double>__SCALE__</double></times>
		</edit>
	</match>
");

            string[] fonts = new string[]
            {
                "Stratum2",
                "Stratum2 Bold",
                "Arial",
                "Times New Roman",
                "Courier New",
                "notosans",
                "notoserif",
                "notomono-regular",
                "noto"
            };
            foreach (string f in fonts)
            {
                sb.Append(@"
	<match target=""font"">
		<test name=""family""><string>" + f + @"</string></test>
		<edit name=""family"" mode=""assign""><string>__FAMILY__</string></edit>
	</match>
	<match target=""pattern"">
		<test name=""family""><string>" + f + @"</string></test>
		<edit name=""family"" mode=""prepend"" binding=""strong""><string>__FAMILY__</string></edit>
	</match>");
            }

            sb.Append(@"
	<match target=""font"">
		<test name=""family"" compare=""contains""><string>Stratum2</string></test>
		<edit name=""family"" mode=""assign""><string>__FAMILY__</string></edit>
	</match>
	<match target=""pattern"">
		<test name=""family"" compare=""contains""><string>Stratum2</string></test>
		<edit name=""family"" mode=""assign"" binding=""strong""><string>__FAMILY__</string></edit>
	</match>

	<!-- Unconditional fallback: replace any remaining font request -->
	<match target=""pattern"">
		<edit name=""family"" mode=""assign"" binding=""strong""><string>__FAMILY__</string></edit>
	</match>
</fontconfig>");

            return sb.ToString().Replace("__FAMILY__", escapedFamily).Replace("__SCALE__", scaleText);
        }

        // ---------------------------------------------------------------- 还原

        public static void RestoreBackup(string install, string backupPath, Action<string> log)
        {
            if (string.IsNullOrEmpty(backupPath) || !File.Exists(backupPath))
                throw new FileNotFoundException("未找到备份文件：" + backupPath, backupPath);

            string csgoFonts = CsgoFontsDir(install);
            string coreFonts = CoreFontsDir(install);

            string staging = Path.Combine(Path.GetTempPath(), "cs2fc_restore_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(staging);
            try
            {
                bool hasReplConf = false;
                log("正在检查备份文件 " + Path.GetFileName(backupPath) + " …");

                using (FileStream fs = new FileStream(backupPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (ZipArchive zip = new ZipArchive(fs, ZipArchiveMode.Read))
                {
                    foreach (ZipArchiveEntry entry in zip.Entries)
                    {
                        string name = entry.FullName.Replace('\\', '/');
                        string sub;
                        string rel;
                        if (name.StartsWith("csgo_fonts/", StringComparison.Ordinal))
                        {
                            sub = "csgo_fonts";
                            rel = name.Substring("csgo_fonts/".Length);
                        }
                        else if (name.StartsWith("core_fonts/", StringComparison.Ordinal))
                        {
                            sub = "core_fonts";
                            rel = name.Substring("core_fonts/".Length);
                        }
                        else
                        {
                            continue;
                        }

                        if (rel.Length == 0 || name.EndsWith("/", StringComparison.Ordinal)) continue;
                        if (Path.IsPathRooted(rel) || rel.IndexOf(':') >= 0)
                            throw new InvalidDataException("备份包含不安全的路径：" + name);

                        string baseDir = Path.Combine(staging, sub);
                        string target = Path.GetFullPath(Path.Combine(baseDir, rel));
                        string baseFull = Path.GetFullPath(baseDir) + Path.DirectorySeparatorChar;
                        if (!target.StartsWith(baseFull, StringComparison.OrdinalIgnoreCase))
                            throw new InvalidDataException("备份包含不安全的路径：" + name);

                        Directory.CreateDirectory(Path.GetDirectoryName(target));
                        using (Stream es = entry.Open())
                        using (FileStream os = new FileStream(target, FileMode.Create, FileAccess.Write, FileShare.None))
                        {
                            es.CopyTo(os);
                        }
                        if (sub == "core_fonts" && string.Equals(rel, "42-repl-global.conf", StringComparison.Ordinal))
                            hasReplConf = true;
                    }
                }

                // 备份已完整解到临时目录，才开始改动游戏目录
                if (Directory.Exists(csgoFonts)) WipeDirectoryContents(csgoFonts);
                else Directory.CreateDirectory(csgoFonts);

                string stagedCsgo = Path.Combine(staging, "csgo_fonts");
                if (Directory.Exists(stagedCsgo)) CopyDirectory(stagedCsgo, csgoFonts, true);

                string stagedCore = Path.Combine(staging, "core_fonts");
                Directory.CreateDirectory(coreFonts);
                if (Directory.Exists(stagedCore)) CopyDirectory(stagedCore, coreFonts, true);

                string repl = Path.Combine(coreFonts, "42-repl-global.conf");
                if (!hasReplConf && File.Exists(repl))
                {
                    File.Delete(repl);
                    log("已清理自定义配置（42-repl-global.conf）");
                }

                log("游戏字体已还原。");
            }
            finally
            {
                try { if (Directory.Exists(staging)) Directory.Delete(staging, true); } catch { }
            }
        }
    }
}
