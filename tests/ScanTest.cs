using System;
using System.Collections.Generic;
using JingPan;

class ScanTest
{
    static void Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        ScanResult r = Rules.Scan();
        Console.WriteLine("Admin: " + r.IsAdmin);
        Console.WriteLine("BaiduRoot: " + r.BaiduRoot);
        Console.WriteLine("QuarkRoot: " + r.QuarkRoot);
        Console.WriteLine("ThunderRoot: " + r.ThunderRoot);
        Console.WriteLine("Findings: " + r.Findings.Count + " total=" + Fmt.Bytes(r.TotalSize));
        foreach (Finding f in r.Findings)
        {
            Console.WriteLine("------------------------------------------------------------");
            Console.WriteLine(f.Id + " | " + f.Vendor + " | " + f.Title);
            Console.WriteLine("  risk=" + f.Risk + " default=" + f.DefaultSelected + " size=" + f.Size + " (" + Fmt.Bytes(f.Size) + ") files=" + f.FileCount + " assoc=" + f.AssocCount);
            Console.WriteLine("  path=" + f.Path);
            Console.WriteLine("  summary=" + f.Summary);
            Console.WriteLine("  actions=" + f.Actions.Count);
            foreach (CleanAction a in f.Actions)
            {
                Console.WriteLine("    - " + a.Kind + " " + a.Target + (a.ValueName != null ? " [" + a.ValueName + "]" : "") + (a.GuardRoot != null ? " guard=" + a.GuardRoot : ""));
            }
        }
        Console.WriteLine("=== fallbacks ===");
        foreach (string e in new string[] { ".jpg", ".png", ".webp", ".svg", ".ico", ".mkv", ".mov", ".ts", ".pdf", ".html" })
        {
            Console.WriteLine(e + " -> " + Assoc.FallbackFor(e));
        }
    }
}
