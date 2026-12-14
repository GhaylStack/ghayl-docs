using System.Diagnostics;
using System.Security.Cryptography;
using GhaylDocs.Framework.Storage.Services;
using GhaylDocs.Modules.Files.Domain;

namespace GhaylDocs.Modules.Files.Services;

/// <summary>Opt-in Windows scanner. Requires a private service-account temp directory.</summary>
internal sealed class WindowsDefenderScanner(IStorageService storage) : IFileScanner
{
    private const int MaxBytes = 50 * 1024 * 1024;

    public async ValueTask<ScanStatus> ScanAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        if (!OperatingSystem.IsWindows()) return ScanStatus.ScanFailed;
        var executable = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "Windows Defender", "MpCmdRun.exe");
        if (!File.Exists(executable)) return ScanStatus.ScanFailed;
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(60));
        var ct = deadline.Token;
        var download = await storage.DownloadAsync(storageKey, ct).ConfigureAwait(false);
        if (download is null) return ScanStatus.ScanFailed;
        await using var input = download.Stream;
        if (download.ContentLength is <= 0 or > MaxBytes) return ScanStatus.ScanFailed;
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".bin");
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        try
        {
            await using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                             81920, FileOptions.Asynchronous))
            {
                var buffer = new byte[81920];
                int count;
                while ((count = await input.ReadAsync(buffer, ct).ConfigureAwait(false)) != 0)
                {
                    if (output.Length + count > MaxBytes) return ScanStatus.ScanFailed;
                    hash.AppendData(buffer, 0, count);
                    await output.WriteAsync(buffer.AsMemory(0, count), ct).ConfigureAwait(false);
                }
                if (output.Length == 0 || (download.ContentLength is long length && length != output.Length))
                    return ScanStatus.ScanFailed;
            }

            using var process = Process.Start(new ProcessStartInfo(executable)
            {
                UseShellExecute = false, CreateNoWindow = true,
                ArgumentList = { "-Scan", "-ScanType", "3", "-File", path }
            });
            if (process is null) return ScanStatus.ScanFailed;
            try
            {
                await process.WaitForExitAsync(ct).ConfigureAwait(false);
            }
            finally
            {
                if (!process.HasExited) process.Kill();
            }
            // A successful remediation can also exit zero. Only accept unchanged bytes.
            if (process.ExitCode != 0 || !File.Exists(path)) return ScanStatus.ScanFailed;
            await using var verified = File.OpenRead(path);
            var after = await SHA256.HashDataAsync(verified, ct).ConfigureAwait(false);
            return CryptographicOperations.FixedTimeEquals(after, hash.GetHashAndReset())
                ? ScanStatus.Clean : ScanStatus.ScanFailed;
        }
        finally
        {
            File.Delete(path);
        }
    }
}
