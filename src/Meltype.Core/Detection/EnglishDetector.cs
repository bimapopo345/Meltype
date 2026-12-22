// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Meltype Contributors

using System.Collections.Frozen;

namespace Meltype.Detection;

/// <summary>
/// 明らかな英語・技術用語を検出する (設計書 §16)。
/// 語は知っている英単語 (DictionarySource.LoadEnglish) と固有名詞の小文字。
/// ローマ字として成立しない綴り (th, l, v, 子音連続 …) は RomajiDetector 側で英語扱いになる。
/// </summary>
internal sealed class EnglishDetector
{
    /// <summary>知っている英単語と固有名詞の小文字。</summary>
    internal WordList Words { get; }

    /// <summary>知っている英単語 (DictionarySource.LoadEnglish) だけ。固有名詞の小文字は入れない。</summary>
    private readonly FrozenSet<string>.AlternateLookup<ReadOnlySpan<char>> _known;

    public EnglishDetector(IEnumerable<string> known, IEnumerable<string> properLowercase)
    {
        var knownSet = known.ToFrozenSet(StringComparer.Ordinal);
        _known = knownSet.GetAlternateLookup<ReadOnlySpan<char>>();
        Words = new(knownSet.Concat(properLowercase));
    }

    /// <summary>知っている英単語 (DictionarySource.LoadEnglish) か。固有名詞の小文字だけの語 (wakatte) は false。</summary>
    internal bool IsKnownWord(ReadOnlySpan<char> lower) => _known.Contains(lower);

    public bool IsPrefix(ReadOnlySpan<char> letters) => letters.Length >= 2 && Words.HasPrefix(letters);

    public void Evaluate(string letters, List<Contribution> output)
    {
        if (letters.Length < 2) return;
        if (Words.ContainsWord(letters))
        {
            output.Add(new Contribution("English", 0, 4, "英語辞書の語と一致"));
        }
        else if (Words.HasPrefix(letters))
        {
            output.Add(new Contribution("English", 0, 3, "英語辞書の語の先頭と一致"));
        }
    }
}
