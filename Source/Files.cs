using System;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;

internal static class Files {
    internal static bool Chinese = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh";
    internal static string T(string en, string zh) { return Chinese ? zh : en; }

    static void Require(bool ok, string en, string zh) {
        if (!ok) throw new IOException(T(en, zh));
    }
    static void Plain(string p) {
        Require((File.GetAttributes(p) & FileAttributes.ReparsePoint) == 0,
            "Select the actual file and directory, without links.", "请选择实际文件及目录，不能使用链接。");
    }
    static void Target(string exe) {
        Require(Path.IsPathRooted(exe) && !exe.StartsWith(@"\\") &&
            string.Equals(Path.GetFileName(exe), "AOT3.exe", StringComparison.OrdinalIgnoreCase),
            "Choose the local AOT3.exe in your game folder.", "请选择本机游戏目录里的 AOT3.exe。");
        Plain(Path.GetDirectoryName(exe));
        Plain(exe);
    }
    static void CheckSteam(string exe) {
        var folder = Directory.GetParent(exe);
        if (folder.Parent == null || folder.Parent.Parent == null ||
            !string.Equals(folder.Parent.Name, "common", StringComparison.OrdinalIgnoreCase)) return;
        string manifest = Path.Combine(folder.Parent.Parent.FullName, "appmanifest_2916700.acf");
        // The full image hash is always required, including for offline copies.
        if (!File.Exists(manifest)) return;
        Plain(manifest);
        Require(new FileInfo(manifest).Length < 1048576, "Invalid Steam manifest.", "Steam 清单异常。");
        string m = File.ReadAllText(manifest);
        foreach (string pair in new[]{"appid=2916700", "buildid=26917873", "StateFlags=4", "installdir=AOT3"}) {
            string[] kv = pair.Split('=');
            Require(Regex.IsMatch(m, "(?im)^[ \\t]*\"" + kv[0] + "\"[ \\t]+\"" + kv[1] + "\"[ \\t]*\\r?$"),
                "Check the Steam build and wait for Steam to finish updating.", "请确认 Steam 版本匹配且游戏更新已完成。");
        }
    }
    static void Idle(string exe) {
        Process[] games = Process.GetProcessesByName("AOT3");
        foreach (Process p in games) p.Dispose();
        Require(games.Length == 0, "Close the game before making changes.", "请先正常退出游戏。");
        Target(exe);
        CheckSteam(exe);
        Require((File.GetAttributes(exe) & FileAttributes.ReadOnly) == 0,
            "AOT3.exe is read-only.", "AOT3.exe 为只读文件。");
    }
    static byte[] Read(string p) {
        Plain(p);
        Require(new FileInfo(p).Length == Residency.Length,
            "File size mismatch. Only Steam build 26917873 is supported.", "文件大小不符。仅支持 Steam 版本 26917873。");
        byte[] data = File.ReadAllBytes(p);
        Require(data.Length == Residency.Length, "File changed during reading.", "读取时文件发生变化。");
        return data;
    }
    static byte[] Verified(string p, int state) {
        byte[] b = Read(p);
        Require(Residency.Identify(b) == state, "SHA-256 mismatch. Check the game file or backup.",
            "SHA-256 校验失败，请检查游戏文件或备份。");
        return b;
    }
    internal static int Inspect(string exe) {
        Target(exe);
        int state = Residency.Identify(Read(exe));
        Require(state >= 0, "Unknown AOT3.exe. Check build 26917873 and restore earlier EXE patches first.",
            "无法识别 AOT3.exe。请核对版本 26917873，并先还原其他主程序补丁。");
        return state;
    }
    internal static string Backup(string exe, int state) {
        return Path.Combine(Path.GetDirectoryName(exe),
            "AOT3.VRAM-v8.26917873." + ((state & 1) == 0 ? "stock" : "FGToggle") + ".bak");
    }
    internal static bool Ready(string exe, int state) {
        string bak = Backup(exe, state);
        Require(!Directory.Exists(bak), "The backup path is a directory.", "备份路径被同名目录占用。");
        if (!File.Exists(bak)) return state < 2;
        Verified(bak, state & 1);
        return true;
    }
    // Never overwrite an existing backup. Write only in the selected folder.
    static void Commit(string exe, byte[] data, int from, int to, bool createBackup) {
        string backup = Backup(exe, from);
        string tmp = Path.Combine(Path.GetDirectoryName(exe), "AOT3.VRAM-" + Guid.NewGuid().ToString("N") + ".tmp");
        bool own = false;
        try {
            using (var stream = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None)) {
                own = true;
                stream.Write(data, 0, data.Length);
                stream.Flush(true);
            }
            Verified(tmp, to);
            if (!createBackup) Verified(backup, from & 1);
            Verified(exe, from);
            Idle(exe);
            if (createBackup) File.Move(tmp, backup);
            else File.Replace(tmp, exe, null);
            own = false;
        }
        finally { if (own && File.Exists(tmp)) File.Delete(tmp); }
        Verified(createBackup ? backup : exe, to);
    }
    // The caller passes the exact state last shown to the user. Nothing is
    // written until the image, variant and action have all been rechecked.
    internal static int Change(string file, int shownState, bool install) {
        string exe = Path.GetFullPath(file);
        Idle(exe);
        int from = Inspect(exe);
        Require(from == shownState && (from < 2) == install,
            "The selected file or action changed. Select it again.", "文件或操作发生变化，请重新选择。");
        int basis = from & 1;
        string backup = Backup(exe, from);
        Require(Ready(exe, from), "Matching backup missing. No changes made.", "缺少匹配的备份，未更改文件。");
        byte[] image;
        if (install) {
            image = Verified(exe, basis);
            Residency.Apply(image, basis);
            if (!File.Exists(backup)) Commit(exe, Verified(exe, basis), from, basis, true);
        } else {
            image = Verified(backup, basis);
        }
        int to = install ? basis + 2 : basis;
        Commit(exe, image, from, to, false);
        return to;
    }
}
