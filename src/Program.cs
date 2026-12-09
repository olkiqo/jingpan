using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace JingPan
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (args != null && args.Length > 0)
            {
                if (RunCommandLine(args)) return;
            }

            Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
            {
                Log.Error("Unhandled UI exception: " + e.Exception);
                try
                {
                    InfoDialog d = new InfoDialog("程序遇到问题", "操作没有完成",
                        e.Exception.Message + "\r\n\r\n详细信息已写入日志。");
                    d.ShowDialog();
                }
                catch { }
            };
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
            {
                Log.Error("Unhandled exception: " + e.ExceptionObject);
            };

            bool created;
            using (Mutex mutex = new Mutex(true, "JingPan_CleanSweep_SingleInstance", out created))
            {
                if (!created)
                {
                    MessageBox.Show("净界已经在运行。", "净界", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                Application.Run(new MainForm());
            }
        }

        private static bool RunCommandLine(string[] args)
        {
            try { Console.OutputEncoding = Encoding.UTF8; } catch { }
            string cmd = args[0].ToLowerInvariant();
            if (cmd == "--elevated-clean")
            {
                string plan = args.Length > 1 ? args[1] : null;
                string result = args.Length > 2 ? args[2] : null;
                if (!string.IsNullOrEmpty(plan) && !string.IsNullOrEmpty(result))
                    Cleaner.RunPlan(plan, result);
                return true;
            }
            if (cmd == "--version" || cmd == "-v")
            {
                Console.WriteLine(AppInfo.Name + " v" + AppInfo.Version + "  ·  作者 " + AppInfo.Author);
                Console.WriteLine(AppInfo.Copyright);
                Console.WriteLine(AppInfo.LicenseLine2);
                return true;
            }
            if (cmd == "--scan" || cmd == "--scan-json")
            {
                string outFile = null;
                for (int i = 1; i < args.Length; i++)
                {
                    if (args[i] == "--out" && i + 1 < args.Length) outFile = args[i + 1];
                }
                ScanResult r = Rules.Scan();
                StringBuilder sb = new StringBuilder();
                if (cmd == "--scan-json")
                {
                    sb.Append(Json.Serialize(new
                    {
                        scannedAt = r.ScannedAt.ToString("yyyy-MM-dd HH:mm:ss"),
                        admin = r.IsAdmin,
                        total = r.TotalSize,
                        selected = r.SelectedSize,
                        findings = r.Findings
                    }));
                }
                else
                {
                    sb.AppendLine(AppInfo.Name + "  v" + AppInfo.Version + "  ·  作者 " + AppInfo.Author);
                    sb.AppendLine(AppInfo.Copyright);
                    sb.AppendLine("扫描结果 " + r.ScannedAt.ToString("yyyy-MM-dd HH:mm:ss"));
                    foreach (Finding f in r.Findings)
                    {
                        sb.AppendLine((f.Selected ? "[x] " : "[ ] ") + f.Vendor + " / " + f.Title +
                                      "  " + f.SizeLabel + "  " + f.RiskLabel);
                    }
                    sb.AppendLine("合计：" + Fmt.Bytes(r.TotalSize) + "，默认选择：" + Fmt.Bytes(r.SelectedSize));
                }
                string text = sb.ToString();
                if (!string.IsNullOrEmpty(outFile))
                {
                    File.WriteAllText(outFile, text, Encoding.UTF8);
                }
                Console.WriteLine(text);
                return true;
            }
            if (cmd == "--help" || cmd == "-h" || cmd == "/?")
            {
                Console.WriteLine(AppInfo.Name + "  v" + AppInfo.Version + "  ·  作者 " + AppInfo.Author);
                Console.WriteLine("  --scan [--out 文件]       扫描并输出文本报告");
                Console.WriteLine("  --scan-json [--out 文件]  扫描并输出 JSON");
                Console.WriteLine("  --version                 显示版本与版权");
                Console.WriteLine("无参数启动图形界面。");
                Console.WriteLine(AppInfo.LicenseLine2);
                return true;
            }
            return false;
        }
    }
}
