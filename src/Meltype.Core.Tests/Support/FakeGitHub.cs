// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Meltype Contributors

using System.Net;
using System.Text.Json;

namespace Meltype.Tests;

/// <summary>GitHub のリリースの API とダウンロードの偽物。releases は API が返すリリースの一覧 (新しい順でなくてよい)。</summary>
internal sealed class FakeGitHub(params FakeGitHub.FakeRelease[] releases) : HttpMessageHandler
{
    public sealed record FakeRelease(string Tag, bool Draft = false, bool Prerelease = false, params string[] Assets);

    public List<Uri> Requests { get; } = [];

    /// <summary>ダウンロードで返すインストーラーの中身 (URL ごとに変わる)。</summary>
    public static byte[] Content(Uri url) => System.Text.Encoding.UTF8.GetBytes(url.AbsolutePath);

    public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

    /// <summary>ダウンロードの本文を返し始めたまま止める (通信が途中で止まったとき)。</summary>
    public bool StallDownloads { get; set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var url = request.RequestUri!;
        Requests.Add(url);
        if (Status != HttpStatusCode.OK) return Task.FromResult(new HttpResponseMessage(Status));
        if (url.Host == "downloads.example")
            return Task.FromResult(new HttpResponseMessage { Content = StallDownloads ? new StreamContent(new StalledStream()) : new ByteArrayContent(Content(url)) });
        object body = url.AbsolutePath.EndsWith("/latest", StringComparison.Ordinal)
            ? Json(releases.Where(r => !r.Draft && !r.Prerelease).MaxBy(r => r.Tag.TrimStart('v'), Comparer<string>.Create((a, b) => Config.ProjectInfo.CompareVersions(a, b) ?? 0))!)
            : releases.Select(Json).ToArray();
        return Task.FromResult(new HttpResponseMessage { Content = new StringContent(JsonSerializer.Serialize(body)) });
    }

    private static Dictionary<string, object> Json(FakeRelease release) => new()
    {
        ["tag_name"] = release.Tag,
        ["draft"] = release.Draft,
        ["prerelease"] = release.Prerelease,
        ["assets"] = release.Assets.Select(name => new Dictionary<string, string> { ["name"] = name, ["browser_download_url"] = $"https://downloads.example/{release.Tag}/{name}" }).ToArray(),
    };

    /// <summary>読むと、取り消されるまで何も返さない本文。</summary>
    private sealed class StalledStream : Stream
    {
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return 0;
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) => ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
