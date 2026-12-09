using System;

namespace JingPan
{
    /// <summary>
    /// 程序身份信息：作者、版本、版权与授权声明。
    /// </summary>
    public static class AppInfo
    {
        public const string Name = "净界 CleanSweep";
        public const string ShortName = "净界";
        public const string Version = "1.1.0";
        public const string Author = "Pes";
        public const string Copyright = "© 2026 Pes. 保留所有权利。";

        public const string LicenseLine1 = "本软件为个人作品，版权归作者 Pes 所有。";
        public const string LicenseLine2 = "未经作者书面许可，禁止重新编译、反编译、修改、再分发或用于商业用途。";
        public const string LicenseLine3 = "禁止删除或修改本程序中的作者、版本与版权信息。";
        public const string LicenseLine4 = "本程序按“现状”提供，使用风险由使用者自行承担。";

        public const string AuthorLine
            = "作者 " + Author + "  ·  版本 v" + Version + "  ·  " + Copyright;

        public static string VersionLine
        {
            get { return Name + "  v" + Version; }
        }
    }
}
