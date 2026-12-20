using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace ShuffleMemory {
internal sealed class Update {
    const string Feed = "https://api.github.com/repositories/1503922247/releases?per_page=30";
    const string Downloads = "https://github.com/wilfredting/midway-shuffle-helper/releases/download/";
    const int MaxBytes = 8 * 1024 * 1024;
    internal readonly string Number, FileName;
    readonly string url, digest;

    [DataContract]
    sealed class Release {
        [DataMember] public string tag_name { get; set; }
        [DataMember] public bool draft { get; set; }
        [DataMember] public bool prerelease { get; set; }
        [DataMember] public Asset[] assets { get; set; }
    }
    [DataContract]
    sealed class Asset {
        [DataMember] public string name { get; set; }
        [DataMember] public string state { get; set; }
        [DataMember] public string browser_download_url { get; set; }
        [DataMember] public string digest { get; set; }
    }

    Update(string number, Asset asset) {
        Number = number;
        FileName = asset.name;
        url = asset.browser_download_url;
        digest = asset.digest;
    }

    // The fourth field sorts numbered betas below the stable release.
    static Version Parse(string number) {
        var match = Regex.Match(number, @"\A([0-9]{1,6}\.[0-9]{1,6}\.[0-9]{1,6})(?:-beta\.([1-9][0-9]{0,5}))?\z");
        if (!match.Success) return null;
        var core = new Version(match.Groups[1].Value);
        return new Version(core.Major, core.Minor, core.Build,
            match.Groups[2].Success ? int.Parse(match.Groups[2].Value) : int.MaxValue);
    }

    internal static Update Select(byte[] json, string installed) {
        var current = Parse(installed);
        if (current == null) throw new InvalidDataException("Unknown installed version.");
        var reader = new DataContractJsonSerializer(typeof(Release[]));
        Release[] releases;
        using (var stream = new MemoryStream(json)) releases = (Release[])reader.ReadObject(stream);
        if (releases == null || releases.Length == 0) throw new InvalidDataException("Empty release feed.");
        Release newest = null;
        var best = current;
        foreach (var release in releases) {
            if (release == null || release.draft || release.tag_name == null || !release.tag_name.StartsWith("v", StringComparison.Ordinal)) continue;
            var version = Parse(release.tag_name.Substring(1));
            if (version == null || version <= best) continue;
            if (current.Revision == int.MaxValue && (release.prerelease || version.Revision != int.MaxValue)) continue;
            best = version;
            newest = release;
        }
        if (newest == null) return null;
        string number = newest.tag_name.Substring(1);
        string file = "Midway-Shuffle-Helper-" + number + "-win-x64.zip";
        var asset = (newest.assets ?? new Asset[0]).SingleOrDefault(a => a != null && a.name == file);
        if (asset == null || asset.state != "uploaded" || asset.browser_download_url != Downloads + newest.tag_name + "/" + file ||
            !Regex.IsMatch(asset.digest ?? "", @"\Asha256:[a-f0-9]{64}\z"))
            throw new InvalidDataException("Windows release is incomplete.");
        return new Update(number, asset);
    }

    static async Task<byte[]> Get(string url, CancellationToken cancel) {
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
        var handler = new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false };
        using (var client = new HttpClient(handler)) {
            client.Timeout = TimeSpan.FromSeconds(20);
            client.MaxResponseContentBufferSize = MaxBytes;
            client.DefaultRequestHeaders.UserAgent.ParseAdd("MidwayShuffleHelper/1.0");
            using (var response = await client.GetAsync(url, cancel).ConfigureAwait(false)) {
                if (response.IsSuccessStatusCode) return await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                var target = response.Headers.Location;
                if (url == Feed || response.StatusCode != HttpStatusCode.Found || target == null || !target.IsAbsoluteUri ||
                    target.Scheme != "https" || target.Host != "release-assets.githubusercontent.com" ||
                    !target.IsDefaultPort || target.UserInfo.Length != 0) throw new HttpRequestException("GitHub request failed.");
                using (var download = await client.GetAsync(target, cancel).ConfigureAwait(false)) {
                    download.EnsureSuccessStatusCode();
                    return await download.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                }
            }
        }
    }

    internal static async Task<Update> Check(string installed, CancellationToken cancel) {
        return Select(await Get(Feed, cancel).ConfigureAwait(false), installed);
    }

    internal async Task<byte[]> Download(CancellationToken cancel) {
        byte[] bytes = await Get(url, cancel).ConfigureAwait(false);
        Verify(bytes);
        return bytes;
    }

    void Verify(byte[] bytes) {
        using (var sha = SHA256.Create()) {
            string hash = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
            if ("sha256:" + hash != digest) throw new InvalidDataException("ZIP checksum mismatch.");
        }
    }

    internal static bool Temporary(string file) {
        return Path.GetFullPath(file).StartsWith(Path.GetFullPath(Path.GetTempPath()).TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)
            || file.IndexOf(".rartemp\\", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    // Never extract paths supplied by the archive. Stage only the expected executable,
    // beside the existing file so Windows can replace it and retain a backup.
    internal void Install(byte[] bytes, string path, string installed) {
        Verify(bytes);
        if (Parse(installed) == null || Parse(Number) <= Parse(installed) || !Matches(path, installed, Program.Product))
            throw new InvalidDataException("Installed version has changed.");
        string stem = path + "." + Guid.NewGuid().ToString("N");
        string stage = stem + ".tmp";
        bool created = false;
        try {
            using (var archive = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read)) {
                var entries = archive.Entries.Where(e => e.FullName == "MidwayShuffleHelper.exe").ToList();
                if (entries.Count != 1 || entries[0].Length < 1 || entries[0].Length > MaxBytes)
                    throw new InvalidDataException("Unexpected Windows package.");
                using (var input = entries[0].Open())
                using (var output = new FileStream(stage, FileMode.CreateNew, FileAccess.Write, FileShare.None)) {
                    created = true;
                    var buffer = new byte[32768];
                    int count;
                    while ((count = input.Read(buffer, 0, buffer.Length)) > 0) {
                        if (output.Length + count > entries[0].Length) throw new InvalidDataException("Invalid size.");
                        output.Write(buffer, 0, count);
                    }
                    if (output.Length != entries[0].Length) throw new InvalidDataException("Truncated update.");
                }
            }
            if (!Matches(stage, Number, Program.Name)) throw new InvalidDataException("Unexpected product version.");
            File.Replace(stage, path, stem + ".bak");
        } finally {
            if (created && File.Exists(stage)) File.Delete(stage);
        }
    }

    static bool Matches(string path, string version, string product) {
        var info = FileVersionInfo.GetVersionInfo(path);
        return info.ProductName == product && info.ProductVersion == version;
    }
}
}
