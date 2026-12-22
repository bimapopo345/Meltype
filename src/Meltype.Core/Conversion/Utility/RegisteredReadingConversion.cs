// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Meltype Contributors

using Meltype.Dictionary;

namespace Meltype.Conversion.Utility;

/// <summary>
/// 打った半角全体がユーザー辞書の読み (zh → ←・;ty → 定型文・( → 《) なら、登録した語を最初の候補にする。
/// かなの読みの登録語は変換エンジンに渡してあるので、ここでは引かない。
/// </summary>
internal sealed class RegisteredReadingConversion : IUtilityConversion
{
    public UtilityCandidates? Convert(UtilityInput input) =>
        Words(input.Text, input.Context.UserDictionary) is [_, ..] words ? new(words, UtilityPlacement.Prepend) { Learnable = true } : null;

    /// <summary>
    /// 打った半角全体を読みとして登録した語。無ければ空。
    /// 読みは小文字で登録される (<see cref="Ime.TypedReading"/>) ので、打った半角を小文字にして引く。
    /// </summary>
    internal static IReadOnlyList<string> Words(TypedText text, UserDictionary? dictionary) =>
        !text.KanaInput && text.Mode == DisplayMode.Auto && text.Raw is { Length: > 0 } raw && raw.All(c => c is > ' ' and <= '~')
            ? dictionary?.Lookup(raw.ToLowerInvariant()) ?? [] : [];
}
