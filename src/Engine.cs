using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace JingPan
{
    public class CleanOptions
    {
        public bool LockComponents = true;
        public bool RestoreAssociations = true;
        public bool CreateRestorePoint = false;
    }

    public class QuarantineSession
    {
        public string Id;
        public string ManifestPath;
        public Manifest Manifest;
        public string RegistryDir;
        private Dictionary<string, string> _roots = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private HashSet<string> _usedRoots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public static QuarantineSession Create()
        {
            QuarantineSession s = new QuarantineSession();
            s.Id = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
            s.Manifest = new Manifest();
            s.Manifest.Id = s.Id;
            s.Manifest.CreatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            s.Manifest.User = Environment.UserName;
            s.ManifestPath = Path.Combine(Paths.SessionsRoot, s.Id + ".json");
            return s;
        }

        public string RootFor(string originalPath)
        {
            string drive = Path.GetPathRoot(originalPath);
            if (string.IsNullOrEmpty(drive)) drive = "C:\\";
            string key = drive.TrimEnd('\\');
            string root;
            if (_roots.TryGetValue(key, out root)) return root;

            if (string.Equals(key, "C:", StringComparison.OrdinalIgnoreCase))
            {
                root = Path.Combine(Paths.QuarantineRoot, Id);
            }
            else
            {
                root = Path.Combine(key + "\\", "$JingPanQuarantine", Id);
            }
            try
            {
                Directory.CreateDirectory(root);
                Fs.Hide(root);
            }
            catch
            {
                root = Path.Combine(Paths.QuarantineRoot, Id);
                Directory.CreateDirectory(root);
            }
            _roots[key] = root;
            _usedRoots.Add(root);
            return root;
        }

        public string StoredPath(string originalPath)
        {
            string root = RootFor(originalPath);
            string drive = Path.GetPathRoot(originalPath);
            string letter = "C";
            if (!string.IsNullOrEmpty(drive) && drive.Length > 0) letter = drive.Substring(0, 1).ToUpperInvariant();
            string rel = originalPath;
            if (!string.IsNullOrEmpty(drive) && rel.StartsWith(drive, StringComparison.OrdinalIgnoreCase))
                rel = rel.Substring(drive.Length);
            rel = rel.TrimStart('\\');
            return Path.Combine(root, "files", letter, rel);
        }

        public string RegistryDirFor()
        {
            if (RegistryDir == null)
            {
                RegistryDir = Path.Combine(Paths.QuarantineRoot, Id, "registry");
                Directory.CreateDirectory(RegistryDir);
            }
            return RegistryDir;
        }

        public List<string> UsedRoots
        {
            get { return new List<string>(_usedRoots); }
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Paths.SessionsRoot);
                string json = Json.Serialize(Manifest);
                File.WriteAllText(ManifestPath, json, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                Log.Warn("Cannot save manifest: " + ex.Message);
            }
        }
    }

    public static class Cleaner
    {
        public delegate void ProgressHandler(string text, int percent);

        public static CleanReport Clean(List<Finding> findings, CleanOptions options, ProgressHandler progress)
        {
            CleanReport report = new CleanReport();
            QuarantineSession session = QuarantineSession.Create();
            report.SessionId = session.Id;
            report.ManifestPath = session.ManifestPath;

            int index = 0;
            foreach (Finding f in findings)
            {
                index++;
                if (progress != null) progress("正在清理 " + f.Title, (index - 1) * 100 / Math.Max(1, findings.Count));
                Log.Info("Clean start: " + f.Id + " / " + f.Title);

                ManifestItem item = new ManifestItem();
                item.Finding = f.Title;
                item.Vendor = f.Vendor;
                bool touched = false;
                bool pathDeleted = false;
                bool lockRequested = false;

                foreach (CleanAction a in f.Actions)
                {
                    try
                    {
                        switch (a.Kind)
                        {
                            case ActionKind.StopProcess:
                                if (Proc.KillByName(a.Target, a.GuardRoot)) touched = true;
                                break;
                            case ActionKind.DeletePath:
                                if (!SafeDeleteAllowed(a)) { AddError(report, "拒绝删除不安全的路径：" + a.Target); break; }
                                if (!Directory.Exists(a.Target) && !File.Exists(a.Target)) break;
                                KillProcessesUnder(a.Target);
                                FileEntry entry = MoveToQuarantine(session, a.Target);
                                item.Files.Add(entry);
                                report.FreedBytes += entry.Size;
                                touched = true;
                                pathDeleted = true;
                                break;
                            case ActionKind.LockPath:
                                lockRequested = true;
                                break;
                            case ActionKind.DeleteRegistryKey:
                                string regFile = Reg.Backup(a.Target, session.RegistryDirFor(), Reg.SafeName(a.Target));
                                if (regFile != null) item.RegistryFiles.Add(regFile);
                                Reg.DeleteKeyTree(a.Target);
                                touched = true;
                                break;
                            case ActionKind.DeleteRegistryValue:
                                string regFile2 = Reg.Backup(a.Target, session.RegistryDirFor(), Reg.SafeName(a.Target));
                                if (regFile2 != null) item.RegistryFiles.Add(regFile2);
                                Reg.DeleteValue(a.Target, a.ValueName);
                                touched = true;
                                break;
                            case ActionKind.RestoreAssociation:
                                if (options.RestoreAssociations)
                                {
                                    string[] backups = Assoc.Restore(a.Target, a.ValueName, session.RegistryDirFor());
                                    foreach (string b in backups) if (b != null) item.RegistryFiles.Add(b);
                                    touched = true;
                                }
                                break;
                            case ActionKind.RunUninstaller:
                                RunUninstaller(a.Target);
                                touched = true;
                                break;
                        }
                    }
                    catch (Exception ex)
                    {
                        string msg = f.Title + "：" + ex.Message;
                        if (ex is UnauthorizedAccessException) msg += "（需要管理员权限）";
                        AddError(report, msg);
                        Log.Error("Action " + a.Kind + " failed on " + a.Target + ": " + ex);
                    }
                }

                if (options.LockComponents && lockRequested && pathDeleted)
                {
                    try
                    {
                        if (Fs.ApplyLock(f.Path))
                        {
                            item.Locks.Add(f.Path);
                            touched = true;
                            Log.Info("Locked component dir: " + f.Path);
                        }
                    }
                    catch (Exception ex)
                    {
                        Log.Warn("Lock failed: " + ex.Message);
                    }
                }

                if (touched)
                {
                    report.CleanedItems++;
                    session.Manifest.Items.Add(item);
                    session.Manifest.ItemCount = report.CleanedItems;
                    session.Manifest.TotalBytes = report.FreedBytes;
                    session.Save();
                }
            }

            Native.NotifyAssociations();
            report.ManifestPath = session.ManifestPath;
            report.NeedsAdmin = NeedsAdmin(findings);
            Log.Info("Clean done. items=" + report.CleanedItems + " freed=" + report.FreedBytes + " errors=" + report.ErrorCount);
            if (progress != null) progress("清理完成", 100);
            return report;
        }

        public static bool NeedsAdmin(List<Finding> findings)
        {
            foreach (Finding f in findings)
            {
                if (f.RequiresAdmin) return true;
                foreach (CleanAction a in f.Actions)
                    if (a.RequiresAdmin) return true;
            }
            return false;
        }

        public static string WritePlan(CleanPlan plan)
        {
            Directory.CreateDirectory(Paths.PlansRoot);
            string path = Path.Combine(Paths.PlansRoot, plan.Id + ".json");
            File.WriteAllText(path, Json.Serialize(plan), Encoding.UTF8);
            return path;
        }

        /// <summary>以管理员身份运行时执行清理计划（由 --elevated-clean 调用）。</summary>
        public static CleanResult RunPlan(string planPath, string resultPath)
        {
            CleanResult res = new CleanResult();
            try
            {
                CleanPlan plan = Json.Deserialize<CleanPlan>(File.ReadAllText(planPath, Encoding.UTF8));
                if (plan == null) throw new Exception("无法读取清理计划");
                res.PlanId = plan.Id;

                ScanResult scan = Rules.Scan();
                List<Finding> selected = new List<Finding>();
                foreach (Finding f in scan.Findings)
                    if (plan.FindingIds.Contains(f.Id)) selected.Add(f);

                CleanOptions opt = new CleanOptions();
                opt.LockComponents = plan.LockComponents;
                opt.RestoreAssociations = plan.RestoreAssociations;

                CleanReport report = Clean(selected, opt, null);
                res.SessionId = report.SessionId;
                res.FreedBytes = report.FreedBytes;
                res.CleanedItems = report.CleanedItems;
                res.ErrorCount = report.ErrorCount;
                res.Errors = report.Errors;
                res.Success = report.ErrorCount == 0;
            }
            catch (Exception ex)
            {
                res.Success = false;
                res.ErrorCount++;
                res.Errors.Add(ex.Message);
                Log.Error("Elevated plan failed: " + ex);
            }
            try { File.WriteAllText(resultPath, Json.Serialize(res), Encoding.UTF8); }
            catch (Exception ex) { Log.Warn("Cannot write elevated result: " + ex.Message); }
            return res;
        }

        private static bool SafeDeleteAllowed(CleanAction a)
        {
            if (Fs.IsRootOrDangerous(a.Target)) return false;
            if (!string.IsNullOrEmpty(a.GuardRoot))
            {
                if (!Fs.IsUnder(a.Target, a.GuardRoot)) return false;
                string p = Path.GetFullPath(a.Target).TrimEnd('\\');
                string g = Path.GetFullPath(a.GuardRoot).TrimEnd('\\');
                if (string.Equals(p, g, StringComparison.OrdinalIgnoreCase)) return false;
            }
            return true;
        }

        private static void AddError(CleanReport report, string msg)
        {
            report.ErrorCount++;
            report.Errors.Add(msg);
            Log.Error(msg);
        }

        private static void KillProcessesUnder(string path)
        {
            try
            {
                foreach (Process p in Process.GetProcesses())
                {
                    try
                    {
                        string exe = p.MainModule.FileName;
                        if (!string.IsNullOrEmpty(exe) && Fs.IsUnder(exe, path))
                        {
                            p.Kill();
                            p.WaitForExit(3000);
                            Log.Info("Stopped process " + p.ProcessName + " (" + exe + ")");
                        }
                    }
                    catch { }
                    finally { try { p.Dispose(); } catch { } }
                }
            }
            catch { }
        }

        private static FileEntry MoveToQuarantine(QuarantineSession session, string path)
        {
            FileEntry e = new FileEntry();
            e.Original = path;
            e.IsDir = Directory.Exists(path);
            int count;
            e.Size = Fs.Measure(path, out count);
            e.Stored = session.StoredPath(path);
            string parent = Path.GetDirectoryName(e.Stored);
            Directory.CreateDirectory(parent);

            bool sameVolume = string.Equals(Path.GetPathRoot(path), Path.GetPathRoot(e.Stored),
                StringComparison.OrdinalIgnoreCase);
            if (e.IsDir)
            {
                if (sameVolume)
                {
                    Directory.Move(path, e.Stored);
                }
                else
                {
                    Fs.CopyDirectory(path, e.Stored);
                    Fs.DeleteDirectoryForce(path);
                }
            }
            else
            {
                if (sameVolume) File.Move(path, e.Stored);
                else
                {
                    File.Copy(path, e.Stored, true);
                    File.Delete(path);
                }
            }
            Log.Info("Quarantined " + path + " -> " + e.Stored + " (" + e.Size + " bytes)");
            return e;
        }

        private static void RunUninstaller(string command)
        {
            if (string.IsNullOrEmpty(command)) throw new Exception("卸载命令为空");
            string file;
            string args;
            SplitCommand(command, out file, out args);

            string msi = null;
            Match m = Regex.Match(command, @"\{[0-9A-Fa-f\-]{36}\}");
            if (m.Success) msi = m.Value;

            if (msi != null && command.ToLowerInvariant().Contains("msiexec"))
            {
                Proc.Run("msiexec.exe", "/x " + msi + " /qn /norestart", 180000);
                return;
            }
            if (file.ToLowerInvariant().EndsWith("unins000.exe"))
            {
                Proc.Run(file, "/VERYSILENT /NORESTART", 180000);
                return;
            }
            if (file.ToLowerInvariant().EndsWith("uninstall.exe") || file.ToLowerInvariant().EndsWith("uninst.exe"))
            {
                Proc.Run(file, "/S", 180000);
                return;
            }
            Proc.Run(file, args, 180000);
        }

        private static void SplitCommand(string command, out string file, out string args)
        {
            command = command.Trim();
            if (command.StartsWith("\""))
            {
                int q = command.IndexOf('"', 1);
                if (q > 0)
                {
                    file = command.Substring(1, q - 1);
                    args = command.Substring(q + 1).Trim();
                    return;
                }
            }
            int sp = command.IndexOf(' ');
            if (sp > 0)
            {
                file = command.Substring(0, sp);
                args = command.Substring(sp + 1).Trim();
            }
            else
            {
                file = command;
                args = "";
            }
        }
    }

    public static class Assoc
    {
        public static string[] Restore(string ext, string hijackProgId, string registryDir)
        {
            List<string> backups = new List<string>();
            string fileExtsKey = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\" + ext;
            string classKey = @"HKEY_CURRENT_USER\Software\Classes\" + ext;
            string progKey = @"HKEY_CURRENT_USER\Software\Classes\" + hijackProgId;

            string b1 = Reg.Backup(fileExtsKey, registryDir, "ext" + Reg.SafeName(ext));
            if (b1 != null) backups.Add(b1);
            string b2 = Reg.Backup(classKey, registryDir, "class" + Reg.SafeName(ext));
            if (b2 != null) backups.Add(b2);
            string b3 = Reg.Backup(progKey, registryDir, "prog" + Reg.SafeName(hijackProgId));
            if (b3 != null) backups.Add(b3);

            try { Reg.DeleteKeyTree(fileExtsKey + @"\UserChoice"); } catch { }
            try { Reg.DeleteKeyTree(fileExtsKey + @"\UserChoiceLatest"); } catch { }

            string fallback = FallbackFor(ext);
            object current = Reg.GetValue(classKey, null);
            string currentStr = current == null ? "" : current.ToString();
            if (string.IsNullOrEmpty(currentStr) ||
                currentStr.StartsWith("Quark", StringComparison.OrdinalIgnoreCase) ||
                currentStr.StartsWith("Baidu", StringComparison.OrdinalIgnoreCase) ||
                currentStr.StartsWith("xmp", StringComparison.OrdinalIgnoreCase))
            {
                if (!string.IsNullOrEmpty(fallback)) Reg.SetValue(classKey, null, fallback);
                else if (!string.IsNullOrEmpty(currentStr)) Reg.DeleteValue(classKey, null);
            }

            string openWith = fileExtsKey + @"\OpenWithProgids";
            foreach (string n in Reg.ValueNames(openWith))
            {
                if (string.Equals(n, hijackProgId, StringComparison.OrdinalIgnoreCase) ||
                    n.StartsWith("QuarkHTM", StringComparison.OrdinalIgnoreCase) ||
                    n.StartsWith("BaiduNetdiskImageViewer", StringComparison.OrdinalIgnoreCase) ||
                    n.StartsWith("xmp.", StringComparison.OrdinalIgnoreCase))
                    Reg.DeleteValue(openWith, n);
            }

            string openList = fileExtsKey + @"\OpenWithList";
            List<string> removedChars = new List<string>();
            foreach (string n in Reg.ValueNames(openList))
            {
                if (n == "MRUList") continue;
                string v = Reg.GetValue(openList, n) as string;
                if (string.IsNullOrEmpty(v)) continue;
                if (v.IndexOf("quark.exe", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    v.IndexOf("BaiduNetdiskImageViewer", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    v.IndexOf("media_container", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    v.IndexOf("Xmp.exe", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    v.IndexOf("Ttxmpc97", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    Reg.DeleteValue(openList, n);
                    removedChars.Add(n);
                }
            }
            if (removedChars.Count > 0)
            {
                string mru = Reg.GetValue(openList, "MRUList") as string;
                if (!string.IsNullOrEmpty(mru))
                {
                    StringBuilder sb = new StringBuilder();
                    foreach (char c in mru)
                    {
                        bool skip = false;
                        foreach (string r in removedChars) if (r == c.ToString()) { skip = true; break; }
                        if (!skip) sb.Append(c);
                    }
                    Reg.SetValue(openList, "MRUList", sb.ToString());
                }
            }

            return backups.ToArray();
        }

        public static string FallbackFor(string ext)
        {
            ext = ext.ToLowerInvariant();
            string imageExt = " .jpg .jpeg .jfif .png .gif .bmp .dib .ico .tif .tiff .webp .svg ";
            string videoExt = " .mp4 .mkv .mov .ts .avi .wmv .flv .webm .m4v .mpg .mpeg .rmvb ";
            string audioExt = " .mp3 .flac .wav .aac .m4a .ogg .wma .ape ";

            if (imageExt.IndexOf(" " + ext + " ", StringComparison.Ordinal) >= 0)
            {
                string bandi = "BandiView" + ext;
                if (ProgIdExists(bandi)) return bandi;
                if (ext == ".jpg" || ext == ".jpeg" || ext == ".jfif") return "jpegfile";
                if (ext == ".png") return "pngfile";
                if (ext == ".gif") return "giffile";
                if (ext == ".bmp") return "bmpfile";
                if (ext == ".ico") return "icofile";
                if (ext == ".tif" || ext == ".tiff") return "tifffile";
                if (ext == ".svg") return ProgIdExists("ChromeHTML") ? "ChromeHTML" : "MSEdgeHTM";
                return null;
            }
            if (videoExt.IndexOf(" " + ext + " ", StringComparison.Ordinal) >= 0)
            {
                string pot = "PotPlayerMini64" + ext;
                if (ProgIdExists(pot)) return pot;
                string wmp = "WMP11.AssocFile." + ext.Substring(1).ToUpperInvariant();
                if (ProgIdExists(wmp)) return wmp;
                return null;
            }
            if (audioExt.IndexOf(" " + ext + " ", StringComparison.Ordinal) >= 0)
            {
                string pot2 = "PotPlayerMini64" + ext;
                if (ProgIdExists(pot2)) return pot2;
                string wmp2 = "WMP11.AssocFile." + ext.Substring(1).ToUpperInvariant();
                if (ProgIdExists(wmp2)) return wmp2;
                return null;
            }
            if (ext == ".pdf")
            {
                if (ProgIdExists("MSEdgePDF")) return "MSEdgePDF";
                if (ProgIdExists("ChromeHTML")) return "ChromeHTML";
                return null;
            }
            if (ext == ".htm" || ext == ".html" || ext == ".mhtml" || ext == ".xhtml")
            {
                if (ProgIdExists("ChromeHTML")) return "ChromeHTML";
                if (ProgIdExists("MSEdgeHTM")) return "MSEdgeHTM";
                return null;
            }
            return null;
        }

        private static bool ProgIdExists(string progId)
        {
            foreach (string hive in new string[] { "HKEY_CURRENT_USER", "HKEY_LOCAL_MACHINE" })
            {
                string full = hive + @"\Software\Classes\" + progId;
                if (Reg.KeyExists(full)) return true;
            }
            return false;
        }
    }

    public static class Quarantine
    {
        public static List<Manifest> ListSessions()
        {
            List<Manifest> list = new List<Manifest>();
            try
            {
                foreach (string f in Directory.GetFiles(Paths.SessionsRoot, "*.json"))
                {
                    try
                    {
                        string json = File.ReadAllText(f, Encoding.UTF8);
                        Manifest m = Json.Deserialize<Manifest>(json);
                        if (m != null && m.Id != null) list.Add(m);
                    }
                    catch { }
                }
            }
            catch { }
            list.Sort(delegate(Manifest a, Manifest b)
            {
                return string.Compare(b.CreatedAt, a.CreatedAt, StringComparison.Ordinal);
            });
            return list;
        }

        public static string ManifestPath(string id)
        {
            return Path.Combine(Paths.SessionsRoot, id + ".json");
        }

        public static RestoreReport Restore(Manifest m)
        {
            RestoreReport r = new RestoreReport();
            if (m == null) return r;

            foreach (ManifestItem item in m.Items)
            {
                foreach (string lockPath in item.Locks)
                {
                    try
                    {
                        Fs.RemoveLock(lockPath);
                        if (Directory.Exists(lockPath) && Directory.GetFileSystemEntries(lockPath).Length == 0)
                            Directory.Delete(lockPath, false);
                    }
                    catch (Exception ex)
                    {
                        r.Errors++;
                        r.Messages.Add("解锁失败：" + lockPath + " - " + ex.Message);
                    }
                }

                foreach (FileEntry e in item.Files)
                {
                    try
                    {
                        if (!File.Exists(e.Stored) && !Directory.Exists(e.Stored))
                        {
                            r.Errors++;
                            r.Messages.Add("备份文件缺失：" + e.Stored);
                            continue;
                        }
                        if (File.Exists(e.Original) || Directory.Exists(e.Original))
                        {
                            r.Errors++;
                            r.Messages.Add("目标已存在，跳过：" + e.Original);
                            continue;
                        }
                        string parent = Path.GetDirectoryName(e.Original);
                        if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
                        bool sameVolume = string.Equals(Path.GetPathRoot(e.Stored), Path.GetPathRoot(e.Original),
                            StringComparison.OrdinalIgnoreCase);
                        if (e.IsDir)
                        {
                            if (sameVolume) Directory.Move(e.Stored, e.Original);
                            else
                            {
                                Fs.CopyDirectory(e.Stored, e.Original);
                                Fs.DeleteDirectoryForce(e.Stored);
                            }
                        }
                        else
                        {
                            if (sameVolume) File.Move(e.Stored, e.Original);
                            else
                            {
                                File.Copy(e.Stored, e.Original, true);
                                File.Delete(e.Stored);
                            }
                        }
                        r.RestoredFiles++;
                    }
                    catch (Exception ex)
                    {
                        r.Errors++;
                        r.Messages.Add("还原失败：" + e.Original + " - " + ex.Message);
                    }
                }

                foreach (string reg in item.RegistryFiles)
                {
                    try
                    {
                        if (Reg.Import(reg)) r.RestoredRegistry++;
                        else
                        {
                            r.Errors++;
                            r.Messages.Add("注册表还原失败：" + reg);
                        }
                    }
                    catch (Exception ex)
                    {
                        r.Errors++;
                        r.Messages.Add("注册表还原失败：" + reg + " - " + ex.Message);
                    }
                }
            }

            Native.NotifyAssociations();
            if (r.Errors == 0)
            {
                try { File.Delete(ManifestPath(m.Id)); } catch { }
                DeleteQuarantineFiles(m);
            }
            Log.Info("Restore " + m.Id + " files=" + r.RestoredFiles + " reg=" + r.RestoredRegistry + " errors=" + r.Errors);
            return r;
        }

        public static void Delete(Manifest m)
        {
            if (m == null) return;
            DeleteQuarantineFiles(m);
            try { File.Delete(ManifestPath(m.Id)); } catch { }
            Log.Info("Deleted quarantine session " + m.Id);
        }

        private static void DeleteQuarantineFiles(Manifest m)
        {
            HashSet<string> roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (ManifestItem item in m.Items)
            {
                foreach (FileEntry e in item.Files)
                {
                    int idx = e.Stored.IndexOf(@"\files\", StringComparison.OrdinalIgnoreCase);
                    if (idx > 0) roots.Add(e.Stored.Substring(0, idx));
                }
                foreach (string reg in item.RegistryFiles)
                {
                    int idx = reg.IndexOf(@"\registry\", StringComparison.OrdinalIgnoreCase);
                    if (idx > 0) roots.Add(reg.Substring(0, idx));
                }
            }
            if (roots.Count == 0)
            {
                string fallback = Path.Combine(Paths.QuarantineRoot, m.Id);
                if (Directory.Exists(fallback)) roots.Add(fallback);
            }
            foreach (string root in roots)
            {
                try
                {
                    Fs.Unhide(root);
                    Fs.DeleteDirectoryForce(root);
                }
                catch (Exception ex)
                {
                    Log.Warn("Cannot delete quarantine root " + root + ": " + ex.Message);
                }
            }
        }
    }
}
