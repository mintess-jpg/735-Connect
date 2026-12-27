using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace ChanganApp
{
    public sealed class DeviceProfile
    {
        // Keep optional output separate from the model and authentication responses.
        internal static readonly string[] LineIcons = {"M3 15V20H21V15 M12 3V15 M7 10L12 15L17 10","M12 9 A5 5 0 1 1 2 9 A5 5 0 1 1 12 9 M11 12L20 21 M15 16L18 13 M18 19L21 16","M3 4H21V20H3Z M3 9H21 M10 9V20","M13 5A6 6 0 0 0 6 13L2 17L6 21L10 17A6 6 0 0 0 18 10L14 14L10 10Z","M3 7H9 M13 7H21 M3 17H14 M18 17H21 M9 5H13V9H9Z M14 15H18V19H14Z","M3 3H10V10H3Z M14 3H21V10H14Z M3 14H10V21H3Z M14 14H21V21H14Z","M3 10L5 4H19L21 10Z M5 10V20H19V10 M10 20V14H14V20","M3 6H21V18H3Z M6 12H12 M16 12H18","M5 5H19V19H5Z M9 9H15V15H9Z M9 2V5 M15 2V5 M9 19V22 M15 19V22 M2 9H5 M2 15H5 M19 9H22 M19 15H22","M2 4H22V17H2Z M12 17V21 M7 21H17"};
        public static DeviceProfile Preview()
        {
            return new DeviceProfile { Api=28, Abis="arm64-v8a", RamKiB=4194304,
                TotalKiB=33554432, FreeKiB=19293798, Resolution="1920 × 720", Dpi=240 };
        }
        public const string Marker = "__735_INFO__";
        public const string Query = "echo " + Marker +
            "; echo API=$(getprop ro.build.version.sdk)" +
            "; echo ABI=$(getprop ro.product.cpu.abilist)" +
            "; echo PRIMARY=$(getprop ro.product.cpu.abi)" +
            "; grep MemTotal /proc/meminfo; wm size; wm density; df -k /data; echo __735_END__";

        public int? Api { get; private set; }
        public string Abis { get; private set; }
        public bool PrimaryOnly { get; private set; }
        public long? RamKiB { get; private set; }
        public long? TotalKiB { get; private set; }
        public long? FreeKiB { get; private set; }
        public string Resolution { get; private set; }
        public int? Dpi { get; private set; }

        public static string[] Metrics(DeviceProfile p)
        {
            return new[]{
                p!=null && p.FreeKiB.HasValue?(p.FreeKiB.Value/1048576.0).ToString("0.0")+" GiB":"—",
                p!=null && p.RamKiB.HasValue?(p.RamKiB.Value/1048576.0).ToString("0.0")+" GiB":"—",
                p==null || String.IsNullOrEmpty(p.Resolution)?"—":p.Resolution};
        }

        public static readonly string[,] CatalogLinks={
            {"LocalSend","https://localsend.org/"},
            {"NewPipe","https://newpipe.net/"},
            {"VLC","https://www.videolan.org/vlc/download-android.html"}};

        static string Capture(string text, string pattern)
        {
            Match m = Regex.Match(text, pattern, RegexOptions.Multiline);
            return m.Success ? m.Groups[1].Value : null;
        }

        static long? Positive(string value)
        {
            long n;
            return long.TryParse(value, out n) && n > 0 ? (long?)n : null;
        }

        static int? Number(string value)
        {
            int n;
            return int.TryParse(value, out n) && n > 0 ? (int?)n : null;
        }

        public static DeviceProfile Parse(string response)
        {
            var profile = new DeviceProfile();
            string text = (response ?? "").Replace("\r", "");
            int start = text.IndexOf(Marker, StringComparison.Ordinal);
            if (start < 0) return profile;
            text = text.Substring(start);
            profile.Api = Number(Capture(text, @"^API=(\d+)$"));
            profile.Abis = Capture(text, @"^ABI=([a-zA-Z0-9_-]+(?:,[a-zA-Z0-9_-]+)*)$");
            if (profile.Abis == null)
            {
                profile.Abis = Capture(text, @"^PRIMARY=([a-zA-Z0-9_-]+)$");
                profile.PrimaryOnly = profile.Abis != null;
            }
            profile.RamKiB = Positive(Capture(text, @"^MemTotal:[ \t]+(\d+)[ \t]+kB"));
            profile.TotalKiB = Positive(Capture(text, @"^\S+[ \t]+(\d+)[ \t]+\d+[ \t]+\d+[ \t]+\d+%[ \t]+/data/?[ \t]*$"));
            profile.FreeKiB = Positive(Capture(text, @"^\S+[ \t]+\d+[ \t]+\d+[ \t]+(\d+)[ \t]+\d+%[ \t]+/data/?[ \t]*$"));
            if (Capture(text, @"^\S+[ \t]+\d+[ \t]+\d+[ \t]+(0)[ \t]+\d+%[ \t]+/data/?[ \t]*$") != null) profile.FreeKiB = 0;
            profile.Resolution = Capture(text, @"^Override size: (\d+x\d+)") ?? Capture(text, @"^Physical size: (\d+x\d+)");
            profile.Dpi = Number(Capture(text, @"^Override density: (\d+)") ?? Capture(text, @"^Physical density: (\d+)"));
            return profile;
        }

        public string Describe(Func<string,string> t)
        {
            string unknown = t("ProfileUnknown");
            Func<long?,string> size = k => k.HasValue ? (k.Value / 1048576.0).ToString("0.##", CultureInfo.InvariantCulture) + " GiB" : unknown;
            return "API " + (Api.HasValue ? Api.ToString() : unknown) + " · ABI " + (Abis ?? unknown)
                + (PrimaryOnly ? " (" + t("PrimaryAbi") + ")" : "") + "\nRAM " + size(RamKiB)
                + " · " + t("ProfileFree") + " " + size(FreeKiB) + "\n"
                + (Resolution ?? unknown) + " · DPI " + (Dpi.HasValue ? Dpi.ToString() : unknown);
        }
    }
}