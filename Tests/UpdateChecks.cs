using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace ShuffleMemory {
internal static class UpdateChecks {
    const string Previous = "0.1.0-beta.1";

    static void Assert(bool value, string message) {
        if (!value) throw new Exception(message);
    }

    static void Reject(Action action) {
        try { action(); }
        catch (InvalidDataException) { return; }
        throw new Exception("Invalid update was accepted.");
    }

    static string Release(string version, byte[] bytes) {
        string digest;
        using (var sha = SHA256.Create())
            digest = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        string name = "Midway-Shuffle-Helper-" + version + "-win-x64.zip";
        string url = "https://github.com/wilfredting/midway-shuffle-helper/releases/download/v" + version + "/" + name;
        return "{\"tag_name\":\"v" + version + "\",\"draft\":false,\"assets\":[{\"name\":\"" + name +
               "\",\"browser_download_url\":\"" + url + "\",\"state\":\"uploaded\",\"digest\":\"sha256:" + digest + "\"}]}";
    }

    static Update Pick(string version, params string[] releases) {
        return Update.Select(Encoding.UTF8.GetBytes("[" + string.Join(",",releases) + "]"), version);
    }

    static byte[] Package(string path, params string[] names) {
        using (var buffer = new MemoryStream()) {
            using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, true))
                foreach (string name in names)
                    using (var file = zip.CreateEntry(name).Open())
                    using (var input = File.OpenRead(path)) input.CopyTo(file);
            return buffer.ToArray();
        }
    }

    internal static void Run() {
        var empty = new byte[0];
        string ten = Release("1.0.0-beta.10",empty);
        string nine = Release("1.0.0-beta.9",empty);
        string stable = Release("1.0.0",empty);
        string legacy = ten.Replace("Midway-Shuffle-Helper-", "Shuffle-Memory-");
        string both = legacy.Substring(0,legacy.Length-2) + "," + ten.Substring(ten.IndexOf('[')+1);
        Assert(Pick("1.0.0-beta.5",both).FileName=="Midway-Shuffle-Helper-1.0.0-beta.10-win-x64.zip",
            "Choose the renamed package even if the Beta 4 asset comes first");
        Reject(() => Pick(Previous, legacy));
        Assert(Pick("1.0.0-beta.9",ten,nine).Number=="1.0.0-beta.10", "Sort betas numerically");
        Assert(Pick("1.0.0-beta.10",ten,nine)==null, "No reinstall or downgrade");
        Assert(Pick("1.0.0-beta.10",stable,ten).Number=="1.0.0", "Stable follows beta");
        Assert(Pick("1.0.0",Release("1.1.0-beta.1",empty))==null, "Stable channel");
        Assert(Pick(Previous,ten.Replace("false","true"),Release("invalid",empty))==null, "Ignore drafts and invalid tags");
        Reject(() => Pick(Previous,ten.Replace("github.com","example.org")));
        Reject(() => Pick(Previous,ten.Replace("sha256:","")));
        Reject(() => Pick(Previous,ten.Replace("-win-x64","-win-x86")));
        Reject(() => Pick(Previous,ten.Replace("uploaded","pending")));
        Assert(Update.Temporary(Path.Combine(Path.GetTempPath(),"MidwayShuffleHelper.exe")) &&
            Update.Temporary(@"D:\Rar$EXa12.rartemp\MidwayShuffleHelper.exe"), "Archive runs use Save ZIP");

        string current = typeof(UpdateChecks).Assembly.Location;
        string version = FileVersionInfo.GetVersionInfo(current).ProductVersion;
        string folder = Directory.CreateDirectory(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
            "update-test-" + Guid.NewGuid().ToString("N"))).FullName;
        string path = Path.Combine(folder,"MidwayShuffleHelper.exe");
        string fixture = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Previous.exe");
        File.Copy(fixture,path);
        try {
            var bytes = Package(current,"MidwayShuffleHelper.exe");
            var offer = Pick(Previous,Release(version,bytes));
            Reject(() => offer.Install(empty,path,Previous));
            Reject(() => offer.Install(bytes,path,"0.0.1-beta.1"));
            foreach (var invalid in new[] { Package(current,"../MidwayShuffleHelper.exe"), Package(current,"ShuffleMemory.exe"),
                     Package(current,"MidwayShuffleHelper.exe","MidwayShuffleHelper.exe"), Package(fixture,"MidwayShuffleHelper.exe") }) {
                var bad = Pick(Previous,Release(version,invalid));
                Reject(() => bad.Install(invalid,path,Previous));
            }
            using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read)) {
                try { offer.Install(bytes,path,Previous); throw new Exception("Replaced a locked file"); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
            Assert(File.ReadAllBytes(path).SequenceEqual(File.ReadAllBytes(fixture)) &&
                Directory.GetFiles(folder).Length==1, "Rejected update must leave the original intact");
            offer.Install(bytes,path,Previous);
            Assert(File.ReadAllBytes(path).SequenceEqual(File.ReadAllBytes(current)), "Install exact bytes");
            string backup = Directory.GetFiles(folder,"*.bak").Single();
            Assert(File.ReadAllBytes(backup).SequenceEqual(File.ReadAllBytes(fixture)), "Keep original backup");
            File.Delete(backup);
        } finally {
            File.Delete(path);
            Directory.Delete(folder);
        }
        Console.WriteLine("PASS   Release ordering, trusted asset, temporary folder, checksum, version, ZIP, install and backup");
    }
}
}
