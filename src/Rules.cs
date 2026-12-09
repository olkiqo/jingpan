using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace JingPan
{
    public class InstalledApp
    {
        public string DisplayName;
        public string Publisher;
        public string InstallLocation;
        public string UninstallString;
        public string RegistryPath;
        public string HivePath;
    }

    public static class Apps
    {
        public static List<InstalledApp> All()
        {
            List<InstalledApp> list = new List<InstalledApp>();
            ScanHive(RegistryHive.CurrentUser, RegistryView.Default, list);
            ScanHive(RegistryHive.LocalMachine, RegistryView.Registry64, list);
            ScanHive(RegistryHive.LocalMachine, RegistryView.Registry32, list);
            return list;
        }

        private static void ScanHive(RegistryHive hive, RegistryView view, List<InstalledApp> list)
        {
            try
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, view))
                using (RegistryKey uninstall = baseKey.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"))
                {
                    if (uninstall == null) return;
                    foreach (string name in uninstall.GetSubKeyNames())
                    {
                        try
                        {
                            using (RegistryKey k = uninstall.OpenSubKey(name))
                            {
                                if (k == null) continue;
                                string dn = k.GetValue("DisplayName") as string;
                                if (string.IsNullOrEmpty(dn)) continue;
                                InstalledApp a = new InstalledApp();
                                a.DisplayName = dn.Trim();
                                a.Publisher = (k.GetValue("Publisher") as string ?? "").Trim();
                                a.InstallLocation = (k.GetValue("InstallLocation") as string ?? "").Trim().Trim('"');
                                a.UninstallString = (k.GetValue("UninstallString") as string ?? "").Trim();
                                string hiveName = hive == RegistryHive.CurrentUser ? "HKEY_CURRENT_USER" : "HKEY_LOCAL_MACHINE";
                                a.RegistryPath = hiveName + @"\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\" + name;
                                a.HivePath = hiveName;
                                list.Add(a);
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }
        }

        public static InstalledApp Find(string displayNameContains, string publisherContains)
        {
            List<InstalledApp> all = All();
            foreach (InstalledApp a in all)
            {
                if (displayNameContains != null &&
                    !string.Equals(a.DisplayName, displayNameContains, StringComparison.OrdinalIgnoreCase)) continue;
                if (publisherContains != null &&
                    a.Publisher.IndexOf(publisherContains, StringComparison.OrdinalIgnoreCase) < 0) continue;
                return a;
            }
            foreach (InstalledApp a in all)
            {
                if (displayNameContains != null &&
                    a.DisplayName.IndexOf(displayNameContains, StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (publisherContains != null &&
                    a.Publisher.IndexOf(publisherContains, StringComparison.OrdinalIgnoreCase) < 0) continue;
                return a;
            }
            return null;
        }

        public static string RootOf(InstalledApp a)
        {
            if (a == null) return null;
            if (!string.IsNullOrEmpty(a.InstallLocation) && Directory.Exists(a.InstallLocation))
                return a.InstallLocation.TrimEnd('\\');
            string u = a.UninstallString;
            if (!string.IsNullOrEmpty(u))
            {
                u = u.Trim();
                if (u.StartsWith("\""))
                {
                    int q = u.IndexOf('"', 1);
                    if (q > 0) u = u.Substring(1, q - 1);
                }
                else
                {
                    int sp = u.IndexOf(" --");
                    if (sp > 0) u = u.Substring(0, sp);
                    sp = u.IndexOf(" /");
                    if (sp > 0) u = u.Substring(0, sp);
                }
                try
                {
                    string dir = Path.GetDirectoryName(u);
                    if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir)) return dir.TrimEnd('\\');
                }
                catch { }
            }
            return null;
        }
    }

    public static class Rules
    {
        public static class Vendor
        {
            public const string Baidu = "百度网盘";
            public const string Quark = "夸克";
            public const string Thunder = "迅雷";
            public const string Other = "其他软件";
        }

        public static string VendorKey(string vendor)
        {
            if (vendor == Vendor.Baidu) return "baidu";
            if (vendor == Vendor.Quark) return "quark";
            if (vendor == Vendor.Thunder) return "thunder";
            return "other";
        }

        public static ScanResult Scan()
        {
            ScanResult result = new ScanResult();
            result.IsAdmin = Native.IsAdmin();

            InstalledApp baiduApp = Apps.Find("百度网盘", null);
            string baiduRoot = Apps.RootOf(baiduApp);
            if (string.IsNullOrEmpty(baiduRoot)) baiduRoot = Path.Combine(Paths.AppData, @"baidu\BaiduNetdisk");
            result.BaiduRoot = baiduRoot;

            InstalledApp quarkApp = Apps.Find("夸克", null);
            string quarkRoot = Apps.RootOf(quarkApp);
            if (string.IsNullOrEmpty(quarkRoot))
            {
                string[] qc = new string[]
                {
                    Path.Combine(Paths.LocalAppData, "Quark"),
                    Path.Combine(Paths.ProgramFiles, "Quark"),
                    @"F:\Quark",
                    @"D:\Quark"
                };
                foreach (string q in qc) if (Directory.Exists(Path.Combine(q, "components"))) { quarkRoot = q; break; }
            }
            result.QuarkRoot = quarkRoot;

            InstalledApp thunderApp = Apps.Find("迅雷", null);
            string thunderRoot = Apps.RootOf(thunderApp);
            result.ThunderRoot = thunderRoot;

            if (!string.IsNullOrEmpty(baiduRoot)) ScanBaidu(result, baiduRoot);
            if (!string.IsNullOrEmpty(quarkRoot)) ScanQuark(result, quarkRoot);
            if (!string.IsNullOrEmpty(thunderRoot)) ScanThunder(result, thunderRoot);

            ScanAssociations(result);
            ScanStartup(result);
            ScanCompanionProducts(result);

            result.Findings.Sort(delegate(Finding a, Finding b)
            {
                int v = string.Compare(a.Vendor, b.Vendor, StringComparison.Ordinal);
                if (v != 0) return v;
                int r = ((int)a.Risk).CompareTo((int)b.Risk);
                if (r != 0) return r;
                return b.Size.CompareTo(a.Size);
            });
            return result;
        }

        private static void ScanBaidu(ScanResult result, string root)
        {
            string module = Path.Combine(root, "module");
            AddModule(result, "baidu.imageviewer", Vendor.Baidu, "智能看图",
                "百度网盘捆绑的独立看图程序，会注册为图片打开方式。",
                Path.Combine(module, "ImageViewer"), root, Risk.Recommended, true,
                "这是“智能看图”的完整安装目录，包含看图主程序、滤镜和编辑组件。删除后网盘的上传、下载、同步功能不受影响；网盘内“智能看图”入口会失效。",
                "删除后如百度网盘更新，可能会重新下载该组件。开启“锁定组件目录”可阻止自动重装。",
                new string[] { "BaiduNetdiskImageViewer", "EntBaiduNetdiskImageViewer" }, true);

            AddModule(result, "baidu.vastplayer", Vendor.Baidu, "视频播放组件",
                "网盘内嵌的视频播放器，与存储主功能无关。",
                Path.Combine(module, "VastPlayer"), root, Risk.Caution, false,
                "该目录是百度网盘的视频播放内核，仅在网盘内在线播放视频时使用。",
                "删除后网盘内视频可能无法直接播放，可改用本地播放器。",
                new string[] { "BaiduNetdiskPlayerLaunch", "BaiduNetdiskUnite" }, false);

            AddModule(result, "baidu.aiengine", Vendor.Baidu, "AI 识别引擎",
                "OCR、图片理解等附加功能的模型与运行库。",
                Path.Combine(module, "AiEngine"), root, Risk.Deep, false,
                "包含 PaddleOCR、ONNX Runtime 等模型文件，体积较大，只服务于网盘的 AI 附加功能。",
                "删除后网盘的 OCR、AI 搜索等功能可能不可用。",
                new string[] { }, false);

            AddModule(result, "baidu.speech", Vendor.Baidu, "语音识别组件",
                "语音转文字等附加功能的 SDK。",
                Path.Combine(module, "SpeechSDK"), root, Risk.Deep, false,
                "语音识别 SDK，仅用于网盘的语音相关附加功能。",
                "删除后语音转文字等功能可能不可用。",
                new string[] { }, false);

            AddModule(result, "baidu.browser", Vendor.Baidu, "内置浏览器内核",
                "用于展示网盘内活动页、会员页的 Chromium 内核。",
                Path.Combine(module, "BrowserEngine"), root, Risk.Deep, false,
                "这是网盘内嵌的浏览器内核（约 836 MB），用于活动页、分享页、会员页等网页内容。",
                "删除后网盘内的部分网页页面可能无法显示，上传下载等核心功能通常不受影响。",
                new string[] { "BaiduNetdiskUnite" }, false);

            string imgKey = @"HKEY_CURRENT_USER\Software\Classes\BaiduNetdiskImageViewerAssociations";
            if (Reg.KeyExists(imgKey))
            {
                Finding f = NewFinding("baidu.imageassoc", Vendor.Baidu, "“智能看图”文件关联",
                    "残留的图片打开方式注册，指向已被删除或待删除的看图程序。",
                    Risk.Recommended, true);
                f.IsAssociation = true;
                f.AssocCount = 1;
                f.Detail = "百度网盘注册的“智能看图”文件关联。清理后会移除该打开方式，避免右键菜单里出现失效入口。";
                f.Warning = "不会影响图片文件本身。";
                f.Actions.Add(new CleanAction(ActionKind.DeleteRegistryKey, imgKey));
                AddAssociationRestores(result, f, "BaiduNetdiskImageViewerAssociations", "baidu");
                result.Findings.Add(f);
            }

            string playerKey = @"HKEY_CURRENT_USER\Software\Classes\BaiduNetdiskPlayerAssociations";
            if (Reg.KeyExists(playerKey))
            {
                Finding f = NewFinding("baidu.playerassoc", Vendor.Baidu, "“网盘播放器”文件关联",
                    "网盘视频播放器的打开方式注册。",
                    Risk.Caution, false);
                f.IsAssociation = true;
                f.AssocCount = 1;
                f.Detail = "百度网盘注册的视频播放器文件关联。若保留视频播放组件，建议保留此关联。";
                f.Actions.Add(new CleanAction(ActionKind.DeleteRegistryKey, playerKey));
                AddAssociationRestores(result, f, "BaiduNetdiskPlayerAssociations", "baidu");
                result.Findings.Add(f);
            }

            AddUnknownModules(result, Vendor.Baidu, module, root,
                new string[] { "AiEngine", "BrowserEngine", "ImageViewer", "SpeechSDK", "VastPlayer" });
        }

        private static void ScanQuark(ScanResult result, string root)
        {
            string components = Path.Combine(root, "components");

            AddModule(result, "quark.media", Vendor.Quark, "夸克看图 / 媒体容器",
                "夸克浏览器捆绑的独立看图与媒体预览进程。",
                Path.Combine(components, "media_container"), root, Risk.Recommended, true,
                "夸克用这个独立进程接管图片、视频的预览和打开，是典型的“看图”副产品。删除后浏览网页、下载等主功能不受影响。",
                "夸克更新时可能重新下载该组件。开启“锁定组件目录”可阻止自动重装。",
                new string[] { "media_container" }, true);

            AddModule(result, "quark.widget", Vendor.Quark, "网盘桌面组件",
                "悬浮在桌面上的网盘入口，与浏览器主功能无关。",
                Path.Combine(components, "clouddrive_desktop_widget"), root, Risk.Recommended, true,
                "夸克网盘的桌面悬浮窗/快捷入口，独立于浏览器运行。删除后不影响网页浏览和网盘网页版。",
                "如果常用桌面悬浮窗，请保留。",
                new string[] { "clouddrive_desktop_widget" }, true);

            AddModule(result, "quark.accel", Vendor.Quark, "网络加速器",
                "含内核驱动的游戏/网络加速组件，与浏览器主功能无关。",
                Path.Combine(components, "accelerator"), root, Risk.Caution, false,
                "夸克的网络加速组件，包含 WFP 内核驱动，安装后常驻。普通浏览不需要它。",
                "如果正在使用夸克加速器，请保留；删除后加速功能失效。",
                new string[] { "accelerator" }, false);

            string temp = Path.Combine(root, "Temp");
            if (Directory.Exists(temp))
            {
                int c;
                long s = Fs.Measure(temp, out c);
                if (s > 5L * 1024 * 1024)
                {
                    Finding f = NewFinding("quark.temp", Vendor.Quark, "更新临时文件",
                        "版本更新留下的临时文件。", Risk.Caution, false);
                    f.Path = temp;
                    f.Size = s;
                    f.FileCount = c;
                    f.Detail = "夸克更新过程中留下的临时文件，可安全删除。";
                    f.Actions.Add(new CleanAction(ActionKind.DeletePath, temp) { GuardRoot = root });
                    result.Findings.Add(f);
                }
            }

            AddQuarkOldVersions(result, root);
            AddUnknownModules(result, Vendor.Quark, components, root,
                new string[] { "accelerator", "clouddrive_desktop_widget", "media_container" });
        }

        private static void AddQuarkOldVersions(ScanResult result, string root)
        {
            try
            {
                Version newest = null;
                List<string> versionDirs = new List<string>();
                foreach (string d in Directory.GetDirectories(root))
                {
                    string name = Path.GetFileName(d);
                    Version v;
                    if (Version.TryParse(name, out v) && Regex.IsMatch(name, @"^\d+(\.\d+){1,3}$"))
                    {
                        versionDirs.Add(d);
                        if (newest == null || v > newest) newest = v;
                    }
                }
                if (newest == null || versionDirs.Count <= 1) return;

                foreach (string d in versionDirs)
                {
                    Version v;
                    Version.TryParse(Path.GetFileName(d), out v);
                    if (v == null || v >= newest) continue;

                    int c;
                    long s = Fs.Measure(d, out c);
                    if (s < 10L * 1024 * 1024) continue;

                    Finding f = NewFinding("quark.old." + Path.GetFileName(d), Vendor.Quark,
                        "旧版本 " + Path.GetFileName(d),
                        "升级到 " + newest + " 后残留的旧版本文件。",
                        Risk.Recommended, true);
                    f.Path = d;
                    f.Size = s;
                    f.FileCount = c;
                    f.IsLeftover = true;
                    f.Detail = "夸克升级后没有删除旧版本目录。当前版本为 " + newest + "，该目录不会被使用，删除可释放空间。";
                    f.Warning = "这是旧版本程序文件，不是当前版本。若需降级回旧版本，请保留。";
                    f.Actions.Add(new CleanAction(ActionKind.DeletePath, d) { GuardRoot = root });
                    result.Findings.Add(f);
                }
            }
            catch { }
        }

        private static void ScanThunder(ScanResult result, string root)
        {
            string program = Path.Combine(root, "Program");

            // 迅雷影音（XMP）—— 捆绑的独立视频播放器
            AddModule(result, "thunder.xmp", Vendor.Thunder, "迅雷影音 / 视频播放器（XMP）",
                "迅雷捆绑的独立视频播放器“迅雷影音”，与下载主功能无关。",
                Path.Combine(program, "XMP"), root, Risk.Recommended, true,
                "Xmp.exe 的版本信息为“迅雷影音”（深圳市迅雷网络技术有限公司），约 214 MB，包含播放器主程序、解码器与媒体库。",
                "删除后迅雷客户端内的视频播放、边下边播、截图预览等功能可能不可用；位于 Program Files，需要管理员权限。",
                new string[] { "Xmp", "APlayer", "Ttxmpc97" }, true, true);

            AddModule(result, "thunder.xmpplugin", Vendor.Thunder, "迅雷影音播放插件（XmpPlugin）",
                "迅雷客户端内嵌的播放器插件，随迅雷影音一起安装。",
                Path.Combine(program, @"resources\app\plugins\XmpPlugin"), root, Risk.Recommended, true,
                "包含 XmpPlayer.node、APlayer.exe 等内嵌播放入口，约 7.6 MB。",
                "删除后客户端内的“播放”入口会失效；需要管理员权限。",
                new string[] { }, false, true);

            AddModule(result, "thunder.codecs", Vendor.Thunder, "迅雷视频解码器",
                "迅雷播放与预览使用的共享解码器目录（codecs）。",
                Path.Combine(program, "codecs"), root, Risk.Caution, false,
                "包含 LAV Filters、RealMedia、Intel 解码器等，约 82 MB。迅雷的边下边播和部分格式预览会用到。",
                "如果仍需要迅雷内的视频预览，请保留；需要管理员权限。",
                new string[] { }, false, true);

            string se = Path.Combine(program, "se.exe");
            if (File.Exists(se))
            {
                int c;
                long size = Fs.Measure(se, out c);
                Finding f = NewFinding("thunder.se", Vendor.Thunder, "迅雷目录中的 360 浏览器组件",
                    "迅雷安装目录里捆绑的 360 安全浏览器组件（se.exe）。", Risk.Caution, false);
                f.Path = se;
                f.Size = size;
                f.FileCount = 1;
                f.RequiresAdmin = true;
                f.Detail = "se.exe 的版本信息显示为“360安全浏览器”（360.cn），约 5.4 MB，与迅雷的下载主功能无关。";
                f.Warning = "该文件位于迅雷主程序目录，删除后如有迅雷功能依赖它可能受影响；需要管理员权限。";
                f.Actions.Add(new CleanAction(ActionKind.DeletePath, se) { GuardRoot = root, RequiresAdmin = true });
                result.Findings.Add(f);
            }

            ScanXmpRegistry(result);

            // 独立安装的“迅雷影音”
            InstalledApp videoApp = Apps.Find("迅雷影音", null);
            if (videoApp == null) videoApp = Apps.Find("迅雷播放器", null);
            if (videoApp != null)
            {
                Finding f = NewFinding("thunder.videoapp", Vendor.Thunder, "迅雷影音（独立安装）",
                    "单独安装的迅雷影音播放器，与迅雷下载主功能无关。", Risk.Recommended, false);
                f.RequiresAdmin = true;
                f.Detail = "安装位置：" + (string.IsNullOrEmpty(videoApp.InstallLocation) ? "未知" : videoApp.InstallLocation) +
                           "\n卸载命令：" + videoApp.UninstallString;
                f.Warning = "将调用迅雷影音自带的卸载程序，可能需要管理员权限；建议先关闭播放器。";
                f.Actions.Add(new CleanAction(ActionKind.RunUninstaller, videoApp.UninstallString) { RequiresAdmin = true });
                result.Findings.Add(f);
            }

            // 迅雷影音数据目录（残留较多时才提示）
            string videoData = Path.Combine(Paths.AppData, "迅雷影音");
            if (Directory.Exists(videoData))
            {
                int c;
                long s = Fs.Measure(videoData, out c);
                if (s > 5L * 1024 * 1024)
                {
                    Finding f = NewFinding("thunder.videodata", Vendor.Thunder, "迅雷影音数据残留",
                        "迅雷影音在用户目录留下的播放记录、媒体库与缓存。", Risk.Recommended, true);
                    f.Path = videoData;
                    f.Size = s;
                    f.FileCount = c;
                    f.Detail = "迅雷影音的用户数据目录。清理播放器后这些数据已无用途。";
                    f.Warning = "不会影响个人视频文件。";
                    f.Actions.Add(new CleanAction(ActionKind.DeletePath, videoData) { GuardRoot = Paths.AppData });
                    result.Findings.Add(f);
                }
            }

            string[] suspects = new string[] { "XunleiBrowser.exe", "ThunderGameBox.exe", "XunleiVideo.exe" };
            foreach (string s in suspects)
            {
                string p = Path.Combine(program, s);
                if (File.Exists(p))
                {
                    int c;
                    long size = Fs.Measure(p, out c);
                    Finding f = NewFinding("thunder." + Path.GetFileNameWithoutExtension(s), Vendor.Thunder,
                        Path.GetFileNameWithoutExtension(s), "迅雷安装目录中的附加程序。", Risk.Caution, false);
                    f.Path = p;
                    f.Size = size;
                    f.FileCount = 1;
                    f.RequiresAdmin = true;
                    f.Detail = "该程序位于迅雷主程序目录，疑似与下载主功能无关的附加组件。建议确认用途后再清理。";
                    f.Actions.Add(new CleanAction(ActionKind.DeletePath, p) { GuardRoot = root, RequiresAdmin = true });
                    result.Findings.Add(f);
                }
            }
        }

        /// <summary>迅雷影音（XMP）的系统注册表与文件关联。</summary>
        private static void ScanXmpRegistry(ScanResult result)
        {
            List<string> progIds = new List<string>();
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Classes"))
                {
                    if (k != null)
                    {
                        foreach (string n in k.GetSubKeyNames())
                        {
                            if (n.StartsWith("xmp.", StringComparison.OrdinalIgnoreCase))
                                progIds.Add(@"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\" + n);
                        }
                    }
                }
            }
            catch { }
            try
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32))
                using (RegistryKey k = baseKey.OpenSubKey(@"SOFTWARE\Classes"))
                {
                    if (k != null)
                    {
                        foreach (string n in k.GetSubKeyNames())
                        {
                            if (!n.StartsWith("xmp.", StringComparison.OrdinalIgnoreCase)) continue;
                            string full = @"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\" + n;
                            if (!progIds.Contains(full)) progIds.Add(full);
                        }
                    }
                }
            }
            catch { }

            string[] appKeys = new string[]
            {
                @"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\Applications\XMP.exe",
                @"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\Applications\Ttxmpc97.exe"
            };

            if (progIds.Count > 0)
            {
                Finding f = NewFinding("thunder.xmpreg", Vendor.Thunder, "迅雷影音文件类型注册",
                    "迅雷影音向系统注册了 " + progIds.Count + " 个视频 / 音频 / 字幕文件类型。",
                    Risk.Recommended, true);
                f.IsAssociation = true;
                f.AssocCount = progIds.Count;
                f.RequiresAdmin = true;
                f.Detail = "这些 xmp.* 程序 ID 让“迅雷影音”出现在各类视频、音频、字幕文件的打开方式里。" +
                           "清理后“打开方式”列表不会再残留失效的迅雷影音条目。";
                f.Warning = "注册表项位于系统级（HKLM），需要管理员权限；不会删除任何个人文件。";
                foreach (string key in progIds)
                    f.Actions.Add(new CleanAction(ActionKind.DeleteRegistryKey, key) { RequiresAdmin = true });
                foreach (string key in appKeys)
                    if (Reg.KeyExists(key))
                        f.Actions.Add(new CleanAction(ActionKind.DeleteRegistryKey, key) { RequiresAdmin = true });
                result.Findings.Add(f);
            }

            string hkcuCfg = @"HKEY_CURRENT_USER\Software\Thunder Network\Xmp";
            string hklmCfg = @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Thunder Network\Xmp";
            if (Reg.KeyExists(hkcuCfg) || Reg.KeyExists(hklmCfg))
            {
                Finding f = NewFinding("thunder.xmpcfg", Vendor.Thunder, "迅雷影音配置",
                    "迅雷影音的安装路径、关联设置等注册表配置。", Risk.Recommended, true);
                f.RequiresAdmin = Reg.KeyExists(hklmCfg);
                f.Detail = "包含迅雷影音的安装目录与关联开关。清理播放器后这些配置已无用途。";
                if (Reg.KeyExists(hkcuCfg))
                    f.Actions.Add(new CleanAction(ActionKind.DeleteRegistryKey, hkcuCfg));
                if (Reg.KeyExists(hklmCfg))
                    f.Actions.Add(new CleanAction(ActionKind.DeleteRegistryKey, hklmCfg) { RequiresAdmin = true });
                result.Findings.Add(f);
            }

            // 被迅雷影音接管的默认打开方式 / 打开方式候选
            Dictionary<string, string> exts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string fileExtsRoot = @"Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts";
            try
            {
                using (RegistryKey baseK = Registry.CurrentUser.OpenSubKey(fileExtsRoot))
                {
                    if (baseK != null)
                    {
                        foreach (string ext in baseK.GetSubKeyNames())
                        {
                            try
                            {
                                using (RegistryKey uc = baseK.OpenSubKey(ext + @"\UserChoice"))
                                {
                                    if (uc != null)
                                    {
                                        string prog = uc.GetValue("ProgID") as string;
                                        if (!string.IsNullOrEmpty(prog) &&
                                            prog.StartsWith("xmp.", StringComparison.OrdinalIgnoreCase))
                                            exts[ext] = prog;
                                    }
                                }
                                using (RegistryKey ow = baseK.OpenSubKey(ext + @"\OpenWithProgids"))
                                {
                                    if (ow != null)
                                    {
                                        foreach (string n in ow.GetValueNames())
                                        {
                                            if (n.StartsWith("xmp.", StringComparison.OrdinalIgnoreCase) &&
                                                !exts.ContainsKey(ext))
                                                exts[ext] = n;
                                        }
                                    }
                                }
                            }
                            catch { }
                        }
                    }
                }
            }
            catch { }

            if (exts.Count > 0)
            {
                List<string> list = new List<string>(exts.Keys);
                list.Sort();
                string shown;
                if (list.Count <= 14) shown = string.Join("、", list.ToArray());
                else shown = string.Join("、", list.GetRange(0, 14).ToArray()) + " 等 " + list.Count + " 种";
                Finding f = NewFinding("thunder.xmpassoc", Vendor.Thunder, "迅雷影音接管的默认打开方式",
                    "这 " + exts.Count + " 种格式当前或曾经默认用迅雷影音打开。", Risk.Recommended, true);
                f.IsAssociation = true;
                f.AssocCount = exts.Count;
                f.Detail = "被接管的格式：" + shown + "。清理后会恢复为 PotPlayer / 系统默认。";
                f.Warning = "只修改默认打开方式，不会删除任何媒体文件。";
                foreach (KeyValuePair<string, string> kv in exts)
                    f.Actions.Add(new CleanAction(ActionKind.RestoreAssociation, kv.Key, kv.Value));
                result.Findings.Add(f);
            }
        }

        private static void AddModule(ScanResult result, string id, string vendor, string title,
            string summary, string path, string guardRoot, Risk risk, bool def,
            string detail, string warning, string[] processes, bool lockAfter, bool requiresAdmin = false)
        {
            if (!Directory.Exists(path) && !File.Exists(path)) return;
            if (Fs.IsLockedPlaceholder(path)) return;
            int count;
            long size = Fs.Measure(path, out count);
            if (size <= 0 && count == 0) return;

            Finding f = NewFinding(id, vendor, title, summary, risk, def);
            f.Path = path;
            f.Size = size;
            f.FileCount = count;
            f.Detail = detail;
            f.Warning = warning;
            f.RequiresAdmin = requiresAdmin;

            foreach (string p in processes)
            {
                CleanAction a = new CleanAction(ActionKind.StopProcess, p);
                a.GuardRoot = guardRoot;
                f.Actions.Add(a);
            }
            CleanAction del = new CleanAction(ActionKind.DeletePath, path);
            del.GuardRoot = guardRoot;
            del.RequiresAdmin = requiresAdmin;
            f.Actions.Add(del);
            if (lockAfter)
            {
                CleanAction lk = new CleanAction(ActionKind.LockPath, path);
                lk.GuardRoot = guardRoot;
                lk.RequiresAdmin = requiresAdmin;
                f.Actions.Add(lk);
            }
            result.Findings.Add(f);
        }

        private static void AddUnknownModules(ScanResult result, string vendor, string parent, string guardRoot,
            string[] known)
        {
            if (!Directory.Exists(parent)) return;
            List<string> knownList = new List<string>(known);
            try
            {
                foreach (string d in Directory.GetDirectories(parent))
                {
                    string name = Path.GetFileName(d);
                    if (knownList.Contains(name)) continue;
                    if (Fs.IsLockedPlaceholder(d)) continue;
                    int c;
                    long s = Fs.Measure(d, out c);
                    if (s < 2L * 1024 * 1024) continue;

                    Finding f = NewFinding("unknown." + VendorKey(vendor) + "." + name, vendor,
                        name, "未收录的伴随组件，建议确认后再清理。", Risk.Deep, false);
                    f.Path = d;
                    f.Size = s;
                    f.FileCount = c;
                    f.Detail = "该目录位于 " + vendor + " 的组件目录中，但不在已知清单内。可能是新版本新增的附加功能。";
                    f.Warning = "无法确认用途，默认不勾选。请先确认它不是主程序依赖。";
                    f.Actions.Add(new CleanAction(ActionKind.DeletePath, d) { GuardRoot = guardRoot });
                    result.Findings.Add(f);
                }
            }
            catch { }
        }

        private static void ScanAssociations(ScanResult result)
        {
            Dictionary<string, List<string[]>> groups = new Dictionary<string, List<string[]>>();
            string baseKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts";
            try
            {
                using (RegistryKey baseK = Registry.CurrentUser.OpenSubKey(baseKey))
                {
                    if (baseK == null) return;
                    foreach (string ext in baseK.GetSubKeyNames())
                    {
                        try
                        {
                            using (RegistryKey uc = baseK.OpenSubKey(ext + @"\UserChoice"))
                            {
                                if (uc == null) continue;
                                string prog = uc.GetValue("ProgID") as string;
                                if (string.IsNullOrEmpty(prog)) continue;
                                string key = null;
                                if (prog.StartsWith("QuarkHTM", StringComparison.OrdinalIgnoreCase)) key = "quark";
                                else if (prog.StartsWith("BaiduNetdiskImageViewerAssociations", StringComparison.OrdinalIgnoreCase)) key = "baidu";
                                if (key == null) continue;

                                List<string[]> list;
                                if (!groups.TryGetValue(key, out list))
                                {
                                    list = new List<string[]>();
                                    groups[key] = list;
                                }
                                list.Add(new string[] { ext, prog });
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }

            foreach (KeyValuePair<string, List<string[]>> kv in groups)
            {
                List<string[]> list = kv.Value;
                if (list.Count == 0) continue;
                string vendor = kv.Key == "quark" ? Vendor.Quark : Vendor.Baidu;
                string title = kv.Key == "quark" ? "默认看图/媒体关联被接管" : "默认看图关联被接管";
                Finding f = NewFinding(kv.Key + ".assoc", vendor, title,
                    "这些格式当前默认用" + vendor + "打开，而不是系统看图/播放器。",
                    Risk.Recommended, true);
                f.IsAssociation = true;
                f.AssocCount = list.Count;
                f.Detail = "被接管的格式：" + JoinExts(list) + "。清理后会恢复为系统默认或你已安装的看图/播放器。";
                f.Warning = "关联修复只影响“默认打开方式”，不会删除任何个人文件。";

                List<string> progs = new List<string>();
                foreach (string[] pair in list)
                {
                    CleanAction a = new CleanAction(ActionKind.RestoreAssociation, pair[0], pair[1]);
                    f.Actions.Add(a);
                    if (!progs.Contains(pair[1])) progs.Add(pair[1]);
                }
                foreach (string prog in progs)
                {
                    if (string.Equals(prog, "QuarkHTM", StringComparison.OrdinalIgnoreCase)) continue;
                    string full = @"HKEY_CURRENT_USER\Software\Classes\" + prog;
                    if (Reg.KeyExists(full))
                        f.Actions.Add(new CleanAction(ActionKind.DeleteRegistryKey, full));
                }
                result.Findings.Add(f);
            }
        }

        private static void AddAssociationRestores(ScanResult result, Finding f, string prefix, string vendorKey)
        {
            string baseKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts";
            try
            {
                using (RegistryKey baseK = Registry.CurrentUser.OpenSubKey(baseKey))
                {
                    if (baseK == null) return;
                    foreach (string ext in baseK.GetSubKeyNames())
                    {
                        try
                        {
                            using (RegistryKey uc = baseK.OpenSubKey(ext + @"\UserChoice"))
                            {
                                if (uc == null) continue;
                                string prog = uc.GetValue("ProgID") as string;
                                if (string.IsNullOrEmpty(prog)) continue;
                                if (!prog.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
                                f.Actions.Add(new CleanAction(ActionKind.RestoreAssociation, ext, prog));
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }
        }

        private static string JoinExts(List<string[]> list)
        {
            List<string> exts = new List<string>();
            foreach (string[] p in list) exts.Add(p[0]);
            exts.Sort();
            if (exts.Count <= 12) return string.Join("、", exts.ToArray());
            return string.Join("、", exts.GetRange(0, 12).ToArray()) + " 等 " + exts.Count + " 种";
        }

        private static void ScanStartup(ScanResult result)
        {
            string[] runKeys = new string[]
            {
                @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run",
                @"HKEY_LOCAL_MACHINE\Software\Microsoft\Windows\CurrentVersion\Run",
                @"HKEY_LOCAL_MACHINE\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run"
            };
            string[] needles = new string[]
            {
                "imageviewer", "media_container", "clouddrive_desktop_widget", "accelerator.exe"
            };
            foreach (string rk in runKeys)
            {
                try
                {
                    string sub;
                    RegistryKey hive = Reg.Hive(rk, out sub);
                    using (RegistryKey k = hive.OpenSubKey(sub))
                    {
                        if (k == null) continue;
                        foreach (string name in k.GetValueNames())
                        {
                            string val = k.GetValue(name) as string;
                            if (string.IsNullOrEmpty(val)) continue;
                            string lower = val.ToLowerInvariant();
                            bool hit = false;
                            foreach (string n in needles) if (lower.IndexOf(n, StringComparison.Ordinal) >= 0) { hit = true; break; }
                            if (!hit) continue;
                            Finding f = NewFinding("startup." + rk + "." + name, Vendor.Other,
                                "开机自启 · " + name, "伴随组件设置了开机自动运行。", Risk.Caution, false);
                            f.Detail = "启动命令：" + val;
                            f.Warning = "删除启动项不会删除程序文件。";
                            f.Actions.Add(new CleanAction(ActionKind.DeleteRegistryValue, rk, name));
                            result.Findings.Add(f);
                        }
                    }
                }
                catch { }
            }
        }

        private static void ScanCompanionProducts(ScanResult result)
        {
            string[] names = new string[]
            {
                "百度网盘智能看图", "百度看图", "夸克看图", "迅雷影音", "360看图王", "2345看图王",
                "WPS图片", "金山PDF", "360压缩", "2345好压", "搜狗看图", "QQ影像"
            };
            List<InstalledApp> all = Apps.All();
            foreach (InstalledApp a in all)
            {
                bool hit = false;
                foreach (string n in names)
                {
                    if (a.DisplayName.Equals(n, StringComparison.OrdinalIgnoreCase)) { hit = true; break; }
                    if (a.DisplayName.StartsWith(n + " ", StringComparison.OrdinalIgnoreCase)) { hit = true; break; }
                }
                if (!hit) continue;
                Finding f = NewFinding("companion." + Reg.SafeName(a.DisplayName), Vendor.Other,
                    a.DisplayName, "单独安装的伴随软件，通常与主软件捆绑。", Risk.Caution, false);
                f.Detail = "安装位置：" + (string.IsNullOrEmpty(a.InstallLocation) ? "未知" : a.InstallLocation) +
                           "\n卸载命令：" + a.UninstallString;
                f.Warning = "将调用该软件自带的卸载程序，可能需要一些时间。建议先确认不再使用。";
                f.Actions.Add(new CleanAction(ActionKind.RunUninstaller, a.UninstallString));
                result.Findings.Add(f);
            }
        }

        private static Finding NewFinding(string id, string vendor, string title, string summary,
            Risk risk, bool def)
        {
            Finding f = new Finding();
            f.Id = id;
            f.Vendor = vendor;
            f.VendorKey = VendorKey(vendor);
            f.Title = title;
            f.Summary = summary;
            f.Risk = risk;
            f.DefaultSelected = def;
            f.Selected = def;
            return f;
        }
    }
}
