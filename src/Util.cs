using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace JingPan
{
    public static class Paths
    {
        public static string AppData
        {
            get { return Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData); }
        }

        public static string LocalAppData
        {
            get { return Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData); }
        }

        public static string UserProfile
        {
            get { return Environment.GetFolderPath(Environment.SpecialFolder.UserProfile); }
        }

        public static string ProgramFiles
        {
            get
            {
                string s = Environment.GetEnvironmentVariable("ProgramW6432");
                if (string.IsNullOrEmpty(s)) s = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                return s;
            }
        }

        public static string ProgramFilesX86
        {
            get
            {
                string s = Environment.GetEnvironmentVariable("ProgramFiles(x86)");
                if (string.IsNullOrEmpty(s)) s = ProgramFiles;
                return s;
            }
        }

        public static string AppRoot
        {
            get
            {
                string overrideDir = Environment.GetEnvironmentVariable("JINGPAN_DATA_DIR");
                string s = string.IsNullOrEmpty(overrideDir)
                    ? Path.Combine(LocalAppData, "JingPan")
                    : overrideDir;
                Directory.CreateDirectory(s);
                return s;
            }
        }

        public static string QuarantineRoot
        {
            get
            {
                string s = Path.Combine(AppRoot, "Quarantine");
                Directory.CreateDirectory(s);
                return s;
            }
        }

        public static string SessionsRoot
        {
            get
            {
                string s = Path.Combine(AppRoot, "Sessions");
                Directory.CreateDirectory(s);
                return s;
            }
        }

        public static string PlansRoot
        {
            get
            {
                string s = Path.Combine(AppRoot, "Plans");
                Directory.CreateDirectory(s);
                return s;
            }
        }

        public static string LogRoot
        {
            get
            {
                string s = Path.Combine(AppRoot, "Logs");
                Directory.CreateDirectory(s);
                return s;
            }
        }

        public static string ExePath
        {
            get { return System.Reflection.Assembly.GetExecutingAssembly().Location; }
        }

        public static string Expand(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            return Environment.ExpandEnvironmentVariables(s);
        }
    }

    public static class Fs
    {
        public static long Measure(string path, out int fileCount)
        {
            fileCount = 0;
            long total = 0;
            if (File.Exists(path))
            {
                try
                {
                    total = new FileInfo(path).Length;
                    fileCount = 1;
                }
                catch { }
                return total;
            }
            if (!Directory.Exists(path)) return 0;

            Stack<string> stack = new Stack<string>();
            stack.Push(path);
            while (stack.Count > 0)
            {
                string dir = stack.Pop();
                try
                {
                    foreach (string f in Directory.EnumerateFiles(dir))
                    {
                        try
                        {
                            total += new FileInfo(f).Length;
                            fileCount++;
                        }
                        catch { }
                    }
                    foreach (string d in Directory.EnumerateDirectories(dir))
                    {
                        try
                        {
                            FileAttributes a = File.GetAttributes(d);
                            if ((a & FileAttributes.ReparsePoint) == 0) stack.Push(d);
                        }
                        catch { }
                    }
                }
                catch { }
            }
            return total;
        }

        public static bool IsRootOrDangerous(string path)
        {
            if (string.IsNullOrEmpty(path)) return true;
            string full;
            try { full = Path.GetFullPath(path).TrimEnd('\\'); }
            catch { return true; }

            if (full.Length < 8) return true;
            string root = Path.GetPathRoot(full);
            if (string.IsNullOrEmpty(root)) return true;
            if (string.Equals(full, root.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) return true;

            string[] exact = new string[]
            {
                Paths.UserProfile.TrimEnd('\\'),
                Paths.AppData.TrimEnd('\\'),
                Paths.LocalAppData.TrimEnd('\\'),
                Paths.ProgramFiles.TrimEnd('\\'),
                Paths.ProgramFilesX86.TrimEnd('\\'),
                Environment.GetFolderPath(Environment.SpecialFolder.Windows).TrimEnd('\\'),
                Environment.GetFolderPath(Environment.SpecialFolder.System).TrimEnd('\\'),
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory).TrimEnd('\\'),
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments).TrimEnd('\\')
            };
            foreach (string e in exact)
            {
                if (string.Equals(full, e, StringComparison.OrdinalIgnoreCase)) return true;
            }

            string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows).TrimEnd('\\');
            if (full.StartsWith(win + "\\System32", StringComparison.OrdinalIgnoreCase)) return true;
            if (full.StartsWith(win + "\\SysWOW64", StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        public static bool IsUnder(string path, string root)
        {
            if (string.IsNullOrEmpty(root)) return true;
            string p = Path.GetFullPath(path).TrimEnd('\\');
            string r = Path.GetFullPath(root).TrimEnd('\\');
            return string.Equals(p, r, StringComparison.OrdinalIgnoreCase) ||
                   p.StartsWith(r + "\\", StringComparison.OrdinalIgnoreCase);
        }

        public static void Hide(string path)
        {
            try
            {
                FileAttributes a = File.GetAttributes(path);
                File.SetAttributes(path, a | FileAttributes.Hidden | FileAttributes.System);
            }
            catch { }
        }

        public static void Unhide(string path)
        {
            try
            {
                FileAttributes a = File.GetAttributes(path);
                a = a & ~FileAttributes.Hidden & ~FileAttributes.System;
                File.SetAttributes(path, a);
            }
            catch { }
        }

        public static void CopyDirectory(string source, string dest)
        {
            Directory.CreateDirectory(dest);
            foreach (string f in Directory.GetFiles(source))
            {
                File.Copy(f, Path.Combine(dest, Path.GetFileName(f)), true);
            }
            foreach (string d in Directory.GetDirectories(source))
            {
                CopyDirectory(d, Path.Combine(dest, Path.GetFileName(d)));
            }
        }

        public static void DeleteDirectoryForce(string path)
        {
            if (!Directory.Exists(path)) return;
            try
            {
                Directory.Delete(path, true);
                return;
            }
            catch { }
            try
            {
                foreach (string f in Directory.GetFiles(path, "*", SearchOption.AllDirectories))
                {
                    try
                    {
                        File.SetAttributes(f, FileAttributes.Normal);
                        File.Delete(f);
                    }
                    catch { }
                }
                foreach (string d in Directory.GetDirectories(path, "*", SearchOption.AllDirectories))
                {
                    try { Directory.Delete(d, false); } catch { }
                }
                Directory.Delete(path, false);
            }
            catch { }
        }

        public const string LockFileName = "JingPan.lock";

        public static bool IsLockedPlaceholder(string dir)
        {
            try
            {
                if (!Directory.Exists(dir)) return false;
                string lockFile = Path.Combine(dir, LockFileName);
                if (!File.Exists(lockFile)) return false;
                foreach (string f in Directory.GetFiles(dir))
                {
                    if (!string.Equals(Path.GetFileName(f), LockFileName, StringComparison.OrdinalIgnoreCase))
                        return false;
                }
                if (Directory.GetDirectories(dir).Length > 0) return false;
                return true;
            }
            catch { return false; }
        }

        public static bool ApplyLock(string path)
        {
            try
            {
                Directory.CreateDirectory(path);
                string lockFile = Path.Combine(path, LockFileName);
                if (!File.Exists(lockFile))
                {
                    File.WriteAllText(lockFile,
                        "此目录由「净界」创建，用于阻止捆绑组件在软件更新时自动重装。\r\n" +
                        "如需恢复该组件，请在「净界 → 隔离区」中还原，或手动取得所有权后删除本文件。\r\n",
                        Encoding.UTF8);
                }
                string user = WindowsIdentity.GetCurrent().Name;
                string icacls = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "icacls.exe");
                ProcessResult d = Proc.Run(icacls, "\"" + path + "\" /deny \"" + user + ":(WD,AD,DC,DE)\"", 15000);
                ProcessResult f = Proc.Run(icacls, "\"" + lockFile + "\" /deny \"" + user + ":(WD,DE)\"", 15000);
                return File.Exists(lockFile) && d.ExitCode == 0 && f.ExitCode == 0;
            }
            catch
            {
                return false;
            }
        }

        public static bool RemoveLock(string path)
        {
            try
            {
                if (!Directory.Exists(path)) return true;
                string lockFile = Path.Combine(path, LockFileName);
                string user = WindowsIdentity.GetCurrent().Name;
                string icacls = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "icacls.exe");
                if (File.Exists(lockFile))
                {
                    Proc.Run(icacls, "\"" + lockFile + "\" /remove:d \"" + user + "\"", 15000);
                    try { File.SetAttributes(lockFile, FileAttributes.Normal); } catch { }
                    try { File.Delete(lockFile); } catch { }
                }
                Proc.Run(icacls, "\"" + path + "\" /remove:d \"" + user + "\"", 15000);
                if (Directory.GetFileSystemEntries(path).Length == 0)
                    Directory.Delete(path, false);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }

    public static class Reg
    {
        public static bool UseFake = false;
        private static readonly Dictionary<string, Dictionary<string, object>> Fake =
            new Dictionary<string, Dictionary<string, object>>(StringComparer.OrdinalIgnoreCase);

        public static void EnableFake()
        {
            UseFake = true;
            Fake.Clear();
        }

        private static Dictionary<string, object> FakeKey(string fullPath)
        {
            Dictionary<string, object> k;
            if (!Fake.TryGetValue(fullPath, out k))
            {
                k = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                Fake[fullPath] = k;
            }
            return k;
        }

        public static RegistryKey Hive(string fullPath, out string subPath)
        {
            if (fullPath.StartsWith("HKEY_CURRENT_USER\\", StringComparison.OrdinalIgnoreCase))
            {
                subPath = fullPath.Substring("HKEY_CURRENT_USER\\".Length);
                return Registry.CurrentUser;
            }
            if (fullPath.StartsWith("HKEY_LOCAL_MACHINE\\", StringComparison.OrdinalIgnoreCase))
            {
                subPath = fullPath.Substring("HKEY_LOCAL_MACHINE\\".Length);
                return Registry.LocalMachine;
            }
            throw new ArgumentException("Unsupported registry hive: " + fullPath);
        }

        public static bool KeyExists(string fullPath)
        {
            if (UseFake)
            {
                if (Fake.ContainsKey(fullPath)) return true;
                foreach (string k in Fake.Keys)
                    if (k.StartsWith(fullPath + "\\", StringComparison.OrdinalIgnoreCase)) return true;
                return false;
            }
            try
            {
                string sub;
                RegistryKey hive = Hive(fullPath, out sub);
                using (RegistryKey k = hive.OpenSubKey(sub, false))
                {
                    return k != null;
                }
            }
            catch { return false; }
        }

        public static object GetValue(string fullPath, string name)
        {
            if (UseFake)
            {
                Dictionary<string, object> k;
                if (!Fake.TryGetValue(fullPath, out k)) return null;
                object v;
                return k.TryGetValue(name ?? "", out v) ? v : null;
            }
            try
            {
                string sub;
                RegistryKey hive = Hive(fullPath, out sub);
                using (RegistryKey k = hive.OpenSubKey(sub, false))
                {
                    if (k == null) return null;
                    return k.GetValue(name);
                }
            }
            catch { return null; }
        }

        public static void SetValue(string fullPath, string name, object value)
        {
            if (UseFake)
            {
                FakeKey(fullPath)[name ?? ""] = value;
                return;
            }
            string sub;
            RegistryKey hive = Hive(fullPath, out sub);
            using (RegistryKey k = hive.CreateSubKey(sub))
            {
                k.SetValue(name, value);
            }
        }

        public static void DeleteValue(string fullPath, string name)
        {
            if (UseFake)
            {
                Dictionary<string, object> k;
                if (Fake.TryGetValue(fullPath, out k)) k.Remove(name ?? "");
                return;
            }
            string sub;
            RegistryKey hive = Hive(fullPath, out sub);
            using (RegistryKey k = hive.OpenSubKey(sub, true))
            {
                if (k != null) k.DeleteValue(name, false);
            }
        }

        public static string[] ValueNames(string fullPath)
        {
            if (UseFake)
            {
                Dictionary<string, object> k;
                if (!Fake.TryGetValue(fullPath, out k)) return new string[0];
                List<string> names = new List<string>();
                foreach (string n in k.Keys) if (n.Length > 0) names.Add(n);
                return names.ToArray();
            }
            try
            {
                string sub;
                RegistryKey hive = Hive(fullPath, out sub);
                using (RegistryKey k = hive.OpenSubKey(sub, false))
                {
                    return k == null ? new string[0] : k.GetValueNames();
                }
            }
            catch { return new string[0]; }
        }

        public static void DeleteKeyTree(string fullPath)
        {
            if (UseFake)
            {
                List<string> remove = new List<string>();
                foreach (string k in Fake.Keys)
                {
                    if (string.Equals(k, fullPath, StringComparison.OrdinalIgnoreCase) ||
                        k.StartsWith(fullPath + "\\", StringComparison.OrdinalIgnoreCase))
                        remove.Add(k);
                }
                foreach (string k in remove) Fake.Remove(k);
                return;
            }
            string sub;
            RegistryKey hive = Hive(fullPath, out sub);
            try
            {
                hive.DeleteSubKeyTree(sub, false);
            }
            catch (UnauthorizedAccessException)
            {
                // Try an ACL takeover for keys protected by the shell.
                using (RegistryKey k = hive.OpenSubKey(sub, RegistryKeyPermissionCheck.ReadWriteSubTree,
                           RegistryRights.ChangePermissions | RegistryRights.TakeOwnership))
                {
                    if (k == null) return;
                    RegistrySecurity sec = k.GetAccessControl();
                    SecurityIdentifier sid = WindowsIdentity.GetCurrent().User;
                    sec.SetOwner(sid);
                    sec.AddAccessRule(new RegistryAccessRule(sid, RegistryRights.FullControl,
                        InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                        PropagationFlags.None, AccessControlType.Allow));
                    k.SetAccessControl(sec);
                }
                hive.DeleteSubKeyTree(sub, false);
            }
        }

        public static string Backup(string fullPath, string directory, string safeName)
        {
            try
            {
                if (UseFake)
                {
                    if (!KeyExists(fullPath)) return null;
                    Directory.CreateDirectory(directory);
                    string fakeFile = Path.Combine(directory, safeName + ".json");
                    Dictionary<string, Dictionary<string, object>> sub = new Dictionary<string, Dictionary<string, object>>(StringComparer.OrdinalIgnoreCase);
                    foreach (KeyValuePair<string, Dictionary<string, object>> kv in Fake)
                    {
                        if (string.Equals(kv.Key, fullPath, StringComparison.OrdinalIgnoreCase) ||
                            kv.Key.StartsWith(fullPath + "\\", StringComparison.OrdinalIgnoreCase))
                            sub[kv.Key] = kv.Value;
                    }
                    File.WriteAllText(fakeFile, Json.Serialize(sub), Encoding.UTF8);
                    return fakeFile;
                }
                if (!KeyExists(fullPath)) return null;
                Directory.CreateDirectory(directory);
                string file = Path.Combine(directory, safeName + ".reg");
                int i = 2;
                while (File.Exists(file))
                {
                    file = Path.Combine(directory, safeName + "_" + i + ".reg");
                    i++;
                }
                ProcessResult r = Proc.Run(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "reg.exe"),
                    "export \"" + fullPath + "\" \"" + file + "\" /y", 15000);
                if (File.Exists(file)) return file;
                Log.Warn("reg export failed for " + fullPath + ": " + r.Output);
                return null;
            }
            catch (Exception ex)
            {
                Log.Warn("reg export exception: " + ex.Message);
                return null;
            }
        }

        public static bool Import(string file)
        {
            try
            {
                if (!File.Exists(file)) return false;
                if (UseFake && file.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                {
                    string json = File.ReadAllText(file, Encoding.UTF8);
                    Dictionary<string, Dictionary<string, object>> sub =
                        Json.Deserialize<Dictionary<string, Dictionary<string, object>>>(json);
                    if (sub == null) return false;
                    foreach (KeyValuePair<string, Dictionary<string, object>> kv in sub)
                    {
                        FakeKey(kv.Key);
                        foreach (KeyValuePair<string, object> v in kv.Value)
                            Fake[kv.Key][v.Key] = v.Value;
                    }
                    return true;
                }
                ProcessResult r = Proc.Run(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "reg.exe"),
                    "import \"" + file + "\"", 20000);
                return r.ExitCode == 0;
            }
            catch { return false; }
        }

        public static string SafeName(string s)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char c in s)
            {
                if (char.IsLetterOrDigit(c) || c == '.' || c == '-' || c == '_') sb.Append(c);
                else sb.Append('_');
            }
            return sb.ToString();
        }
    }

    public class ProcessResult
    {
        public int ExitCode;
        public string Output;
    }

    public static class Proc
    {
        public static ProcessResult Run(string file, string args, int timeoutMs)
        {
            ProcessResult r = new ProcessResult();
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(file, args);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (Process p = Process.Start(psi))
                {
                    string outp = p.StandardOutput.ReadToEnd();
                    string err = p.StandardError.ReadToEnd();
                    if (!p.WaitForExit(timeoutMs))
                    {
                        try { p.Kill(); } catch { }
                        r.ExitCode = -1;
                        r.Output = outp + err + " (timeout)";
                        return r;
                    }
                    r.ExitCode = p.ExitCode;
                    r.Output = (outp + " " + err).Trim();
                }
            }
            catch (Exception ex)
            {
                r.ExitCode = -1;
                r.Output = ex.Message;
            }
            return r;
        }

        public static bool KillByName(string name, string mustBeUnder)
        {
            bool killed = false;
            foreach (Process p in Process.GetProcessesByName(name))
            {
                try
                {
                    string path = null;
                    try { path = p.MainModule.FileName; } catch { }
                    if (!string.IsNullOrEmpty(mustBeUnder) && !string.IsNullOrEmpty(path) &&
                        !Fs.IsUnder(path, mustBeUnder))
                    {
                        continue;
                    }
                    p.Kill();
                    p.WaitForExit(4000);
                    killed = true;
                }
                catch { }
                finally { try { p.Dispose(); } catch { } }
            }
            return killed;
        }
    }

    public static class Log
    {
        private static readonly object Gate = new object();

        public static string CurrentFile
        {
            get { return Path.Combine(Paths.LogRoot, "jingpan-" + DateTime.Now.ToString("yyyyMMdd") + ".log"); }
        }

        public static void Info(string msg) { Write("INFO", msg); }
        public static void Warn(string msg) { Write("WARN", msg); }
        public static void Error(string msg) { Write("ERROR", msg); }

        public static void Write(string level, string msg)
        {
            try
            {
                lock (Gate)
                {
                    File.AppendAllText(CurrentFile,
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " [" + level + "] " + msg + Environment.NewLine,
                        Encoding.UTF8);
                }
            }
            catch { }
        }
    }

    public static class Json
    {
        public static string Serialize(object o)
        {
            JavaScriptSerializer s = new JavaScriptSerializer();
            s.MaxJsonLength = int.MaxValue;
            return s.Serialize(o);
        }

        public static T Deserialize<T>(string json)
        {
            JavaScriptSerializer s = new JavaScriptSerializer();
            s.MaxJsonLength = int.MaxValue;
            return s.Deserialize<T>(json);
        }
    }

    public static class Native
    {
        [DllImport("shell32.dll")]
        public static extern void SHChangeNotify(int eventId, uint flags, IntPtr item1, IntPtr item2);

        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        public static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string pszSubIdList);

        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        public const int WM_NCLBUTTONDOWN = 0xA1;
        public const int HTCAPTION = 0x2;
        public const int SHCNE_ASSOCCHANGED = 0x08000000;
        public const uint SHCNF_IDLIST = 0x0;

        public static bool IsAdmin()
        {
            try
            {
                WindowsIdentity id = WindowsIdentity.GetCurrent();
                WindowsPrincipal p = new WindowsPrincipal(id);
                return p.IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }

        public static void EnableDarkWindow(IntPtr hwnd)
        {
            try
            {
                int on = 1;
                DwmSetWindowAttribute(hwnd, 20, ref on, 4); // DWMWA_USE_IMMERSIVE_DARK_MODE
                int round = 2;
                DwmSetWindowAttribute(hwnd, 33, ref round, 4); // DWMWA_WINDOW_CORNER_PREFERENCE
            }
            catch { }
        }

        public static void NotifyAssociations()
        {
            try { SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_IDLIST, IntPtr.Zero, IntPtr.Zero); }
            catch { }
        }

        public static void DragWindow(IntPtr hwnd)
        {
            ReleaseCapture();
            SendMessage(hwnd, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero);
        }
    }
}
