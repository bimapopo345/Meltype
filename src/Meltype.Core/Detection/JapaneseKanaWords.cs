// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Meltype Contributors

using Meltype.Libraries.Lexicon;

namespace Meltype.Detection;

/// <summary>日本語の辞書 (treat-as-japanese.txt) の語の、かなの集合。</summary>
internal sealed class JapaneseKanaWords
{
    private readonly PackedWordSet _words;

    public JapaneseKanaWords(IEnumerable<string> canonicalRomajiWords, RomajiDetector romaji)
    {
        var words = new List<string>();
        foreach (var word in canonicalRomajiWords)
        {
            var analysis = romaji.Analyze(word, final: true);
            if (!analysis.IsValid || analysis.Partial.Length > 0) continue;
            words.Add(analysis.Kana);
        }
        _words = PackedWordSet.FromWords(words);
    }

    /// <summary>辞書 (treat-as-japanese.txt) の日本語の語のかなか。</summary>
    public bool Contains(string kana) => _words.Contains(kana);
}
