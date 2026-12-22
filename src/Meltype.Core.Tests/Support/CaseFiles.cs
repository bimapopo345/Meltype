// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Meltype Contributors

namespace Meltype.Tests;

/// <summary>
/// Typing/ の下のフォルダーの TSV。1 行に「入力&lt;Tab&gt;期待」で、1 行を 1 件のテストにする。
/// # で始まるタブの無い行はコメント (#30b0e8 のように # で始まる入力もあるので、# だけではコメントにしない)。
/// </summary>
internal static class CaseFiles
{
    public static string Folder(string name)
    {
        var root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "Meltype.sln"))) root = Path.GetDirectoryName(root) ?? throw new InvalidOperationException("リポジトリ (Meltype.sln) が見つからない");
        return Path.Combine(root, "src", "Meltype.Core.Tests", "Typing", name);
    }

    public static IEnumerable<TheoryDataRow<string, int, string, string>> Read(string name)
    {
        var folder = Folder(name);
        foreach (var path in Directory.GetFiles(folder, "*.tsv", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            var file = Path.GetRelativePath(folder, path).Replace('\\', '/');
            var lines = File.ReadAllLines(path);
            for (var i = 0; i < lines.Length; i++)
            {
                if (lines[i].Length == 0 || (lines[i].StartsWith('#') && !lines[i].Contains('\t'))) continue;
                if (lines[i].Split('\t') is not [{ Length: > 0 } typed, var expected])
                    throw new FormatException($"{file}:{i + 1} は「入力<Tab>期待」の形ではありません: {lines[i]}");
                yield return new(file, i + 1, typed, expected) { TestDisplayName = $"{file}:{i + 1} {typed}" };
            }
        }
    }
}
