using System;
using System.Collections.Generic;
using System.Text;

namespace CrossoutSteamCN
{
    public class MergeStats
    {
        public int SteamKeyCount;
        public int CnKeyCount;
        public int FinalKeyCount;
        public int AddedFromCn;
        public int UpdatedFromCn;
        public int SteamOnlyKept;
    }

    public static class StringMerger
    {
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        public static string DecodeStringFile(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0) return string.Empty;
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            {
                return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
            }
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            {
                return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
            }
            return Encoding.UTF8.GetString(bytes);
        }

        public static byte[] MergeChineseStrings(byte[] steamZhBytes, byte[] cnZhBytes, out MergeStats stats)
        {
            string steamText = DecodeStringFile(steamZhBytes);
            string cnText = DecodeStringFile(cnZhBytes);

            string[] steamLines = SplitLines(steamText);
            string[] cnLines = SplitLines(cnText);

            // Preserve CN key order when appending new entries
            Dictionary<string, string> cnMap = new Dictionary<string, string>(StringComparer.Ordinal);
            List<string> cnOrder = new List<string>();
            for (int i = 0; i < cnLines.Length; i++)
            {
                string line = cnLines[i];
                int tab = line.IndexOf('\t');
                if (tab > 0)
                {
                    string key = line.Substring(0, tab);
                    string val = line.Substring(tab + 1);
                    if (!cnMap.ContainsKey(key))
                    {
                        cnOrder.Add(key);
                    }
                    cnMap[key] = val;
                }
            }

            List<string> outLines = new List<string>(steamLines.Length + 512);
            HashSet<string> seenSteamKeys = new HashSet<string>(StringComparer.Ordinal);

            int updated = 0;
            int steamOnly = 0;
            for (int i = 0; i < steamLines.Length; i++)
            {
                string line = steamLines[i];
                if (line.Length == 0)
                {
                    // Drop trailing empty lines from SplitLines; preserve interior blank lines only
                    if (i < steamLines.Length - 1) outLines.Add(string.Empty);
                    continue;
                }
                int tab = line.IndexOf('\t');
                if (tab > 0)
                {
                    string key = line.Substring(0, tab);
                    string steamVal = line.Substring(tab + 1);
                    seenSteamKeys.Add(key);

                    string cnVal;
                    if (cnMap.TryGetValue(key, out cnVal))
                    {
                        if (!string.Equals(steamVal, cnVal, StringComparison.Ordinal))
                        {
                            updated++;
                            outLines.Add(key + "\t" + cnVal);
                        }
                        else
                        {
                            outLines.Add(line);
                        }
                    }
                    else
                    {
                        steamOnly++;
                        outLines.Add(line);
                    }
                }
                else
                {
                    outLines.Add(line);
                }
            }

            int added = 0;
            for (int i = 0; i < cnOrder.Count; i++)
            {
                string key = cnOrder[i];
                if (!seenSteamKeys.Contains(key))
                {
                    outLines.Add(key + "\t" + cnMap[key]);
                    added++;
                }
            }

            stats = new MergeStats();
            stats.SteamKeyCount = seenSteamKeys.Count;
            stats.CnKeyCount = cnMap.Count;
            stats.FinalKeyCount = seenSteamKeys.Count + added;
            stats.AddedFromCn = added;
            stats.UpdatedFromCn = updated;
            stats.SteamOnlyKept = steamOnly;

            StringBuilder sb = new StringBuilder(Math.Max(steamText.Length, cnText.Length) + 16384);
            for (int i = 0; i < outLines.Count; i++)
            {
                sb.Append(outLines[i]);
                sb.Append("\r\n");
            }
            return Utf8NoBom.GetBytes(sb.ToString());
        }

        private static string[] SplitLines(string text)
        {
            if (string.IsNullOrEmpty(text)) return new string[0];
            return text.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
        }
    }
}
