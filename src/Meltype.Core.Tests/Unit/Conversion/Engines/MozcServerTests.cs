// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Meltype Contributors

using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.Versioning;
using Google.Protobuf;
using Meltype.Conversion.Engines;
using Meltype.DevTools;
using Mozc.Commands;
using Mozc.Ipc;

namespace Meltype.Tests;

public static class MozcServerTests
{
    [Fact]
    public static void Start_ReturnsFalseWhenWindowsServerExitsBeforeConnecting()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var directory = new TempDirectory();
        // 引数なしですぐ終了するプログラムで、IPC を開く前に終了する mozc_server を再現する。
        using var mozc = new MozcServer(Path.Combine(Environment.SystemDirectory, "hostname.exe"), directory.Path);
        Assert.False(mozc.Start());
        Assert.True(mozc.IsInstalled);
    }

    [Fact]
    public static async Task Reading_ReturnsNullWhenWindowsServerStopsAnswering()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var directory = new TempDirectory();
        using var stop = new CancellationTokenSource();
        // 動いていない PID にして、同梱のものと違う mozc_server として扱われないようにする
        var info = new IPCPathInfo { Key = Guid.NewGuid().ToString("N"), ProtocolVersion = 3, ProcessId = int.MaxValue };
        File.WriteAllBytes(directory.File("session.ipc"), info.ToByteArray());
        using var pipe = new NamedPipeServerStream($"mozc.{info.Key}.session", PipeDirection.InOut, 1, PipeTransmissionMode.Message, PipeOptions.Asynchronous);
        var server = AnswerOnce(pipe, stop.Token);
        using var mozc = new MozcServer(Path.Combine(Environment.SystemDirectory, "hostname.exe"), directory.Path);
        Assert.True(mozc.Start());
        // 時間切れが働かないと返らないので、テストが止まらないように待つ時間に上限を付ける
        var reading = await Task.Run(() => mozc.Reading("漢字")).WaitAsync(TimeSpan.FromSeconds(20));
        await stop.CancelAsync();
        Assert.Null(reading);
        Assert.True(await server);
    }

    /// <summary>1 つ目の要求 (接続の確認) にだけ答え、2 つ目は受け取っても答えない。2 つ目を受け取ったら true。</summary>
    [SupportedOSPlatform("windows")]
    private static async Task<bool> AnswerOnce(NamedPipeServerStream pipe, CancellationToken stop)
    {
        var request = new byte[65536];
        await pipe.WaitForConnectionAsync(stop);
        if (await pipe.ReadAsync(request, stop) == 0) return false;
        await pipe.WriteAsync(new Output { ErrorCode = Output.Types.ErrorCode.SessionSuccess }.ToByteArray(), stop);
        pipe.WaitForPipeDrain();
        pipe.Disconnect();
        await pipe.WaitForConnectionAsync(stop);
        return await pipe.ReadAsync(request, stop) > 0;
    }

    [Theory]
    [InlineData(2u)] // IPC の版が違う
    [InlineData(3u)] // 同梱のものと違う実行ファイル
    public static void Start_DoesNotKillProcessNamedInKeyFile(uint protocolVersion)
    {
        // キーのファイルの PID は、PID の再利用で無関係なプロセスを指すことがある
        if (OperatingSystem.IsWindows()) return;
        using var directory = new TempDirectory();
        var server = directory.Write("mozc_server", "#!/bin/sh\nexit 0\n");
        File.SetUnixFileMode(server, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        var profile = directory.File("profile");
        Directory.CreateDirectory(profile);
        // 標準入力を開いたままにすると、sh は終了しない
        using var unrelated = Process.Start(new ProcessStartInfo("/bin/sh") { RedirectStandardInput = true })!;
        try
        {
            var info = new IPCPathInfo { Key = Guid.NewGuid().ToString("N"), ProtocolVersion = protocolVersion, ProcessId = (uint)unrelated.Id };
            File.WriteAllBytes(Path.Combine(profile, ".session.ipc"), info.ToByteArray());
            using var mozc = new MozcServer(server, profile);
            Assert.False(mozc.Start());
            Assert.False(unrelated.HasExited);
        }
        finally
        {
            unrelated.Kill();
            unrelated.WaitForExit();
        }
    }
}
