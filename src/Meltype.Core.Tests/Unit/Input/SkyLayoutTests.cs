// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Meltype Contributors

using Meltype.Input;
using static Meltype.DevTools.TypingHarness;

namespace Meltype.Tests;

/// <summary>SKY 配列 (issue #1415)。</summary>
public static class SkyLayoutTests
{
    [Fact]
    public static void SkyLayout_ConsonantVowelKeys()
    {
        // SKY: F J = か、A J = な、S L = ち、F G K I = きょう (K = o、I = ou)
        var k = new Keyboard { RomajiLayout = RomajiLayout.Sky };
        k.Type("fjajsl");
        Assert.Equal("かなち", k.Showing);
        var j = new Keyboard { RomajiLayout = RomajiLayout.Sky };
        j.Type("fgi");
        Assert.Equal("きょう", j.Showing);
    }

    [Fact]
    public static void SkyLayout_NasalKeysBeforeVowel()
    {
        // UN (N のキー) の後に母音のキーが来ても う + な にしない (ほんあ ではなく うんあ)
        var k = new Keyboard { RomajiLayout = RomajiLayout.Sky };
        k.Type("nj");
        Assert.Equal("うんあ", k.Showing);
    }

    [Fact]
    public static void SkyLayout_WordsLookingEnglishStayJapanese()
    {
        // 打ったキーの英字 (h j → u a) は英単語として見ない
        var k = new Keyboard { RomajiLayout = RomajiLayout.Sky };
        k.Type("sh");
        Assert.Equal("つ", k.Showing);
    }
}
