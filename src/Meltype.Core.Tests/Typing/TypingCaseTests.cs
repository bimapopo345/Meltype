// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Meltype Contributors

namespace Meltype.Tests;

/// <summary>
/// Typing/Cases/ の TSV (<see cref="CaseFiles"/>) の 1 行を 1 件のテストにする。変換エンジンを使わない Meltype キーボード (<see cref="TypingHarness.Keyboard"/>) で
/// 打鍵列を打って Enter で確定し、確定した文字 (判定だけで決まる英字とかな) を比べる。
/// TSV は 1 行に「打鍵列&lt;Tab&gt;確定した文字」。コメントには、すぐ下のケースの理由を書く。
/// ケースはテーマのフォルダーに、テストの名前のファイルで足す (別々の Pull Request が同じファイルの末尾に足すと、コンフリクトする)。
/// </summary>
public static class TypingCaseTests
{
    public static IEnumerable<TheoryDataRow<string, int, string, string>> Cases() => CaseFiles.Read("Cases");

    [Theory]
    [MemberData(nameof(Cases))]
    public static void TypedAndEntered_CommitsTheExpectedText(string file, int line, string keys, string expected)
    {
        var k = new TypingHarness.Keyboard();
        k.Type(keys + "\n");
        Assert.Equal(expected, k.Host.Document, $"{file}:{line} {keys}");
    }
}
