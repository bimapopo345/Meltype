// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Meltype Contributors

using System.Collections.Frozen;

namespace Meltype.Input;

/// <summary>ローマ字入力のキーの配列 (issue #1415)。</summary>
public enum RomajiLayout
{
    [System.ComponentModel.Description("QWERTY")] Qwerty,
    /// <summary>SKY 配列 (白鳥・小橋 1987 の基本配列。左手が子音、右手が母音・二重母音・撥音)。</summary>
    [System.ComponentModel.Description("SKY 配列")] Sky,
}

/// <summary>SKY 配列: QWERTY の位置のキーを、ローマ字の綴りにする (issue #1415)。</summary>
internal static class SkyLayout
{
    // 二重母音・撥音のキーは、そのまま読めるローマ字にする (ん は nn。un + a が う + な にならないように)
    private static readonly FrozenDictionary<int, string> Keys = new Dictionary<int, string>()
    {
        [0x51] = ",", [0x57] = "w", [0x45] = "r", [0x52] = "m", [0x54] = "h",
        [0x59] = "uu", [0x55] = "ai", [0x49] = "ou", [0x4F] = ".", [0x50] = "ei",
        [0x41] = "n", [0x53] = "t", [0x44] = "s", [0x46] = "k", [0x47] = "y",
        [0x48] = "u", [0x4A] = "a", [0x4B] = "o", [0x4C] = "i", [0xBB] = "e",
        [0x5A] = "p", [0x58] = "d", [0x43] = "z", [0x56] = "g", [0x42] = "b",
        [0x4E] = "unn", [0x4D] = "ann", [0xBC] = "onn", [0xBE] = "inn", [0xBF] = "enn",
    }.ToFrozenDictionary();

    /// <summary>そのキーのローマ字。SKY 配列のキーでなければ null。</summary>
    public static string? Romaji(int vk) => Keys.GetValueOrDefault(vk);
}
