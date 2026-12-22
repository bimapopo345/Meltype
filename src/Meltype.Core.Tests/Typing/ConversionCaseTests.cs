// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Meltype Contributors

namespace Meltype.Tests;

/// <summary>
/// Typing/ConversionCases/ の TSV (<see cref="CaseFiles"/>) の 1 行を、Mozc で変換して確かめる。比べ方は「報告の再現」と同じ (<see cref="Checks.Verify"/>)。
/// 今の実装で期待どおりにならない例は *.skip.tsv に置く (skip になる)。
/// mozc.data に語の辞書の語が入るので、このブランチでビルドした Mozc (環境変数 MELTYPE_MOZC) だけで確かめる。無ければ skip する (CI の core が用意する)。
/// </summary>
public sealed class ConversionCaseTests(ConversionCaseTests.Mozc mozc) : IClassFixture<ConversionCaseTests.Mozc>
{
    /// <summary>すべての例で使い回す Mozc (例ごとに起動すると時間がかかる)。</summary>
    public sealed class Mozc : IDisposable
    {
        private readonly Henkan _henkan = new(judgeOnly: false);
        internal Henkan Henkan => _henkan;
        public void Dispose() => _henkan.Shutdown();
    }

    public static IEnumerable<TheoryDataRow<string, int, string, string>> Cases()
    {
        var noMozc = string.IsNullOrEmpty(Environment.GetEnvironmentVariable("MELTYPE_MOZC"));
        foreach (var row in CaseFiles.Read("ConversionCases"))
        {
            if (row.Data.Item1.EndsWith(".skip.tsv", StringComparison.Ordinal)) row.Skip = "今の実装では期待どおりにならない";
            else if (noMozc) row.Skip = "MELTYPE_MOZC が無い";
            yield return row;
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Typed_ConvertsToTheExpectedText(string file, int line, string typed, string expected)
    {
        var result = Checks.Verify(mozc.Henkan, typed, expected);
        Assert.True(result.Ok, $"{file}:{line} {typed} → 期待: {expected} / 結果: {result.Actual} ({result.Kind})");
    }
}
