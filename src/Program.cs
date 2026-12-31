using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace CrossoutSteamCN
{
    static class Program
    {
        private const int ATTACH_PARENT_PROCESS = -1;
        private const int STD_OUTPUT_HANDLE = -11;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool AttachConsole(int dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr GetStdHandle(int nStdHandle);

        [STAThread]
        static int Main(string[] args)
        {
            if (args != null && args.Length > 0)
            {
                return RunCli(args);
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
            return 0;
        }

        private static int RunCli(string[] args)
        {
            bool attached = false;
            try
            {
                IntPtr stdOut = GetStdHandle(STD_OUTPUT_HANDLE);
                if (stdOut == IntPtr.Zero)
                {
                    attached = AttachConsole(ATTACH_PARENT_PROCESS);
                }
            }
            catch
            {
            }

            try
            {
                if (Console.IsOutputRedirected)
                {
                    StreamWriter utf8Writer = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false));
                    utf8Writer.AutoFlush = true;
                    Console.SetOut(utf8Writer);
                }
                else
                {
                    Console.OutputEncoding = Encoding.UTF8;
                }
            }
            catch
            {
                try
                {
                    StreamWriter fallback = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false));
                    fallback.AutoFlush = true;
                    Console.SetOut(fallback);
                }
                catch { }
            }

            try
            {
                string mode = null;
                string steamDir = null;
                string cnDir = null;
                bool mergeCn = false;

                for (int i = 0; i < args.Length; i++)
                {
                    string a = args[i];
                    if (a == "--apply") mode = "apply";
                    else if (a == "--restore") mode = "restore";
                    else if (a == "--status") mode = "status";
                    else if (a == "--merge-cn") mergeCn = true;
                    else if (a == "--steam-dir" && i + 1 < args.Length) steamDir = args[++i];
                    else if (a == "--cn-dir" && i + 1 < args.Length) cnDir = args[++i];
                    else if (a == "--help" || a == "-h" || a == "/?") mode = "help";
                    else
                    {
                        Console.WriteLine("未知参数: " + a);
                        PrintHelp();
                        return 1;
                    }
                }

                if (mode == null || mode == "help")
                {
                    PrintHelp();
                    return mode == "help" ? 0 : 1;
                }

                if (string.IsNullOrEmpty(steamDir)) steamDir = PatchEngine.DetectSteamCrossoutDir();
                if (string.IsNullOrEmpty(cnDir)) cnDir = PatchEngine.DetectCnCrossoutDir();

                if (mode == "status")
                {
                    Console.WriteLine(PatchEngine.GetStatusReport(steamDir));
                    return 0;
                }
                if (mode == "apply")
                {
                    PatchEngine.ApplyPatch(steamDir, cnDir, mergeCn, delegate (string msg)
                    {
                        Console.WriteLine(msg);
                    });
                    return 0;
                }
                if (mode == "restore")
                {
                    PatchEngine.RestoreOriginal(steamDir, delegate (string msg)
                    {
                        Console.WriteLine(msg);
                    });
                    return 0;
                }

                return 1;
            }
            catch (Exception ex)
            {
                Console.WriteLine("[错误] " + ex.Message);
                return 1;
            }
            finally
            {
                try { Console.Out.Flush(); } catch { }
                if (attached)
                {
                    try { Console.WriteLine(); } catch { }
                }
            }
        }

        private static void PrintHelp()
        {
            Console.WriteLine("CrossoutSteamCN v" + PatchEngine.AppVersion + " - 创世战车 Steam 国际服原生简体中文工具");
            Console.WriteLine("用法（不带参数直接启动图形界面）：");
            Console.WriteLine("  CrossoutSteamCN.exe --apply [--steam-dir <目录>] [--merge-cn] [--cn-dir <目录>]");
            Console.WriteLine("  CrossoutSteamCN.exe --restore [--steam-dir <目录>]");
            Console.WriteLine("  CrossoutSteamCN.exe --status [--steam-dir <目录>]");
            Console.WriteLine("  CrossoutSteamCN.exe --help");
        }
    }
}
