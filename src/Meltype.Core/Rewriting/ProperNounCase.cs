// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Meltype Contributors

namespace Meltype.Rewriting;

/// <summary>
/// すべて小文字で打った固有名詞を一覧の表記にする (iphone → iPhone・google → Google)。書き換えるのは英語の文節 (<see cref="RewriteClauseKind.English"/>) だけ。
/// 一覧は小文字で引くので、自分で大文字を混ぜて打った語 (IPHONE) は打ったまま。小文字で書きたい語は、ユーザーの propernouns.txt に小文字で書く。
/// 引用符・コードの中の語 (require('jquery')・image = "mysql"・`jquery`) は直さない (<see cref="TypedContext.Quoted"/>)。パッケージ・イメージなどの名前を小文字で書く所で、大文字に直すと動かなくなる。
/// ASCII の英数字につながる語 (github.com・src/github・github-actions・googleIME) は、ドメイン・パス・識別子・英文の一部なので直さない (<see cref="Separated"/>)。
/// </summary>
internal static class ProperNounCase
{
    public static IEnumerable<Rewrite> Propose(IReadOnlyList<RewriteClause> clauses, TypedContext context)
    {
        for (var i = 0; i < clauses.Count; i++)
        {
            if (clauses[i].Kind != RewriteClauseKind.English || Recase(clauses[i].Text, context) is not { } recased) continue;
            if (!Separated(Outward(clauses, i, -1, context)) || !Separated(Outward(clauses, i, 1, context))) continue;
            if (context.Quoted?.Invoke(string.Concat(clauses.Take(i).Select(c => c.Text))) == true) continue;
            yield return new Rewrite(i, 1, [recased], RewriteClauseKind.English);
        }
    }

    /// <summary>打った語 raw を一覧の表記にした形 (iphone → iPhone、iphone's → iPhone's)。直さないなら null。</summary>
    private static string? Recase(string raw, TypedContext context)
    {
        if (raw.EndsWith("'s", StringComparison.Ordinal))
            return Recase(raw[..^2], context) is { } stem ? stem + "'s" : null;
        if (context.Canonical(raw) is not { } canonical || canonical == raw) return null;
        // ワークアラウンド: 普通の英単語の綴り (apple・zoom・line) は、英単語として書くことが多いので直さない。ただし表記が小文字と語の途中の大文字を含む語 (TypeScript) は直す。
        // 普通の英単語は途中に大文字を含まないので取り違えない。英単語の辞書から固有名詞として書く語を除く仕組みが無いための代わり
        if (context.Common(raw) && !(canonical.Any(char.IsAsciiLetterLower) && canonical.Skip(1).Any(char.IsAsciiLetterUpper))) return null;
        return canonical;
    }

    /// <summary>
    /// 文節 i の前 (step = -1) か後ろ (step = 1) の文字を、近い順に。隣の文節の打った文字の後に、文節の並びの外の確定済みの文字 (キャレットの前・後ろ) が続く。
    /// Kana は日本語の文節の文字か (英字をかなで見せる)。
    /// </summary>
    private static IEnumerable<(char Char, bool Kana)> Outward(IReadOnlyList<RewriteClause> clauses, int i, int step, TypedContext context)
    {
        for (var j = i + step; j >= 0 && j < clauses.Count; j += step)
        {
            foreach (var c in step < 0 ? clauses[j].Text.Reverse() : clauses[j].Text) yield return (c, clauses[j].Kind == RewriteClauseKind.Japanese);
        }
        var edge = (step < 0 ? context.Preceding : context.Following)?.Invoke() ?? "";
        foreach (var c in step < 0 ? edge.Reverse() : edge) yield return (c, false);
    }

    /// <summary>
    /// 語の片側の文字 outward (近い順) が、語を区切るか。隣の文字が無い・空白・ASCII 以外なら区切る。
    /// 隣の文字が ASCII の記号なら、その先の文字が ASCII 英数字でないときだけ区切る (文末の github.・(github)・#github。github.com・src/github は区切らない)。
    /// 日本語の文節の英字は、かなで見せるので ASCII 以外として扱う (githubno → GitHubの)。日本語の文節の数字は数字のまま見せるので ASCII (1stkara の 1)。
    /// </summary>
    private static bool Separated(IEnumerable<(char Char, bool Kana)> outward)
    {
        using var chars = outward.GetEnumerator();
        if (!chars.MoveNext() || !IsAscii(chars.Current)) return true;
        if (char.IsAsciiLetterOrDigit(chars.Current.Char)) return false;
        return !chars.MoveNext() || !IsAscii(chars.Current) || !char.IsAsciiLetterOrDigit(chars.Current.Char);
    }

    /// <summary>空白でない ASCII の文字として見せるか (日本語の文節の英字は含めない)。</summary>
    private static bool IsAscii((char Char, bool Kana) c) => !(c.Kana && char.IsAsciiLetter(c.Char)) && char.IsAscii(c.Char) && !char.IsWhiteSpace(c.Char);
}
