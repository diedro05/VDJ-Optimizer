using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace VirtualDJPerformanceOptimizer
{
    public sealed class UpdateCheckResult
    {
        public bool Success { get; init; }
        public bool IsUpdateAvailable { get; init; }
        public string LatestVersion { get; init; } = UpdateService.CurrentVersion;
        public string ReleaseTitle { get; init; } = "";
        public string ReleaseNotes { get; init; } = "";
        public string? DownloadUrl { get; init; }
        public string? AssetFileName { get; init; }
        public string? HtmlUrl { get; init; }
        public string? ErrorMessage { get; init; }
    }

    public static class UpdateService
    {
        // =====================================================================
        // GITHUB REPOSITORY CONFIGURATION
        // Set GitHubOwner and GitHubRepo to match your GitHub account and repository
        // =====================================================================
        public const string GitHubOwner = "diedro05";
        public const string GitHubRepo = "VDJ-Optimizer";
        public const string CurrentVersion = "1.0.0";

        private static readonly HttpClient Http = CreateHttpClient();

        private static HttpClient CreateHttpClient()
        {
            var client = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(12)
            };
            client.DefaultRequestHeaders.UserAgent.ParseAdd($"VDJOptimizer/{CurrentVersion}");
            client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            return client;
        }

        public static async Task<UpdateCheckResult> CheckForUpdatesAsync()
        {
            try
            {
                string apiUrl = $"https://api.github.com/repos/{GitHubOwner}/{GitHubRepo}/releases/latest";
                using HttpResponseMessage response = await Http.GetAsync(apiUrl);

                if (!response.IsSuccessStatusCode)
                {
                    string reason = (int)response.StatusCode == 404
                        ? (Localization.IsEnglish
                            ? $"No published releases found at github.com/{GitHubOwner}/{GitHubRepo}."
                            : $"No se encontraron versiones publicadas en github.com/{GitHubOwner}/{GitHubRepo}.")
                        : $"HTTP {(int)response.StatusCode} ({response.ReasonPhrase})";

                    return new UpdateCheckResult
                    {
                        Success = false,
                        ErrorMessage = reason
                    };
                }

                string json = await response.Content.ReadAsStringAsync();
                using JsonDocument doc = JsonDocument.Parse(json);
                JsonElement root = doc.RootElement;

                string tagName = root.TryGetProperty("tag_name", out var tagEl) ? (tagEl.GetString() ?? "") : "";
                string releaseTitle = root.TryGetProperty("name", out var nameEl) ? (nameEl.GetString() ?? tagName) : tagName;
                string body = root.TryGetProperty("body", out var bodyEl) ? (bodyEl.GetString() ?? "") : "";
                string htmlUrl = root.TryGetProperty("html_url", out var htmlEl)
                    ? (htmlEl.GetString() ?? $"https://github.com/{GitHubOwner}/{GitHubRepo}/releases")
                    : $"https://github.com/{GitHubOwner}/{GitHubRepo}/releases";

                string cleanRemoteVer = CleanVersionString(tagName);
                bool isNewer = IsRemoteVersionNewer(CurrentVersion, cleanRemoteVer);

                string? exeUrl = null;
                string? exeName = null;
                string? zipUrl = null;
                string? zipName = null;

                if (root.TryGetProperty("assets", out var assetsEl) && assetsEl.ValueKind == JsonValueKind.Array)
                {
                    foreach (JsonElement asset in assetsEl.EnumerateArray())
                    {
                        string assetName = asset.TryGetProperty("name", out var an) ? (an.GetString() ?? "") : "";
                        string dlUrl = asset.TryGetProperty("browser_download_url", out var du) ? (du.GetString() ?? "") : "";
                        if (string.IsNullOrWhiteSpace(assetName) || string.IsNullOrWhiteSpace(dlUrl))
                            continue;

                        if (assetName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                        {
                            exeUrl = dlUrl;
                            exeName = assetName;
                            break;
                        }
                        if (assetName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && zipUrl == null)
                        {
                            zipUrl = dlUrl;
                            zipName = assetName;
                        }
                    }
                }

                string? chosenUrl = exeUrl ?? zipUrl;
                string? chosenName = exeName ?? zipName;

                if (string.IsNullOrWhiteSpace(body))
                {
                    body = Localization.IsEnglish
                        ? "Performance improvements and bug fixes."
                        : "Mejoras de rendimiento y correcciones.";
                }
                else if (body.Length > 650)
                {
                    body = body.Substring(0, 647) + "...";
                }

                return new UpdateCheckResult
                {
                    Success = true,
                    IsUpdateAvailable = isNewer,
                    LatestVersion = string.IsNullOrWhiteSpace(cleanRemoteVer) ? tagName : cleanRemoteVer,
                    ReleaseTitle = releaseTitle,
                    ReleaseNotes = body,
                    DownloadUrl = chosenUrl,
                    AssetFileName = chosenName,
                    HtmlUrl = htmlUrl
                };
            }
            catch (Exception ex)
            {
                return new UpdateCheckResult
                {
                    Success = false,
                    ErrorMessage = ex.Message
                };
            }
        }

        public static async Task DownloadAndInstallUpdateAsync(UpdateCheckResult info, Action<int>? onProgress = null)
        {
            if (string.IsNullOrWhiteSpace(info.DownloadUrl))
            {
                if (!string.IsNullOrWhiteSpace(info.HtmlUrl))
                {
                    Process.Start(new ProcessStartInfo(info.HtmlUrl) { UseShellExecute = true });
                }
                return;
            }

            string? currentExe = Environment.ProcessPath;
            if (string.IsNullOrWhiteSpace(currentExe) || !File.Exists(currentExe))
                throw new InvalidOperationException(Localization.IsEnglish
                    ? "Could not locate current executable path."
                    : "No se pudo obtener la ruta del ejecutable actual.");

            if (Path.GetFileName(currentExe).Equals("dotnet.exe", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(Localization.T("UpdDevModeMsg"));

            string tempDir = Path.GetTempPath();
            string tempDownloadPath = Path.Combine(tempDir, $"VDJOptimizer_dl_{Guid.NewGuid():N}.tmp");
            string stagedExePath = Path.Combine(tempDir, $"VDJOptimizer_new_{Guid.NewGuid():N}.exe");

            try
            {
                using (var dlClient = new HttpClient { Timeout = TimeSpan.FromMinutes(5) })
                {
                    dlClient.DefaultRequestHeaders.UserAgent.ParseAdd($"VDJOptimizer/{CurrentVersion}");
                    using HttpResponseMessage resp = await dlClient.GetAsync(info.DownloadUrl, HttpCompletionOption.ResponseHeadersRead);
                    resp.EnsureSuccessStatusCode();

                    long? totalBytes = resp.Content.Headers.ContentLength;
                    await using Stream contentStream = await resp.Content.ReadAsStreamAsync();
                    await using (var fs = new FileStream(tempDownloadPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true))
                    {
                        byte[] buffer = new byte[81920];
                        long totalRead = 0;
                        int lastPct = -1;
                        int read;
                        while ((read = await contentStream.ReadAsync(buffer, 0, buffer.Length)) > 0)
                        {
                            await fs.WriteAsync(buffer, 0, read);
                            totalRead += read;
                            if (totalBytes.HasValue && totalBytes.Value > 0)
                            {
                                int pct = (int)Math.Clamp((totalRead * 100L) / totalBytes.Value, 0, 100);
                                if (pct != lastPct)
                                {
                                    lastPct = pct;
                                    onProgress?.Invoke(pct);
                                }
                            }
                        }
                    }
                }

                if (!string.IsNullOrWhiteSpace(info.AssetFileName) &&
                    info.AssetFileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    using ZipArchive archive = ZipFile.OpenRead(tempDownloadPath);
                    ZipArchiveEntry? exeEntry = archive.Entries.FirstOrDefault(e =>
                        e.Name.Equals("VDJOptimizer.exe", StringComparison.OrdinalIgnoreCase))
                        ?? archive.Entries.FirstOrDefault(e =>
                            e.Name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase));

                    if (exeEntry == null)
                        throw new InvalidOperationException(Localization.IsEnglish
                            ? "The downloaded ZIP archive does not contain VDJOptimizer.exe."
                            : "El archivo ZIP descargado no contiene VDJOptimizer.exe.");

                    exeEntry.ExtractToFile(stagedExePath, overwrite: true);
                    TryDelete(tempDownloadPath);
                }
                else
                {
                    File.Move(tempDownloadPath, stagedExePath, overwrite: true);
                }

                var fi = new FileInfo(stagedExePath);
                if (!fi.Exists || fi.Length < 50_000)
                    throw new InvalidOperationException(Localization.IsEnglish
                        ? "Downloaded update file appears incomplete or corrupted."
                        : "El archivo descargado parece estar incompleto o dañado.");

                int pid = Environment.ProcessId;
                string batPath = Path.Combine(tempDir, $"vdj_apply_update_{pid}.bat");
                string batScript = $@"@echo off
chcp 65001 >nul
:waitloop
tasklist /FI ""PID eq {pid}"" 2>nul | find ""{pid}"" >nul
if %errorlevel%==0 (
    timeout /t 1 /nobreak >nul
    goto waitloop
)
timeout /t 1 /nobreak >nul
copy /Y ""{stagedExePath}"" ""{currentExe}"" >nul
if %errorlevel% neq 0 (
    move /Y ""{stagedExePath}"" ""{currentExe}"" >nul
)
del /Q ""{stagedExePath}"" >nul 2>nul
start """" ""{currentExe}""
del ""%~f0""
";
                File.WriteAllText(batPath, batScript, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

                Process.Start(new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = $"/c \"{batPath}\"",
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    WindowStyle = ProcessWindowStyle.Hidden
                });
            }
            catch
            {
                TryDelete(tempDownloadPath);
                TryDelete(stagedExePath);
                throw;
            }
        }

        private static string CleanVersionString(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return "";

            string s = raw.Trim();
            if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase))
                s = s.Substring(1);

            int dashIdx = s.IndexOf('-');
            if (dashIdx > 0)
                s = s.Substring(0, dashIdx);

            return s.Trim();
        }

        private static bool IsRemoteVersionNewer(string localStr, string remoteStr)
        {
            if (!TryParseNormalizedVersion(localStr, out Version? localVer) ||
                !TryParseNormalizedVersion(remoteStr, out Version? remoteVer))
            {
                return false;
            }
            return remoteVer > localVer;
        }

        private static bool TryParseNormalizedVersion(string verText, out Version? version)
        {
            version = null;
            string clean = CleanVersionString(verText);
            if (string.IsNullOrWhiteSpace(clean))
                return false;

            string[] parts = clean.Split('.');
            if (parts.Length == 1 && int.TryParse(parts[0], out int maj))
            {
                version = new Version(maj, 0, 0);
                return true;
            }
            if (parts.Length == 2 && int.TryParse(parts[0], out int maj2) && int.TryParse(parts[1], out int min2))
            {
                version = new Version(maj2, min2, 0);
                return true;
            }
            return Version.TryParse(clean, out version);
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch { }
        }
    }
}
