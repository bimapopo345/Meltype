// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Meltype Contributors

using Meltype.Libraries.Chars;
using Meltype.Libraries.Lexicon;

namespace Meltype.Dictionary;

/// <summary>読みの中に見つけた書き間違い。Start と Length は読み (カタカナ) の中の位置。</summary>
internal readonly record struct Misspelling(int Start, int Length, string Wrong, string Right);

/// <summary>
/// よくある書き間違い (ブレスレッド → ブレスレット、シュミレーション → シミュレーション) の辞書。「もしかして」に使う。
/// did-you-mean.txt (ユーザーの misspellings.txt も同じ形式) の 1 行は「誤り[Tab]正しい形」。どちらも読み (カタカナ・ひらがな) で書く。
/// 書いてある誤りだけを見つける。濁点・促音・長音・小書き文字の違いを無視して正しい形と比べると、別の正しい語 (ジャンプ と シャンプー) や、
/// 正しい形の後ろに続く語の促音 (パスワードって) まで誤りにする (#3251)。
/// 古い misspellings.txt に残っている「正しい形」だけの行は読み飛ばす。
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711:Identifiers should not have incorrect suffix", Justification = "日本語入力の辞書を表す既存の公開名。コレクション型を表すものではない。")]
internal sealed class MisspellingDictionary
{
    private readonly Dictionary<string, string> _wrong = new(StringComparer.Ordinal);
    private readonly HashSet<string> _right = new(StringComparer.Ordinal);

    public static MisspellingDictionary Load(string? userDirectory)
    {
        var dictionary = new MisspellingDictionary();
        dictionary.AddText(Libraries.Lexicon.DictionarySource.ReadEmbedded("did-you-mean.txt"));
        Config.DataFile.LoadUserText(userDirectory, "misspellings.txt", "ユーザーの書き間違い辞書", dictionary.AddText);
        return dictionary;
    }

    public void AddText(string text)
    {
        foreach (var line in Libraries.Lexicon.DictionarySource.LinesWithoutComments(text))
        {
            var parts = line.Split('\t', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length >= 2) Add(KanaChars.ToKatakana(parts[0]), KanaChars.ToKatakana(parts[1]));
        }
    }

    public void Add(string wrong, string right)
    {
        if (wrong.Length == 0 || right.Length == 0 || wrong == right) return;
        _wrong[wrong] = right;
        _right.Add(right);
    }

    /// <summary>読み (ひらがな・カタカナ) の中から書き間違いを 1 つ探す。無ければ null。</summary>
    internal Misspelling? Find(string reading)
    {
        var text = KanaChars.ToKatakana(reading);
        // 長いものを優先
        Misspelling? best = null;
        foreach (var (wrong, right) in _wrong)
        {
            var index = text.IndexOf(wrong, StringComparison.Ordinal);
            if (index < 0 || best is { } b && b.Length >= wrong.Length) continue;
            // 正しい形の一部として出てきただけ (シミュレーション の中の …) なら誤りではない。
            if (IsInsideRight(text, index, wrong.Length)) continue;
            best = new Misspelling(index, wrong.Length, wrong, right);
        }
        return best;
    }

    private bool IsInsideRight(string text, int start, int length)
    {
        foreach (var right in _right)
        {
            if (right.Length <= length) continue;
            for (var from = Math.Max(0, start + length - right.Length); from <= start && from + right.Length <= text.Length; from++)
            {
                if (string.CompareOrdinal(text, from, right, 0, right.Length) == 0) return true;
            }
        }
        return false;
    }
}
