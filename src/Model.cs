using System;
using System.Collections.Generic;

namespace JingPan
{
    public enum Risk
    {
        Recommended = 0,
        Caution = 1,
        Deep = 2
    }

    public enum ActionKind
    {
        StopProcess,
        DeletePath,
        LockPath,
        DeleteRegistryKey,
        DeleteRegistryValue,
        RestoreAssociation,
        DeleteService,
        RunUninstaller
    }

    public class CleanAction
    {
        public ActionKind Kind;
        public string Target;
        public string ValueName;
        public string Note;
        public string GuardRoot;
        public bool RequiresAdmin;

        public CleanAction(ActionKind kind, string target)
        {
            Kind = kind;
            Target = target;
        }

        public CleanAction(ActionKind kind, string target, string valueName)
        {
            Kind = kind;
            Target = target;
            ValueName = valueName;
        }
    }

    public class Finding
    {
        public string Id;
        public string Vendor;
        public string VendorKey;
        public string Title;
        public string Summary;
        public string Detail;
        public string Warning;
        public string Path;
        public Risk Risk;
        public bool DefaultSelected;
        public bool Selected;
        public long Size;
        public int FileCount;
        public int AssocCount;
        public bool IsAssociation;
        public bool IsLeftover;
        public bool RequiresAdmin;
        public List<string> Paths = new List<string>();
        public List<CleanAction> Actions = new List<CleanAction>();

        public string RiskLabel
        {
            get
            {
                if (Risk == Risk.Recommended) return "推荐清理";
                if (Risk == Risk.Caution) return "谨慎选择";
                return "深度清理";
            }
        }

        public string SizeLabel
        {
            get
            {
                if (IsAssociation) return AssocCount + " 项";
                if (Size <= 0 && FileCount <= 0) return "注册表";
                return Fmt.Bytes(Size);
            }
        }

        public string CountLabel
        {
            get
            {
                if (IsAssociation) return "默认打开方式";
                if (FileCount > 0) return FileCount + " 个文件";
                if (Size <= 0) return "配置项";
                return "";
            }
        }
    }

    public class ScanResult
    {
        public List<Finding> Findings = new List<Finding>();
        public DateTime ScannedAt = DateTime.Now;
        public bool IsAdmin;
        public string BaiduRoot;
        public string QuarkRoot;
        public string ThunderRoot;

        public long SelectedSize
        {
            get
            {
                long n = 0;
                foreach (Finding f in Findings) if (f.Selected) n += f.Size;
                return n;
            }
        }

        public long TotalSize
        {
            get
            {
                long n = 0;
                foreach (Finding f in Findings) n += f.Size;
                return n;
            }
        }

        public int SelectedCount
        {
            get
            {
                int n = 0;
                foreach (Finding f in Findings) if (f.Selected) n++;
                return n;
            }
        }

        public int RecommendedCount
        {
            get
            {
                int n = 0;
                foreach (Finding f in Findings) if (f.Risk == Risk.Recommended) n++;
                return n;
            }
        }
    }

    public class FileEntry
    {
        public string Original;
        public string Stored;
        public bool IsDir;
        public long Size;
    }

    public class ManifestItem
    {
        public string Finding;
        public string Vendor;
        public List<FileEntry> Files = new List<FileEntry>();
        public List<string> RegistryFiles = new List<string>();
        public List<string> Locks = new List<string>();
    }

    public class Manifest
    {
        public string Id;
        public string CreatedAt;
        public string User;
        public long TotalBytes;
        public int ItemCount;
        public List<ManifestItem> Items = new List<ManifestItem>();
    }

    public class CleanReport
    {
        public string SessionId;
        public string ManifestPath;
        public long FreedBytes;
        public int CleanedItems;
        public int ErrorCount;
        public List<string> Errors = new List<string>();
        public bool RestorePointCreated;
        public bool NeedsAdmin;
    }

    public class CleanPlan
    {
        public string Id;
        public List<string> FindingIds = new List<string>();
        public bool LockComponents = true;
        public bool RestoreAssociations = true;
        public string CreatedAt;
        public string User;
    }

    public class CleanResult
    {
        public string PlanId;
        public string SessionId;
        public long FreedBytes;
        public int CleanedItems;
        public int ErrorCount;
        public List<string> Errors = new List<string>();
        public bool Success;
    }

    public class RestoreReport
    {
        public int RestoredFiles;
        public int RestoredRegistry;
        public int Errors;
        public List<string> Messages = new List<string>();
    }

    public static class Fmt
    {
        public static string Bytes(long bytes)
        {
            if (bytes <= 0) return "0 B";
            double b = bytes;
            if (b < 1024) return ((long)b) + " B";
            if (b < 1024 * 1024) return (b / 1024.0).ToString("0.#") + " KB";
            if (b < 1024L * 1024 * 1024) return (b / 1024.0 / 1024.0).ToString("0.#") + " MB";
            return (b / 1024.0 / 1024.0 / 1024.0).ToString("0.##") + " GB";
        }
    }
}
