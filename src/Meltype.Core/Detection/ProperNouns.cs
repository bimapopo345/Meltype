// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Meltype Contributors

using System.Collections.Frozen;
using Meltype.Libraries.Lexicon;

namespace Meltype.Detection;

/// <summary>
/// 英語の固有名詞 (語の辞書の CLASS PROPER_NOUN で SPELLING のある語と、dictionaries/special/propernouns-even-if-romaji.txt)。小文字で引き、正しい大文字小文字の形 (GitHub, iPhone) を返す。
/// ローマ字としても読めてしまう固有名詞 (amazon, adobe) を英語として扱うのに使う。
/// </summary>
internal sealed class ProperNouns
{
    private static readonly Lazy<ProperNouns> SharedBuiltIn = new(LoadBuiltIn);

    private readonly FrozenDictionary<string, string> _canonical;
    private readonly PackedWordSet _words;

    public ProperNouns() : this(new Dictionary<string, string>(StringComparer.Ordinal))
    {
    }

    private ProperNouns(Dictionary<string, string> canonical)
    {
        _canonical = canonical.ToFrozenDictionary(StringComparer.Ordinal);
        _words = PackedWordSet.FromWords(canonical.Keys);
    }

    private static ProperNouns LoadBuiltIn()
    {
        var canonical = new Dictionary<string, string>(StringComparer.Ordinal);
        // ワークアラウンド (#1869): 語の辞書の英字の固有名詞は、ローマ字として最後まで読める語 (TOKAI・Oman・San) を入れない。
        // 固有名詞を語の頭でも英語と判定するので、日本語の語の頭とぶつかる (omanjuu → oman中・tokai → TOKAI)。
        // #1869 で判定を直したら、この絞り込みを外してすべて入れる (#1615 の方針)。
        // それまで英語にしたい語は、確かめて propernouns-even-if-romaji.txt に書く (Benin・Panama・baba)
        var romaji = new RomajiDetector();
        bool English(string word) => romaji.Analyze(word, final: true) is not { IsValid: true, Partial: "" };
        foreach (var word in WordDictionary.SpelledWords)
        {
            // 空白を含む綴り (louis vuitton) は、判定で 1 つの語として区切らないので入れない
            if (word.Class == WordClass.ProperNoun && !word.Spelling.Contains(' ') && English(word.Spelling)) canonical[word.Spelling] = word.Surface;
        }
        AddText(canonical, DictionarySource.ReadEmbedded("propernouns-even-if-romaji.txt"));
        return new ProperNouns(canonical);
    }

    public static ProperNouns Load(string? userDirectory)
    {
        var builtIn = SharedBuiltIn.Value;
        string? userText = null;
        Config.DataFile.LoadUserText(userDirectory, "propernouns.txt", "ユーザーの固有名詞辞書", text => userText = text);
        if (userText is null) return builtIn;
        var canonical = new Dictionary<string, string>(builtIn._canonical, StringComparer.Ordinal);
        AddText(canonical, userText);
        return new ProperNouns(canonical);
    }

    private static void AddText(Dictionary<string, string> canonical, string text)
    {
        foreach (var line in DictionarySource.LinesWithoutComments(text))
        {
            foreach (var word in line.Split([' ', '\t', '\r', ','], StringSplitOptions.RemoveEmptyEntries))
            {
                // 記号を含む名前 (.NET・Node.js・C++) も入れる。英字のほかに数字・記号を含む語は、ReadingLattice が前後の日本語と区切って英字にする
                if (!word.All(c => c is > ' ' and < '\x7f')) continue;
                var lower = word.ToLowerInvariant();
                canonical[lower] = word;
            }
        }
    }

    /// <summary>小文字の綴り (英語辞書に足す用)。</summary>
    public IEnumerable<string> LowercaseWords => _canonical.Keys;

    public bool Contains(ReadOnlySpan<char> lower) => _canonical.GetAlternateLookup<ReadOnlySpan<char>>().ContainsKey(lower);

    public bool HasPrefix(ReadOnlySpan<char> lower) => _words.HasPrefix(lower);

    /// <summary>正しい大文字小文字の形。固有名詞でなければ null。</summary>
    public string? Canonical(ReadOnlySpan<char> lower) => _canonical.GetAlternateLookup<ReadOnlySpan<char>>().TryGetValue(lower, out var word) ? word : null;
}
