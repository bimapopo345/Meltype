// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Meltype Contributors

namespace Meltype.Rewriting;

/// <summary>
/// すべて小文字で打った固有名詞の大文字・小文字 (iphone → iPhone)。書き換えるのは英語の文節 (<see cref="RewriteClauseKind.English"/>) だけ。
/// 引用符・コードの中の語 (require('jquery')・image = "mysql"・`jquery`) は直さない (<see cref="TypedContext.Quoted"/>)。パッケージ・イメージなどの名前を小文字で書く所で、大文字に直すと動かなくなる。
/// </summary>
internal static class ProperNounCase
{
    public static IEnumerable<Rewrite> Propose(IReadOnlyList<RewriteClause> clauses, TypedContext context)
    {
        for (var i = 0; i < clauses.Count; i++)
        {
            if (clauses[i].Kind != RewriteClauseKind.English || IsDotConnected(clauses, i) || Recase(clauses[i].Text, context.Canonical) is not { } recased) continue;
            if (context.Quoted?.Invoke(string.Concat(clauses.Take(i).Select(c => c.Text))) == true) continue;
            yield return new Rewrite(i, 1, [recased], RewriteClauseKind.English);
        }
    }

    /// <summary>
    /// すべて小文字で打った語 raw を直した形 (iphone → iPhone、iphone's → iPhone's)。直さないなら null。canonical は一覧の表記を引く関数。
    /// 直すのは、語の途中で Shift を押し直す手間がかかり、文章では小文字で書くことのない語 (iPhone・GitHub・macOS):
    /// 大文字・小文字が混在し、2 文字目以降に大文字を含む固有名詞。
    /// 先頭だけ大文字 (Google) や全大文字 (LINE) の語は、小文字で書く人もいるので直さない。
    /// 自分で大文字を混ぜて打った語 (IPHONE) は、一覧を小文字で引くので打ったままになる。
    /// </summary>
    private static string? Recase(string raw, Func<string, string?> canonical)
    {
        if (raw.EndsWith("'s", StringComparison.Ordinal))
            return Recase(raw[..^2], canonical) is { } stem ? stem + "'s" : null;
        return canonical(raw) is { } word && IsMixedInternalUpper(word) ? word : null;
    }

    private static bool IsMixedInternalUpper(string word)
    {
        var hasLower = false;
        var hasInternalUpper = false;
        for (var i = 0; i < word.Length; i++)
        {
            if (char.IsAsciiLetterLower(word[i])) hasLower = true;
            else if (i > 0 && char.IsAsciiLetterUpper(word[i])) hasInternalUpper = true;
        }
        return hasLower && hasInternalUpper;
    }

    /// <summary>前後の文節と . でつながったドメイン・識別子の一部 (github.com・google.github) か。文末の句点 (github.) や連続する . は含めない。</summary>
    private static bool IsDotConnected(IReadOnlyList<RewriteClause> clauses, int i) =>
        i >= 2 && clauses[i - 1].Text == "." && clauses[i - 2].Text is [.., var previous] && char.IsAsciiLetterOrDigit(previous) ||
        i + 2 < clauses.Count && clauses[i + 1].Text == "." && clauses[i + 2].Text is [var next, ..] && char.IsAsciiLetterOrDigit(next);
}
