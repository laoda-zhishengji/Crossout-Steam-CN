using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace CrossoutSteamCN
{
    public static class PatchEngine
    {
        public const string OverrideEntryLine = "../../data/cn_lang.pk2";
        public const string AppVersion = "1.0.0";
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        public static string GetDefaultUserConfigPath()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Path.Combine(localAppData, @"Targem\Crossout\user_config.xml");
        }

        public static bool IsGameRunning()
        {
            try
            {
                Process[] procs = Process.GetProcessesByName("Crossout");
                if (procs != null && procs.Length > 0) return true;
                Process[] procsDx12 = Process.GetProcessesByName("Crossout-D3D12");
                return procsDx12 != null && procsDx12.Length > 0;
            }
            catch
            {
                return false;
            }
        }

        public static bool IsValidSteamCrossoutDir(string dir)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return false;
            return File.Exists(Path.Combine(dir, @"bin\win64\datasources.txt")) &&
                   File.Exists(Path.Combine(dir, @"data\gamedata.pk2")) &&
                   File.Exists(Path.Combine(dir, @"data\gamedata.index"));
        }

        public static bool IsValidCnCrossoutDir(string dir)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return false;
            return File.Exists(Path.Combine(dir, @"data\strings.pk2")) &&
                   File.Exists(Path.Combine(dir, @"data\strings.index")) &&
                   File.Exists(Path.Combine(dir, @"data_china\data_china.pk2"));
        }

        public static string DetectSteamCrossoutDir()
        {
            List<string> steamRoots = new List<string>();
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
                {
                    if (k != null)
                    {
                        string p = k.GetValue("SteamPath") as string;
                        if (!string.IsNullOrEmpty(p)) steamRoots.Add(p.Replace('/', '\\'));
                    }
                }
            }
            catch { }

            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Valve\Steam"))
                {
                    if (k != null)
                    {
                        string p = k.GetValue("InstallPath") as string;
                        if (!string.IsNullOrEmpty(p)) steamRoots.Add(p.Replace('/', '\\'));
                    }
                }
            }
            catch { }

            steamRoots.Add(@"C:\Program Files (x86)\Steam");

            HashSet<string> libraries = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < steamRoots.Count; i++)
            {
                string root = steamRoots[i];
                if (!Directory.Exists(root)) continue;
                libraries.Add(root);
                string vdf = Path.Combine(root, @"steamapps\libraryfolders.vdf");
                if (File.Exists(vdf))
                {
                    try
                    {
                        string text = File.ReadAllText(vdf, Encoding.UTF8);
                        MatchCollection mc = Regex.Matches(text, "\"path\"\\s+\"([^\"]+)\"");
                        for (int m = 0; m < mc.Count; m++)
                        {
                            string lib = mc[m].Groups[1].Value.Replace("\\\\", "\\");
                            libraries.Add(lib);
                        }
                    }
                    catch { }
                }
            }

            foreach (string lib in libraries)
            {
                string installDir = "Crossout";
                string acf = Path.Combine(lib, @"steamapps\appmanifest_386180.acf");
                if (File.Exists(acf))
                {
                    try
                    {
                        string acfText = File.ReadAllText(acf, Encoding.UTF8);
                        Match m = Regex.Match(acfText, "\"installdir\"\\s+\"([^\"]+)\"");
                        if (m.Success) installDir = m.Groups[1].Value;
                    }
                    catch { }
                }

                string candidate = Path.Combine(lib, @"steamapps\common\" + installDir);
                if (IsValidSteamCrossoutDir(candidate)) return candidate;

                string fallbackCandidate = Path.Combine(lib, @"steamapps\common\Crossout");
                if (IsValidSteamCrossoutDir(fallbackCandidate)) return fallbackCandidate;
            }

            return @"C:\Program Files (x86)\Steam\steamapps\common\Crossout";
        }

        public static string DetectCnCrossoutDir()
        {
            string[] candidates = new string[]
            {
                @"C:\Games\CrossOut",
                @"D:\Games\CrossOut",
                @"E:\Games\CrossOut",
                @"F:\Games\CrossOut",
                @"C:\CrossOut",
                @"D:\CrossOut",
                @"E:\CrossOut"
            };
            for (int i = 0; i < candidates.Length; i++)
            {
                if (IsValidCnCrossoutDir(candidates[i])) return candidates[i];
            }
            return string.Empty;
        }

        public static byte[] PatchConfigCfg(byte[] origBytes, out string summary)
        {
            string text;
            if (origBytes.Length >= 3 && origBytes[0] == 0xEF && origBytes[1] == 0xBB && origBytes[2] == 0xBF)
            {
                text = Encoding.UTF8.GetString(origBytes, 3, origBytes.Length - 3);
            }
            else
            {
                text = Encoding.UTF8.GetString(origBytes);
            }

            Regex rx = new Regex("(set\\s+cl_supportedLanguages\\s+\")([^\"]+)(\")");
            Match m = rx.Match(text);
            if (!m.Success)
            {
                throw new Exception("在 config.cfg 中未找到 cl_supportedLanguages 设置行，游戏结构可能已变更。");
            }

            string langsRaw = m.Groups[2].Value.Trim();
            string[] tokens = Regex.Split(langsRaw, "\\s+");
            List<string> langList = new List<string>(tokens.Length + 1);
            bool hasChinese = false;
            for (int i = 0; i < tokens.Length; i++)
            {
                if (tokens[i].Length == 0) continue;
                if (string.Equals(tokens[i], "chinese", StringComparison.OrdinalIgnoreCase))
                {
                    hasChinese = true;
                }
                langList.Add(tokens[i]);
            }

            if (!hasChinese)
            {
                int insertAt = -1;
                for (int i = 0; i < langList.Count; i++)
                {
                    if (string.Equals(langList[i], "english", StringComparison.OrdinalIgnoreCase))
                    {
                        insertAt = i + 1;
                        break;
                    }
                }
                if (insertAt >= 0) langList.Insert(insertAt, "chinese");
                else langList.Add("chinese");
            }

            string newLangs = string.Join(" ", langList.ToArray());
            string newLine = m.Groups[1].Value + newLangs + m.Groups[3].Value;
            string patched = text.Substring(0, m.Index) + newLine + text.Substring(m.Index + m.Length);
            summary = hasChinese ? "原生已包含 chinese，保持不变" : ("已解锁 chinese: \"" + newLangs + "\"");
            return Utf8NoBom.GetBytes(patched);
        }

        public static void ApplyPatch(string steamDir, string cnDir, bool mergeCnStrings, Action<string> log)
        {
            ApplyPatchInternal(steamDir, cnDir, mergeCnStrings, GetDefaultUserConfigPath(), true, log);
        }

        public static void ApplyPatchInternal(string steamDir, string cnDir, bool mergeCnStrings, string userConfigPath, bool checkRunning, Action<string> log)
        {
            Action<string> write = log ?? delegate (string s) { };

            if (!IsValidSteamCrossoutDir(steamDir))
            {
                throw new Exception("无效的 Steam 国际服目录（未找到 bin\\win64\\datasources.txt 或 data\\gamedata.pk2）：\r\n" + steamDir);
            }

            if (checkRunning && IsGameRunning())
            {
                throw new Exception("检测到 Crossout 正在运行，请先完全退出游戏后再执行汉化。");
            }

            string zstdErr;
            if (!Tgp2Archive.CheckZstdSupport(out zstdErr))
            {
                throw new Exception(zstdErr);
            }
            write("[检查] 系统 Zstd 压缩支持正常 (archiveint.dll)");

            string gamedataIdx = Path.Combine(steamDir, @"data\gamedata.index");
            string gamedataPk2 = Path.Combine(steamDir, @"data\gamedata.pk2");
            string dsPath = Path.Combine(steamDir, @"bin\win64\datasources.txt");
            string langBlkPath = Path.Combine(steamDir, "language.blk");
            string cnLangIdx = Path.Combine(steamDir, @"data\cn_lang.index");
            string cnLangPk2 = Path.Combine(steamDir, @"data\cn_lang.pk2");

            // 1. Extract & patch config.cfg
            Tgp2EntryResult cfgEntry = Tgp2Archive.ReadEntry(gamedataIdx, gamedataPk2, "config.cfg");
            if (cfgEntry == null) throw new Exception("在 gamedata.pk2 中未找到 config.cfg");
            string cfgSummary;
            byte[] patchedCfg = PatchConfigCfg(cfgEntry.Bytes, out cfgSummary);
            write("[配置] config.cfg: " + cfgSummary);

            List<Tgp2EntryData> entries = new List<Tgp2EntryData>();
            Tgp2EntryData cfgItem = new Tgp2EntryData();
            cfgItem.Name = "config.cfg";
            cfgItem.Data = patchedCfg;
            cfgItem.NameHash = cfgEntry.NameHash;
            entries.Add(cfgItem);

            // 2. Optionally merge CN strings
            if (mergeCnStrings)
            {
                if (!IsValidCnCrossoutDir(cnDir))
                {
                    write("[提示] 未找到有效的国服目录，跳过词条合并，仅使用国际服自带 99.7% 简中。");
                }
                else
                {
                    string steamStrIdx = Path.Combine(steamDir, @"data\strings.index");
                    string steamStrPk2 = Path.Combine(steamDir, @"data\strings.pk2");
                    string cnStrIdx = Path.Combine(cnDir, @"data\strings.index");
                    string cnStrPk2 = Path.Combine(cnDir, @"data\strings.pk2");
                    if (!File.Exists(steamStrIdx) || !File.Exists(steamStrPk2))
                    {
                        write("[提示] 国际服目录中未找到 strings.pk2，跳过词条合并。");
                    }
                    else
                    {
                        write("[词条] 正在读取国际服与国服的 strings/chinese/string.txt ...");
                        Tgp2EntryResult sZh = Tgp2Archive.ReadEntry(steamStrIdx, steamStrPk2, "strings/chinese/string.txt");
                        Tgp2EntryResult cZh = Tgp2Archive.ReadEntry(cnStrIdx, cnStrPk2, "strings/chinese/string.txt");
                        if (sZh == null || cZh == null)
                        {
                            write("[提示] 未能从封包中读取 strings/chinese/string.txt，跳过词条合并。");
                        }
                        else
                        {
                            MergeStats stats;
                            byte[] merged = StringMerger.MergeChineseStrings(sZh.Bytes, cZh.Bytes, out stats);
                            Tgp2EntryData strItem = new Tgp2EntryData();
                            strItem.Name = "strings/chinese/string.txt";
                            strItem.Data = merged;
                            strItem.NameHash = sZh.NameHash;
                            entries.Add(strItem);
                            write(string.Format("[词条] 合并完成：国际服 {0} 条 + 国服 {1} 条 -> 共 {2} 条（新增 {3}，润色 {4}，保留国际服独有 {5}）",
                                stats.SteamKeyCount, stats.CnKeyCount, stats.FinalKeyCount, stats.AddedFromCn, stats.UpdatedFromCn, stats.SteamOnlyKept));
                        }
                    }
                }
            }

            // 3. Write cn_lang.pk2 + cn_lang.index with round-trip verification
            try
            {
                write("[打包] 正在生成 data\\cn_lang.pk2 与 cn_lang.index 并执行逐字节回读校验...");
                Tgp2Archive.WriteArchive(cnLangIdx, cnLangPk2, entries);
                FileInfo pk2Info = new FileInfo(cnLangPk2);
                FileInfo idxInfo = new FileInfo(cnLangIdx);
                write(string.Format("[打包] 成功！cn_lang.pk2 ({0} 字节)，cn_lang.index ({1} 字节)，共 {2} 个文件，校验通过。",
                    pk2Info.Length, idxInfo.Length, entries.Count));

                // 4. Update live datasources.txt idempotently (update-safe)
                UpdateDatasourcesFile(dsPath, true);
                write("[配置] 已更新 datasources.txt（追加 " + OverrideEntryLine + "）");

                // 5. Write language.blk
                File.WriteAllText(langBlkPath, "language:t=\"Chinese\"", Utf8NoBom);
                write("[配置] 已更新 language.blk -> language:t=\"Chinese\"");

                // 6. Update user_config.xml if present
                if (!string.IsNullOrEmpty(userConfigPath) && File.Exists(userConfigPath))
                {
                    if (UpdateUserConfigLanguage(userConfigPath, "chinese"))
                    {
                        write("[配置] 已更新 user_config.xml -> cl_language=\"chinese\"");
                    }
                }
            }
            catch (UnauthorizedAccessException)
            {
                throw new Exception("写入游戏目录失败：权限不足。请右键本程序选择“以管理员身份运行”，或检查游戏目录是否只读。");
            }

            write("");
            write("=== 汉化完成！===");
            write("未修改任何官方核心文件（Crossout.exe / gamedata.pk2 / ui.pk2 / strings.pk2 均保持原样）。");
            write("现在可以直接从 Steam 启动《创世战车》体验原生简体中文 + 思源黑体。");
        }

        public static void RestoreOriginal(string steamDir, Action<string> log)
        {
            RestoreOriginalInternal(steamDir, GetDefaultUserConfigPath(), true, log);
        }

        public static void RestoreOriginalInternal(string steamDir, string userConfigPath, bool checkRunning, Action<string> log)
        {
            Action<string> write = log ?? delegate (string s) { };

            if (string.IsNullOrEmpty(steamDir) || !Directory.Exists(steamDir))
            {
                throw new Exception("游戏目录不存在：\r\n" + steamDir);
            }
            if (checkRunning && IsGameRunning())
            {
                throw new Exception("检测到 Crossout 正在运行，请先完全退出游戏后再执行还原。");
            }

            string dsPath = Path.Combine(steamDir, @"bin\win64\datasources.txt");
            string langBlkPath = Path.Combine(steamDir, "language.blk");
            string cnLangIdx = Path.Combine(steamDir, @"data\cn_lang.index");
            string cnLangPk2 = Path.Combine(steamDir, @"data\cn_lang.pk2");

            try
            {
                if (File.Exists(dsPath))
                {
                    UpdateDatasourcesFile(dsPath, false);
                    write("[还原] 已从 datasources.txt 移除 " + OverrideEntryLine);
                }

                if (File.Exists(cnLangPk2))
                {
                    File.Delete(cnLangPk2);
                    write("[还原] 已删除 data\\cn_lang.pk2");
                }
                if (File.Exists(cnLangIdx))
                {
                    File.Delete(cnLangIdx);
                    write("[还原] 已删除 data\\cn_lang.index");
                }

                if (File.Exists(langBlkPath))
                {
                    File.WriteAllText(langBlkPath, "language:t=\"English\"", Utf8NoBom);
                    write("[还原] 已恢复 language.blk -> language:t=\"English\"");
                }

                if (!string.IsNullOrEmpty(userConfigPath) && File.Exists(userConfigPath))
                {
                    if (UpdateUserConfigLanguage(userConfigPath, "english"))
                    {
                        write("[还原] 已恢复 user_config.xml -> cl_language=\"english\"");
                    }
                }
            }
            catch (UnauthorizedAccessException)
            {
                throw new Exception("还原游戏目录失败：权限不足。请右键本程序选择“以管理员身份运行”。");
            }

            write("");
            write("=== 已还原为官方原版状态 ===");
        }

        private static void UpdateDatasourcesFile(string dsPath, bool addEntry)
        {
            string raw = File.ReadAllText(dsPath, Utf8NoBom);
            if (raw.Length > 0 && raw[0] == '\uFEFF') raw = raw.Substring(1);
            string nl = raw.Contains("\r\n") ? "\r\n" : "\n";
            string[] lines = raw.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
            List<string> clean = new List<string>(lines.Length + 1);
            for (int i = 0; i < lines.Length; i++)
            {
                string l = lines[i];
                if (l.Length == 0) continue;
                if (string.Equals(l.Trim(), OverrideEntryLine, StringComparison.OrdinalIgnoreCase)) continue;
                clean.Add(l);
            }
            if (addEntry)
            {
                clean.Add(OverrideEntryLine);
            }
            string result = string.Join(nl, clean.ToArray()) + nl;
            File.WriteAllText(dsPath, result, Utf8NoBom);
        }

        private static bool UpdateUserConfigLanguage(string userConfigPath, string langValue)
        {
            string xml = File.ReadAllText(userConfigPath, Utf8NoBom);
            if (xml.Length > 0 && xml[0] == '\uFEFF') xml = xml.Substring(1);
            Regex rx = new Regex("(<cl_language\\s+val=\")([^\"]*)(\"\\s*/>)");
            if (!rx.IsMatch(xml)) return false;
            string updated = rx.Replace(xml, "${1}" + langValue + "${3}", 1);
            File.WriteAllText(userConfigPath, updated, Utf8NoBom);
            return true;
        }

        public static string GetStatusReport(string steamDir)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("=== Crossout Steam 简体中文状态报告 ===");
            sb.AppendLine("工具版本 : " + AppVersion);
            sb.AppendLine("国际服目录: " + steamDir + (IsValidSteamCrossoutDir(steamDir) ? " [有效]" : " [无效/未找到]"));

            string cnDir = DetectCnCrossoutDir();
            sb.AppendLine("国服目录  : " + (string.IsNullOrEmpty(cnDir) ? "未检测到（可选）" : cnDir + " [有效]"));
            sb.AppendLine("游戏运行中: " + (IsGameRunning() ? "是" : "否"));

            string zstdErr;
            bool zstdOk = Tgp2Archive.CheckZstdSupport(out zstdErr);
            sb.AppendLine("Zstd 支持 : " + (zstdOk ? "正常 (archiveint.dll)" : "异常 - " + zstdErr));

            if (Directory.Exists(steamDir))
            {
                string cnLangPk2 = Path.Combine(steamDir, @"data\cn_lang.pk2");
                string cnLangIdx = Path.Combine(steamDir, @"data\cn_lang.index");
                sb.AppendLine();
                sb.AppendLine("--- 覆盖包 (cn_lang) ---");
                if (File.Exists(cnLangPk2) && File.Exists(cnLangIdx))
                {
                    FileInfo p = new FileInfo(cnLangPk2);
                    FileInfo idx = new FileInfo(cnLangIdx);
                    sb.AppendLine(string.Format("已安装: cn_lang.pk2 ({0} 字节), cn_lang.index ({1} 字节)", p.Length, idx.Length));
                    try
                    {
                        List<Tgp2EntryInfo> items = Tgp2Archive.ListEntries(cnLangIdx);
                        for (int i = 0; i < items.Count; i++)
                        {
                            sb.AppendLine(string.Format("  - {0} ({1} 字节)", items[i].Name, items[i].UncompSize));
                        }
                        Tgp2EntryResult cfg = Tgp2Archive.ReadEntry(cnLangIdx, cnLangPk2, "config.cfg");
                        if (cfg != null)
                        {
                            string cfgTxt = Encoding.UTF8.GetString(cfg.Bytes);
                            bool hasCn = Regex.IsMatch(cfgTxt, "cl_supportedLanguages\\s+\"[^\"]*\\bchinese\\b[^\"]*\"", RegexOptions.IgnoreCase);
                            bool hasDiag = cfgTxt.Contains("[CN_PATCH]");
                            sb.AppendLine("  config.cfg 解锁 chinese : " + (hasCn ? "是" : "否"));
                            if (hasDiag) sb.AppendLine("  [提示] 当前为早期测试版 config.cfg（含调试 echo），重新点击“一键汉化”即可升级为纯净版。");
                        }
                    }
                    catch (Exception ex)
                    {
                        sb.AppendLine("  读取失败: " + ex.Message);
                    }
                }
                else
                {
                    sb.AppendLine("未安装");
                }

                string dsPath = Path.Combine(steamDir, @"bin\win64\datasources.txt");
                sb.AppendLine();
                sb.AppendLine("--- datasources.txt ---");
                if (File.Exists(dsPath))
                {
                    string[] lines = File.ReadAllText(dsPath, Utf8NoBom).Replace("\r\n", "\n").Split('\n');
                    int count = 0;
                    int foundIdx = -1;
                    for (int i = 0; i < lines.Length; i++)
                    {
                        if (lines[i].Trim().Length == 0) continue;
                        if (string.Equals(lines[i].Trim(), OverrideEntryLine, StringComparison.OrdinalIgnoreCase))
                        {
                            foundIdx = count;
                        }
                        count++;
                    }
                    sb.AppendLine(foundIdx >= 0
                        ? string.Format("已挂载 {0}（第 {1}/{2} 行）", OverrideEntryLine, foundIdx + 1, count)
                        : "未挂载 " + OverrideEntryLine);
                }
                else
                {
                    sb.AppendLine("未找到文件");
                }

                string langBlkPath = Path.Combine(steamDir, "language.blk");
                sb.AppendLine();
                sb.AppendLine("--- language.blk ---");
                sb.AppendLine(File.Exists(langBlkPath) ? File.ReadAllText(langBlkPath, Utf8NoBom).Trim() : "未找到文件");
            }

            string userCfg = GetDefaultUserConfigPath();
            sb.AppendLine();
            sb.AppendLine("--- user_config.xml ---");
            if (File.Exists(userCfg))
            {
                string xml = File.ReadAllText(userCfg, Utf8NoBom);
                Match m = Regex.Match(xml, "<cl_language\\s+val=\"[^\"]*\"\\s*/>");
                sb.AppendLine(m.Success ? m.Value : "未找到 cl_language 节点");
            }
            else
            {
                sb.AppendLine("未找到文件 (" + userCfg + ")");
            }

            return sb.ToString();
        }
    }
}
