using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace CrossoutSteamCN
{
    public class Tgp2EntryResult
    {
        public byte[] Bytes;
        public byte[] NameHash;
        public byte[] ContentHash;
        public uint EntryFlags;
    }

    public class Tgp2EntryData
    {
        public string Name;
        public byte[] Data;
        public byte[] NameHash;
    }

    public class Tgp2EntryInfo
    {
        public string Name;
        public ulong UncompSize;
        public uint EntryFlags;
    }

    public static class Tgp2Archive
    {
        // --- libarchive read bindings (C:\Windows\System32\archiveint.dll) ---
        [DllImport("archiveint.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr archive_read_new();
        [DllImport("archiveint.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int archive_read_support_filter_zstd(IntPtr a);
        [DllImport("archiveint.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int archive_read_support_format_raw(IntPtr a);
        [DllImport("archiveint.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int archive_read_open_memory(IntPtr a, byte[] buff, UIntPtr size);
        [DllImport("archiveint.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int archive_read_next_header(IntPtr a, out IntPtr entry);
        [DllImport("archiveint.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr archive_read_data(IntPtr a, byte[] buff, UIntPtr len);
        [DllImport("archiveint.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int archive_read_free(IntPtr a);

        // --- libarchive write bindings ---
        [DllImport("archiveint.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr archive_write_new();
        [DllImport("archiveint.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int archive_write_add_filter_zstd(IntPtr a);
        [DllImport("archiveint.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int archive_write_set_format_raw(IntPtr a);
        [DllImport("archiveint.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int archive_write_set_bytes_per_block(IntPtr a, int bytesPerBlock);
        [DllImport("archiveint.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int archive_write_set_bytes_in_last_block(IntPtr a, int bytesInLastBlock);
        [DllImport("archiveint.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int archive_write_open_memory(IntPtr a, IntPtr buffer, UIntPtr buffSize, out UIntPtr used);
        [DllImport("archiveint.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int archive_write_header(IntPtr a, IntPtr entry);
        [DllImport("archiveint.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr archive_write_data(IntPtr a, byte[] data, UIntPtr size);
        [DllImport("archiveint.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int archive_write_close(IntPtr a);
        [DllImport("archiveint.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int archive_write_free(IntPtr a);
        [DllImport("archiveint.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr archive_entry_new();
        [DllImport("archiveint.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void archive_entry_set_pathname(IntPtr entry, string path);
        [DllImport("archiveint.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void archive_entry_set_size(IntPtr entry, long size);
        [DllImport("archiveint.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void archive_entry_set_filetype(IntPtr entry, uint type);
        [DllImport("archiveint.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void archive_entry_free(IntPtr entry);
        [DllImport("archiveint.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr archive_error_string(IntPtr a);

        private const uint AE_IFREG = 0x8000;
        private const uint TGP2_VERSION = 5;
        private const uint TGP2_BLOCK_SIZE = 0x20000; // 131072 bytes (128 KB)

        private static string GetArchiveError(IntPtr a)
        {
            IntPtr p = archive_error_string(a);
            if (p == IntPtr.Zero) return "unknown error";
            return Marshal.PtrToStringAnsi(p);
        }

        public static bool CheckZstdSupport(out string error)
        {
            try
            {
                byte[] sample = Encoding.UTF8.GetBytes("CrossoutSteamCN Zstd round-trip probe 1234567890");
                byte[] comp = ZstdCompress(sample);
                byte[] decomp = ZstdDecompress(comp);
                if (decomp.Length != sample.Length)
                {
                    error = "系统 archiveint.dll Zstd 回读长度不一致，请确认 Windows 已更新到最新版本。";
                    return false;
                }
                for (int i = 0; i < sample.Length; i++)
                {
                    if (decomp[i] != sample[i])
                    {
                        error = "系统 archiveint.dll Zstd 回读数据不一致。";
                        return false;
                    }
                }
                error = null;
                return true;
            }
            catch (DllNotFoundException)
            {
                error = "未找到系统组件 archiveint.dll。本工具需要包含 libarchive + libzstd 的 Windows 10 (1903+) 或 Windows 11。";
                return false;
            }
            catch (EntryPointNotFoundException ex)
            {
                error = "当前系统的 archiveint.dll 不支持 Zstd 压缩接口 (" + ex.Message + ")，请更新 Windows 系统后再试。";
                return false;
            }
            catch (Exception ex)
            {
                error = "检查系统 Zstd 压缩支持失败: " + ex.Message;
                return false;
            }
        }

        public static byte[] ZstdDecompress(byte[] src)
        {
            IntPtr a = archive_read_new();
            if (a == IntPtr.Zero) throw new Exception("archive_read_new failed");
            try
            {
                int r = archive_read_support_filter_zstd(a);
                if (r != 0) throw new Exception("archive_read_support_filter_zstd failed: " + r + " (" + GetArchiveError(a) + ")");
                r = archive_read_support_format_raw(a);
                if (r != 0) throw new Exception("archive_read_support_format_raw failed: " + r + " (" + GetArchiveError(a) + ")");
                r = archive_read_open_memory(a, src, (UIntPtr)src.Length);
                if (r != 0) throw new Exception("archive_read_open_memory failed: " + r + " (" + GetArchiveError(a) + ")");
                IntPtr entry;
                r = archive_read_next_header(a, out entry);
                if (r != 0) throw new Exception("archive_read_next_header failed: " + r + " (" + GetArchiveError(a) + ")");
                using (MemoryStream ms = new MemoryStream())
                {
                    byte[] tmp = new byte[131072];
                    while (true)
                    {
                        int n = (int)archive_read_data(a, tmp, (UIntPtr)tmp.Length);
                        if (n < 0) throw new Exception("archive_read_data failed: " + n + " (" + GetArchiveError(a) + ")");
                        if (n == 0) break;
                        ms.Write(tmp, 0, n);
                    }
                    return ms.ToArray();
                }
            }
            finally
            {
                archive_read_free(a);
            }
        }

        public static byte[] ZstdCompress(byte[] src)
        {
            IntPtr a = archive_write_new();
            if (a == IntPtr.Zero) throw new Exception("archive_write_new failed");
            IntPtr entry = IntPtr.Zero;
            int cap = src.Length + 65536;
            byte[] outBuf = new byte[cap];
            GCHandle pin = GCHandle.Alloc(outBuf, GCHandleType.Pinned);
            try
            {
                int r = archive_write_add_filter_zstd(a);
                if (r != 0) throw new Exception("archive_write_add_filter_zstd failed: " + r + " (" + GetArchiveError(a) + ")");
                r = archive_write_set_format_raw(a);
                if (r != 0) throw new Exception("archive_write_set_format_raw failed: " + r + " (" + GetArchiveError(a) + ")");
                r = archive_write_set_bytes_per_block(a, 0);
                if (r != 0) throw new Exception("archive_write_set_bytes_per_block failed: " + r + " (" + GetArchiveError(a) + ")");
                r = archive_write_set_bytes_in_last_block(a, 1);
                if (r != 0) throw new Exception("archive_write_set_bytes_in_last_block failed: " + r + " (" + GetArchiveError(a) + ")");

                UIntPtr used = UIntPtr.Zero;
                r = archive_write_open_memory(a, pin.AddrOfPinnedObject(), (UIntPtr)cap, out used);
                if (r != 0) throw new Exception("archive_write_open_memory failed: " + r + " (" + GetArchiveError(a) + ")");

                entry = archive_entry_new();
                if (entry == IntPtr.Zero) throw new Exception("archive_entry_new failed");
                archive_entry_set_pathname(entry, "data");
                archive_entry_set_size(entry, src.Length);
                archive_entry_set_filetype(entry, AE_IFREG);

                r = archive_write_header(a, entry);
                if (r != 0) throw new Exception("archive_write_header failed: " + r + " (" + GetArchiveError(a) + ")");

                if (src.Length > 0)
                {
                    int written = (int)archive_write_data(a, src, (UIntPtr)src.Length);
                    if (written != src.Length)
                    {
                        throw new Exception("archive_write_data short write: " + written + "/" + src.Length + " (" + GetArchiveError(a) + ")");
                    }
                }

                r = archive_write_close(a);
                if (r != 0) throw new Exception("archive_write_close failed: " + r + " (" + GetArchiveError(a) + ")");

                int usedLen = (int)used.ToUInt64();
                if (usedLen < 4 || outBuf[0] != 0x28 || outBuf[1] != 0xB5 || outBuf[2] != 0x2F || outBuf[3] != 0xFD)
                {
                    throw new Exception("Compressed output does not start with Zstd magic (len=" + usedLen + ")");
                }

                byte[] result = new byte[usedLen];
                Array.Copy(outBuf, 0, result, 0, usedLen);
                return result;
            }
            finally
            {
                if (entry != IntPtr.Zero) archive_entry_free(entry);
                archive_write_free(a);
                if (pin.IsAllocated) pin.Free();
            }
        }

        private static void ParseIndexTables(byte[] idx, out uint cnt, out uint blkSize, out byte[] namesDec, out byte[] metaDec, out int[] blkCompSizes)
        {
            if (idx.Length < 0x70) throw new Exception("TGP2 索引文件过小");
            string magic = Encoding.ASCII.GetString(idx, 0, 4);
            if (magic != "TGP2") throw new Exception("无效的封包魔数: " + magic);
            uint ver = BitConverter.ToUInt32(idx, 4);
            if (ver != TGP2_VERSION) throw new Exception("不支持的 TGP2 版本: " + ver);

            cnt = BitConverter.ToUInt32(idx, 8);
            blkSize = BitConverter.ToUInt32(idx, 12);
            int namesComp = BitConverter.ToInt32(idx, 0x6C);

            byte[] namesSlice = new byte[namesComp];
            Array.Copy(idx, 0x70, namesSlice, 0, namesComp);
            namesDec = ZstdDecompress(namesSlice);

            int off = 0x70 + namesComp;
            int metaComp = BitConverter.ToInt32(idx, off);
            off += 4;
            byte[] metaSlice = new byte[metaComp];
            Array.Copy(idx, off, metaSlice, 0, metaComp);
            metaDec = ZstdDecompress(metaSlice);

            int blkOff = off + metaComp;
            int blkBytes = BitConverter.ToInt32(idx, blkOff);
            blkOff += 4;
            int numBlks = blkBytes / 3;
            blkCompSizes = new int[numBlks];
            for (int i = 0; i < numBlks; i++)
            {
                int p = blkOff + i * 3;
                blkCompSizes[i] = idx[p] | (idx[p + 1] << 8) | (idx[p + 2] << 16);
            }
        }

        public static List<Tgp2EntryInfo> ListEntries(string indexPath)
        {
            byte[] idx = File.ReadAllBytes(indexPath);
            uint cnt;
            uint blkSize;
            byte[] namesDec;
            byte[] metaDec;
            int[] blkCompSizes;
            ParseIndexTables(idx, out cnt, out blkSize, out namesDec, out metaDec, out blkCompSizes);

            List<Tgp2EntryInfo> list = new List<Tgp2EntryInfo>((int)cnt);
            for (int i = 0; i < (int)cnt; i++)
            {
                int b = i * 64;
                Tgp2EntryInfo info = new Tgp2EntryInfo();
                info.UncompSize = BitConverter.ToUInt64(metaDec, b + 0);
                ulong nameOff = BitConverter.ToUInt64(metaDec, b + 16);
                uint nameLen = BitConverter.ToUInt32(metaDec, b + 24);
                info.EntryFlags = BitConverter.ToUInt32(metaDec, b + 56);
                info.Name = Encoding.UTF8.GetString(namesDec, (int)nameOff, (int)nameLen);
                list.Add(info);
            }
            return list;
        }

        public static Tgp2EntryResult ReadEntry(string indexPath, string pk2Path, string targetName)
        {
            byte[] idx = File.ReadAllBytes(indexPath);
            uint cnt;
            uint blkSize;
            byte[] namesDec;
            byte[] metaDec;
            int[] blkCompSizes;
            ParseIndexTables(idx, out cnt, out blkSize, out namesDec, out metaDec, out blkCompSizes);

            for (int i = 0; i < (int)cnt; i++)
            {
                int b = i * 64;
                ulong uncompSize = BitConverter.ToUInt64(metaDec, b + 0);
                ulong pk2Offset = BitConverter.ToUInt64(metaDec, b + 8);
                ulong nameOff = BitConverter.ToUInt64(metaDec, b + 16);
                uint nameLen = BitConverter.ToUInt32(metaDec, b + 24);
                uint firstBlk = BitConverter.ToUInt32(metaDec, b + 28);
                uint entryFlags = BitConverter.ToUInt32(metaDec, b + 56);
                string name = Encoding.UTF8.GetString(namesDec, (int)nameOff, (int)nameLen);

                if (string.Equals(name, targetName, StringComparison.OrdinalIgnoreCase))
                {
                    byte[] nameHash = new byte[8];
                    Array.Copy(metaDec, b + 32, nameHash, 0, 8);
                    byte[] contentHash = new byte[16];
                    Array.Copy(metaDec, b + 40, contentHash, 0, 16);

                    int blocksNeeded = (uncompSize == 0) ? 0 : (int)((uncompSize + blkSize - 1) / blkSize);
                    using (FileStream fs = File.OpenRead(pk2Path))
                    using (MemoryStream ms = new MemoryStream((int)uncompSize))
                    {
                        fs.Seek((long)pk2Offset, SeekOrigin.Begin);
                        for (int k = 0; k < blocksNeeded; k++)
                        {
                            int cs = blkCompSizes[firstBlk + k];
                            byte[] buf = new byte[cs];
                            int read = 0;
                            while (read < cs)
                            {
                                int n = fs.Read(buf, read, cs - read);
                                if (n <= 0) throw new Exception("读取封包时遇到意外 EOF: " + pk2Path);
                                read += n;
                            }
                            if (entryFlags != 0 && cs >= 4 && buf[0] == 0x28 && buf[1] == 0xB5 && buf[2] == 0x2F && buf[3] == 0xFD)
                            {
                                byte[] dec = ZstdDecompress(buf);
                                ms.Write(dec, 0, dec.Length);
                            }
                            else
                            {
                                ms.Write(buf, 0, buf.Length);
                            }
                        }
                        byte[] arr = ms.ToArray();
                        if ((ulong)arr.Length > uncompSize) Array.Resize(ref arr, (int)uncompSize);
                        Tgp2EntryResult res = new Tgp2EntryResult();
                        res.Bytes = arr;
                        res.NameHash = nameHash;
                        res.ContentHash = contentHash;
                        res.EntryFlags = entryFlags;
                        return res;
                    }
                }
            }
            return null;
        }

        public static void WriteArchive(string indexPath, string pk2Path, List<Tgp2EntryData> entries)
        {
            if (entries == null || entries.Count == 0) throw new Exception("封包条目列表不能为空");

            List<Tgp2EntryData> sorted = new List<Tgp2EntryData>(entries);
            sorted.Sort(delegate (Tgp2EntryData a, Tgp2EntryData b)
            {
                return string.CompareOrdinal(a.Name, b.Name);
            });

            List<int> allBlockSizes = new List<int>();
            byte[] pk2Bytes;
            byte[] namesRaw;
            byte[] metaRaw = new byte[sorted.Count * 64];

            using (MemoryStream pk2Stream = new MemoryStream())
            using (MemoryStream namesStream = new MemoryStream())
            using (MD5 md5 = MD5.Create())
            {
                for (int i = 0; i < sorted.Count; i++)
                {
                    Tgp2EntryData item = sorted[i];
                    if (item.NameHash == null || item.NameHash.Length != 8)
                    {
                        throw new Exception("条目缺少有效的 8 字节 NameHash: " + item.Name);
                    }
                    byte[] data = item.Data ?? new byte[0];

                    ulong pk2Offset = (ulong)pk2Stream.Position;
                    uint firstBlock = (uint)allBlockSizes.Count;
                    int numBlocks = (data.Length == 0) ? 0 : (int)(((long)data.Length + TGP2_BLOCK_SIZE - 1) / TGP2_BLOCK_SIZE);

                    for (int k = 0; k < numBlocks; k++)
                    {
                        int chunkOff = (int)(k * TGP2_BLOCK_SIZE);
                        int chunkLen = Math.Min((int)TGP2_BLOCK_SIZE, data.Length - chunkOff);
                        byte[] chunk = new byte[chunkLen];
                        Array.Copy(data, chunkOff, chunk, 0, chunkLen);
                        byte[] comp = ZstdCompress(chunk);
                        if (comp.Length > 0xFFFFFF) throw new Exception("压缩块超出 24 位长度上限");
                        allBlockSizes.Add(comp.Length);
                        pk2Stream.Write(comp, 0, comp.Length);
                    }

                    byte[] nameBytes = Encoding.UTF8.GetBytes(item.Name);
                    if (nameBytes.Length > ushort.MaxValue) throw new Exception("文件名过长: " + item.Name);
                    byte[] lenBytes = BitConverter.GetBytes((ushort)nameBytes.Length);
                    namesStream.Write(lenBytes, 0, 2);
                    ulong nameOff = (ulong)namesStream.Position;
                    namesStream.Write(nameBytes, 0, nameBytes.Length);
                    namesStream.WriteByte(0);

                    byte[] contentHash = md5.ComputeHash(data);
                    int m = i * 64;
                    Array.Copy(BitConverter.GetBytes((ulong)data.Length), 0, metaRaw, m + 0, 8);
                    Array.Copy(BitConverter.GetBytes(pk2Offset), 0, metaRaw, m + 8, 8);
                    Array.Copy(BitConverter.GetBytes(nameOff), 0, metaRaw, m + 16, 8);
                    Array.Copy(BitConverter.GetBytes((uint)nameBytes.Length), 0, metaRaw, m + 24, 4);
                    Array.Copy(BitConverter.GetBytes(firstBlock), 0, metaRaw, m + 28, 4);
                    Array.Copy(item.NameHash, 0, metaRaw, m + 32, 8);
                    Array.Copy(contentHash, 0, metaRaw, m + 40, 16);
                    Array.Copy(BitConverter.GetBytes((uint)1), 0, metaRaw, m + 56, 4);
                    Array.Copy(BitConverter.GetBytes((uint)0), 0, metaRaw, m + 60, 4);
                }

                pk2Bytes = pk2Stream.ToArray();
                namesRaw = namesStream.ToArray();
            }

            byte[] namesComp = ZstdCompress(namesRaw);
            byte[] metaComp = ZstdCompress(metaRaw);
            byte[] pk2Sha512;
            using (SHA512 sha = SHA512.Create())
            {
                pk2Sha512 = sha.ComputeHash(pk2Bytes);
            }

            byte[] idxBytes;
            using (MemoryStream idxStream = new MemoryStream())
            using (BinaryWriter bw = new BinaryWriter(idxStream))
            {
                bw.Write(Encoding.ASCII.GetBytes("TGP2"));
                bw.Write((uint)TGP2_VERSION);
                bw.Write((uint)sorted.Count);
                bw.Write((uint)TGP2_BLOCK_SIZE);
                bw.Write((uint)0);
                bw.Write(new byte[12]);
                bw.Write((ulong)pk2Bytes.Length);
                bw.Write(pk2Sha512);
                bw.Write((uint)namesRaw.Length);
                bw.Write((uint)namesComp.Length);
                bw.Write(namesComp);
                bw.Write((uint)metaComp.Length);
                bw.Write(metaComp);
                bw.Write((uint)(allBlockSizes.Count * 3));
                for (int k = 0; k < allBlockSizes.Count; k++)
                {
                    int s = allBlockSizes[k];
                    bw.Write((byte)(s & 0xFF));
                    bw.Write((byte)((s >> 8) & 0xFF));
                    bw.Write((byte)((s >> 16) & 0xFF));
                }
                bw.Flush();
                idxBytes = idxStream.ToArray();
            }

            string pk2Dir = Path.GetDirectoryName(pk2Path);
            if (!string.IsNullOrEmpty(pk2Dir)) Directory.CreateDirectory(pk2Dir);
            string idxDir = Path.GetDirectoryName(indexPath);
            if (!string.IsNullOrEmpty(idxDir)) Directory.CreateDirectory(idxDir);

            // Write atomically via temp file replacement
            string tmpPk2 = pk2Path + ".tmp";
            string tmpIdx = indexPath + ".tmp";
            File.WriteAllBytes(tmpPk2, pk2Bytes);
            File.WriteAllBytes(tmpIdx, idxBytes);

            // Mandatory round-trip read-back verification on temp files before replacing
            for (int i = 0; i < sorted.Count; i++)
            {
                Tgp2EntryData item = sorted[i];
                byte[] expected = item.Data ?? new byte[0];
                Tgp2EntryResult verify = ReadEntry(tmpIdx, tmpPk2, item.Name);
                if (verify == null)
                {
                    TryDelete(tmpPk2);
                    TryDelete(tmpIdx);
                    throw new Exception("封包回读校验失败，未找到条目: " + item.Name);
                }
                if (verify.Bytes.Length != expected.Length)
                {
                    TryDelete(tmpPk2);
                    TryDelete(tmpIdx);
                    throw new Exception(string.Format("封包回读校验失败 ({0}): 长度不一致 {1} != {2}", item.Name, verify.Bytes.Length, expected.Length));
                }
                for (int b = 0; b < expected.Length; b++)
                {
                    if (verify.Bytes[b] != expected[b])
                    {
                        TryDelete(tmpPk2);
                        TryDelete(tmpIdx);
                        throw new Exception(string.Format("封包回读校验失败 ({0}): 偏移 {1} 字节不一致", item.Name, b));
                    }
                }
            }

            if (File.Exists(pk2Path)) File.Delete(pk2Path);
            if (File.Exists(indexPath)) File.Delete(indexPath);
            File.Move(tmpPk2, pk2Path);
            File.Move(tmpIdx, indexPath);
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch
            {
            }
        }
    }
}
