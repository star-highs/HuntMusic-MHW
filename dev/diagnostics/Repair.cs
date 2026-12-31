using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Cache;
using System.Security.Cryptography;
using System.Threading;

// csc is invoked directly. Without this attribute CLR 4 can select the legacy
// SSL3/TLS 1.0 defaults even when compiling against the 4.7 reference pack.
[assembly:System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.7")]

// Only these fixed, non-sensitive messages and numeric codes go into reports.
internal sealed class RepairError : Exception
{
    internal RepairError(string message) : base(message) {}
}

internal enum RepairState { Failed, Cancelled, Restart, Verified, Changed }

internal sealed class RepairResult
{
    internal readonly RepairState State;
    internal string Message;
    internal RepairResult(RepairState state, string message) { State = state; Message = message; }

    internal static RepairResult FromExit(int value, bool ready)
    {
        int code = ((uint)value & 0xFFFF0000u) == 0x80070000u ? value & 0xFFFF : value;
        switch (code)
        {
            case 0:
                return ready ? new RepairResult(RepairState.Verified,
                    "已复查到配套的 .NET 桌面运行时 x64。请完全退出并重新打开 Steam，然后启动游戏。") :
                    new RepairResult(RepairState.Failed,
                    "安装器已退出，但复查仍未找到可用的桌面运行时。请把脱敏报告和故障时间反馈给仓库作者 star-highs。");
            case 1602: case 1223:
                return new RepairResult(RepairState.Cancelled, "已取消系统授权或安装。");
            case 3010: case 1641:
                return new RepairResult(RepairState.Restart, "微软安装器要求重启。请保存工作，手动重启电脑后重新检查。");
            default:
                return new RepairResult(RepairState.Failed, "微软安装器返回错误 0x" + value.ToString("X8") + "。");
        }
    }
}

internal static class RuntimeRepair
{
    // https://builds.dotnet.microsoft.com/dotnet/release-metadata/10.0/releases.json
    // 2026-12-08 windowsdesktop.files[rid=win-x64], EXE (not the SDK, Core, or ZIP).
    internal const string Version = "10.0.16";
    internal const string FileName = "windowsdesktop-runtime-" + Version + "-win-x64.exe";
    internal const string Url = "https://builds.dotnet.microsoft.com/dotnet/WindowsDesktop/" + Version + "/" + FileName;
    internal const string Hash = "1e4789b5cae57483bf4f2f1e8fe7580e0fec466fb440eefd39230765b2eed77f" +
        "32bcbe661ca3bc68450446ffb082798c3e628a0388f53096a738a464bf13d58d";
    internal const int Bytes = 60025416;

    internal static void CheckResponse(Uri address, int status, long count)
    {
        if (address == null || address.OriginalString != Url || status != 200)
            throw new RepairError("微软下载地址或响应不符合预期，已拒绝跳转。");
        if (count != -1 && count != Bytes) throw new RepairError("微软安装包大小不符。");
    }

    internal static void Copy(Stream source, Stream target, Action<int> progress, CancellationToken token)
    {
        var chunk = new byte[65536];
        int total = 0, percent = -1;
        while (true)
        {
            token.ThrowIfCancellationRequested();
            int n = source.Read(chunk, 0, chunk.Length);
            if (n == 0) break;
            if (n > Bytes - total) throw new RepairError("下载超过指定安装包大小。");
            target.Write(chunk, 0, n);
            total += n;
            int current = (int)(100L * total / Bytes);
            if (current != percent) progress(percent = current);
        }
        if (total != Bytes) throw new RepairError("下载中断，文件不完整。");
    }

    // No redirects, URL parameters, default credentials, persisted response cache
    // or custom certificate callbacks. The caller has already received consent.
    internal static void Download(Stream target, Action<int> progress, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var request = WebRequest.CreateHttp(Url);
        request.AllowAutoRedirect = false;
        request.UseDefaultCredentials = false;
        request.CachePolicy = new RequestCachePolicy(RequestCacheLevel.NoCacheNoStore);
        request.Timeout = 30000;
        request.ReadWriteTimeout = 15000;
        using (var deadline = CancellationTokenSource.CreateLinkedTokenSource(token))
        using (var stop = CancellationTokenSource.CreateLinkedTokenSource(deadline.Token))
        {
            deadline.CancelAfter(TimeSpan.FromMinutes(5));
            stop.CancelAfter(TimeSpan.FromSeconds(30));
            try
            {
                using (stop.Token.Register(request.Abort))
                using (var response = (HttpWebResponse)request.GetResponse())
                {
                    CheckResponse(response.ResponseUri, (int)response.StatusCode, response.ContentLength);
                    using (var input = response.GetResponseStream())
                        Copy(input, target, p => {
                            stop.CancelAfter(TimeSpan.FromSeconds(30));
                            progress(p);
                        }, stop.Token);
                }
            }
            catch (Exception) when (stop.IsCancellationRequested)
            {
                token.ThrowIfCancellationRequested();
                throw new RepairError("微软安装包下载超时。");
            }
        }
    }

    internal static void CheckDigest(Stream stream)
    {
        stream.Position = 0;
        using (var hash = SHA512.Create())
        {
            if (stream.Length != Bytes || !string.Equals(BitConverter.ToString(hash.ComputeHash(stream)).Replace("-", ""),
                Hash, StringComparison.OrdinalIgnoreCase)) throw new RepairError("微软安装包 SHA-512 不匹配。");
        }
        stream.Position = 0;
    }

    static int Install(string path)
    {
        // The Microsoft installer presents its own UI and controls elevation.
        using (var process = Process.Start(new ProcessStartInfo(path, "/install /norestart") {
            UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(path)
        }))
        {
            if (process == null) throw new RepairError("未能打开微软安装器。");
            process.WaitForExit();
            return process.ExitCode;
        }
    }

    internal static RepairResult Run(string root, StartupFailure failure, CancellationToken token,
        Action<int> progress, Func<bool> enterInstaller)
    {
        return Execute(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), token, progress,
            enterInstaller, () => BootReport.Run(root, false, failure), Download, CheckDigest, MicrosoftTrust.Verify, Install);
    }

    // Substitutions exist only inside assembly-level tests. The WinExe exposes
    // no path, URL, trust override, automatic consent, or installer command.
    internal static RepairResult Execute(string local, CancellationToken token, Action<int> progress,
        Func<bool> enterInstaller, Func<BootReport> rescan,
        Action<Stream, Action<int>, CancellationToken> download, Action<Stream> digest,
        Action<FileStream> trust, Func<string, int> install)
    {
        RepairFile stage = null;
        RepairResult result;
        var changed = new RepairResult(RepairState.Changed, "运行环境或整包文件已变化。请按最新诊断核对。");
        string action = "复查运行环境";
        try
        {
            token.ThrowIfCancellationRequested();
            if (!rescan().OfferInstall) return changed;
            action = "准备临时文件";
            using (stage = new RepairFile(local))
            {
                action = "下载微软安装包";
                stage.Write(output => download(output, progress, token));
                token.ThrowIfCancellationRequested();
                progress(-1);
                action = "校验微软安装包";
                using (var read = stage.Lock())
                {
                    digest(read);
                    token.ThrowIfCancellationRequested();
                    trust(read);
                    token.ThrowIfCancellationRequested();
                    if (!rescan().OfferInstall) result = changed;
                    else
                    {
                        // Switch the UI synchronously so closing/cancelling a download
                        // can never race the handoff to the Microsoft installer.
                        if (!enterInstaller()) throw new OperationCanceledException();
                        stage.Recheck(read);
                        token.ThrowIfCancellationRequested();
                        action = "运行微软安装器";
                        int code;
                        try { code = install(read.Name); }
                        catch (Win32Exception e) when (e.NativeErrorCode == 1223) { code = 1223; }
                        action = "复查运行环境";
                        bool ready = false;
                        try { ready = rescan().RuntimeReady; }
                        catch { /* Never lose a cancellation or reboot code, or infer success from exit 0. */ }
                        result = RepairResult.FromExit(code, ready);
                    }
                }
            }
        }
        catch (OperationCanceledException) { result = new RepairResult(RepairState.Cancelled, "已取消下载或校验。"); }
        catch (RepairError e) { result = new RepairResult(RepairState.Failed, e.Message); }
        catch (WebException e)
        {
            e.Response?.Dispose();
            result = new RepairResult(RepairState.Failed, "无法从微软下载（" + e.Status + "）。请检查网络或使用官方手动入口。");
        }
        catch (Exception e)
        {
            result = new RepairResult(RepairState.Failed, action + "失败（0x" + e.HResult.ToString("X8") + "）。");
        }
        if (stage != null && !stage.Cleaned)
            result.Message += " 临时文件被占用或身份已变化，未完成清理。";
        return result;
    }
}
