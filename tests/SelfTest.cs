using System;
using System.Collections.Generic;
using System.IO;
using JingPan;
using Microsoft.Win32;

class SelfTest
{
    static int _fail = 0;

    static void Check(bool ok, string what)
    {
        if (ok) Console.WriteLine("PASS  " + what);
        else { Console.WriteLine("FAIL  " + what); _fail++; }
    }

    static void Main()
    {
        try
        {
            Run();
        }
        catch (Exception ex)
        {
            Console.WriteLine("EXCEPTION TYPE: " + ex.GetType().FullName);
            try { Console.WriteLine("MESSAGE: " + ex.Message); } catch { }
            try { Console.WriteLine("STACK: " + ex.StackTrace); } catch { }
            Console.Out.Flush();
            Environment.ExitCode = 99;
        }
    }

    static void Stage(string s)
    {
        Console.WriteLine("STAGE " + s);
        Console.Out.Flush();
    }

    static void Run()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        string dataDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "_testdata");
        if (Directory.Exists(dataDir)) { try { Fs.DeleteDirectoryForce(dataDir); } catch { } }
        Environment.SetEnvironmentVariable("JINGPAN_DATA_DIR", dataDir);
        Reg.EnableFake();
        Stage("start");
        string baseDir = Path.Combine(dataDir, "fixture");
        string root = Path.Combine(baseDir, "Vendor");
        string fake = Path.Combine(root, "module", "FakeViewer");
        string keep = Path.Combine(root, "module", "Keep");
        Stage("mkdir base " + baseDir);
        Directory.CreateDirectory(baseDir);
        Stage("mkdir fake");
        Directory.CreateDirectory(fake);
        Stage("mkdir keep");
        Directory.CreateDirectory(keep);
        Stage("write files");
        File.WriteAllBytes(Path.Combine(fake, "viewer.exe"), new byte[512 * 1024]);
        File.WriteAllBytes(Path.Combine(fake, "data.bin"), new byte[1024 * 1024]);
        File.WriteAllText(Path.Combine(keep, "keep.txt"), "keep");

        // Registry fixture (unique names, cleaned up at the end)
        string ext = ".jingpantest";
        string prog = "QuarkHTM.jingpantest";
        string classKey = @"HKEY_CURRENT_USER\Software\Classes\" + ext;
        string progKey = @"HKEY_CURRENT_USER\Software\Classes\" + prog;
        string fileExts = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\" + ext;
        Reg.SetValue(classKey, null, prog);
        Reg.SetValue(fileExts + @"\UserChoice", "ProgID", prog);
        Reg.SetValue(fileExts + @"\UserChoice", "Hash", "TEST");
        Reg.SetValue(progKey + @"\shell\open\command", null, "\"C:\\Fake\\quark.exe\" \"%1\"");

        Finding f = new Finding();
        f.Id = "selftest.viewer";
        f.Vendor = Rules.Vendor.Baidu;
        f.Title = "Fake Viewer";
        f.Risk = Risk.Recommended;
        f.Selected = true;
        f.Path = fake;
        f.Size = Fs.Measure(fake, out f.FileCount);
        CleanAction del = new CleanAction(ActionKind.DeletePath, fake);
        del.GuardRoot = root;
        f.Actions.Add(del);
        CleanAction lk = new CleanAction(ActionKind.LockPath, fake);
        lk.GuardRoot = root;
        f.Actions.Add(lk);
        CleanAction assoc = new CleanAction(ActionKind.RestoreAssociation, ext, prog);
        f.Actions.Add(assoc);
        CleanAction delProg = new CleanAction(ActionKind.DeleteRegistryKey, progKey);
        f.Actions.Add(delProg);

        CleanOptions opt = new CleanOptions();
        opt.LockComponents = true;
        opt.RestoreAssociations = true;
        Stage("clean");
        CleanReport report = Cleaner.Clean(new List<Finding> { f }, opt, null);
        Stage("clean-done");

        Check(report.ErrorCount == 0, "clean has no errors (" + string.Join("; ", report.Errors.ToArray()) + ")");
        Check(!File.Exists(Path.Combine(fake, "viewer.exe")) && !File.Exists(Path.Combine(fake, "data.bin")), "component payload removed");
        Check(Directory.Exists(keep), "sibling directory preserved");
        Check(File.Exists(Path.Combine(fake, Fs.LockFileName)), "anti-reinstall lock created");
        Check(Directory.Exists(fake) && File.Exists(Path.Combine(fake, Fs.LockFileName)), "lock dir exists");
        bool deleteDenied = false;
        try { Directory.Delete(fake, true); }
        catch { deleteDenied = true; }
        Check(deleteDenied, "locked dir cannot be deleted");
        Check(Reg.GetValue(fileExts + @"\UserChoice", "ProgID") == null, "UserChoice removed");
        Check(Reg.GetValue(classKey, null) == null, "hijacked class default removed");
        Check(!Reg.KeyExists(progKey), "hijacked ProgID removed");

        List<Manifest> sessions = Quarantine.ListSessions();
        Manifest manifest = null;
        foreach (Manifest m in sessions) if (m.Id == report.SessionId) manifest = m;
        Check(manifest != null, "manifest listed");
        if (manifest != null)
        {
            Check(manifest.TotalBytes > 0, "manifest records bytes");
            Stage("restore");
            RestoreReport rr = Quarantine.Restore(manifest);
            Stage("restore-done");
            Check(rr.Errors == 0, "restore no errors (" + string.Join("; ", rr.Messages.ToArray()) + ")");
            Check(File.Exists(Path.Combine(fake, "viewer.exe")), "component restored");
            Check(!File.Exists(Path.Combine(fake, Fs.LockFileName)), "lock file removed on restore");
            foreach (string rf in manifest.Items[0].RegistryFiles) {
                Console.WriteLine("  regbackup=" + rf);
                if (rf.EndsWith(".json")) { try { Console.WriteLine("    " + File.ReadAllText(rf)); } catch { } }
            }
            Console.WriteLine("  userchoice exists=" + Reg.KeyExists(fileExts + @"\UserChoice") + " prog=" + Reg.GetValue(fileExts + @"\UserChoice", "ProgID"));
            Check(Reg.GetValue(fileExts + @"\UserChoice", "ProgID") != null, "UserChoice restored");
            Check(Reg.GetValue(classKey, null) != null, "class default restored");
        }

        // cleanup fixtures
        try { Reg.DeleteKeyTree(fileExts); } catch { }
        try { Reg.DeleteKeyTree(classKey); } catch { }
        try { Reg.DeleteKeyTree(progKey); } catch { }
        try { Fs.RemoveLock(fake); } catch { }
        try { Fs.DeleteDirectoryForce(baseDir); } catch { }
        try { Fs.DeleteDirectoryForce(dataDir); } catch { }

        Console.WriteLine(_fail == 0 ? "ALL PASS" : _fail + " FAILURE(S)");
        Environment.ExitCode = _fail == 0 ? 0 : 1;
    }
}
