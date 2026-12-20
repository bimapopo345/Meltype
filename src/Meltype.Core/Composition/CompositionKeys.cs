// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Meltype Contributors

using Meltype.Conversion;
using Meltype.Input;
using Meltype.Notation;

namespace Meltype.Composition;

/// <summary>キーを場面ごとの処理に振り分ける。英数状態の自動判定、変換ボックスを開く最初の打鍵、SKY 配列。</summary>
internal static class CompositionKeys
{
    /// <summary>キーを 1 つ処理する。アプリに通さないなら true。</summary>
    internal static bool Handle(CompositionState state, CompositionEnv env, KeyPress key)
    {
        if (!CompositionLifecycle.IsComposing(state) && (key.Modifier || !StartsComposition(state, env, key))) return false;
        HandleKey(state, env, key);
        return true;
    }

    /// <summary>変換ボックスを開くキーか。変換キーは選んだ文字の再変換。</summary>
    private static bool StartsComposition(CompositionState state, CompositionEnv env, KeyPress key)
    {
        var direct = CompositionLifecycle.IsDirect(state);
        if (key.Vk == VirtualKeys.Convert && env.Selection is { Length: > 0 }) return true;
        // 日本語入力の Shift+Space・設定「スペースの幅」が全角の Space は、全角スペースにする (StartWith)
        if (key.Vk == VirtualKeys.Space) return key.Shift || !direct && env.Settings.SpaceWidth == Config.SpaceWidth.FullWidth;
        if (key.Ch is not { } c) return false;
        if (VirtualKeys.IsLetter(key.Vk) && char.IsAsciiLetter(c)) return true;
        // 句読点・かぎかっこ・長音・数字・記号 (Shift で打つものも)
        return StartsWithSymbol(c);
    }

    private static void HandleKey(CompositionState state, CompositionEnv env, KeyPress key)
    {
        var vk = key.Vk;
        if (!VirtualKeys.IsLetter(vk) || key.Shift || key.Modifier) CompositionDirectInput.ResumeNormalHold(state);
        if (state.Scene is CompositionScene.Judging judging && CompositionDirectInput.HandleKey(state, judging, env, key)) return;

        // 修飾キーの押下そのものは、変換ボックスを変えずにアプリに通す。Shift・Ctrl は続くキーのフラグとして届き、そこで大文字・文節の長さ・Ctrl のショートカットに使う。
        // 押下を使うと、Meltype キーボードのフックは押下を OS に届けないので、続くキーに Shift・Ctrl が付かない (#2012)。
        // Windows キーは単独で離すとスタートメニューに移るので、確定してから通す
        if (VirtualKeys.IsModifier(vk))
        {
            if (vk is VirtualKeys.LWin or VirtualKeys.RWin) CompositionCommit.CommitIfAny(state, env);
            CompositionOutput.PassCurrent(env);
            return;
        }
        // 何も打っていないときのテンキーの数字・記号は、変換ボックスに入れず、そのまま通す (半角で入る。Excel・CAD などで数値を打つとき: issue #460)。
        // 入力中なら今までどおり変換ボックスに入れる (3 + ji → 3時 のように続けて変換できる)
        if (state.Scene is not CompositionScene.WithInput && !key.Control && !key.Modifier && vk is >= 0x60 and <= 0x6F)
        {
            CompositionOutput.PassCurrent(env);
            return;
        }
        if (key.Control && state.Scene is CompositionScene.WithInput withInput)
        {
            if (ControlShortcuts.Translate(state, withInput, env, key) is not { } translated) return;
            key = key with { Vk = translated };
        }
        else if (key.Modifier)
        {
            // Ctrl / Alt / Command のショートカットの前に確定する。
            CompositionCommit.CommitIfAny(state, env);
            CompositionOutput.PassCurrent(env);
            return;
        }
        if (HandleSkyLayout(state, env, key)) return;

        if (state.Scene is CompositionScene.WithInput scene) TypingKeys.Handle(state, scene, env, key);
        else StartWith(state, env, key);
    }

    /// <summary>変換ボックスを開く記号・数字。</summary>
    internal static bool StartsWithSymbol(char c) => c is >= '!' and <= '~' && !char.IsAsciiLetter(c);

    /// <summary>変換ボックスが空のときの最初の打鍵。英字・句読点なら入力を始め、それ以外はそのまま通す。</summary>
    private static void StartWith(CompositionState state, CompositionEnv env, KeyPress key)
    {
        var direct = CompositionLifecycle.IsDirect(state);
        if (key.Vk == VirtualKeys.Convert)
        {
            if (ConversionStart.ReconversionSelectionNow(env) is not { } selection || string.IsNullOrWhiteSpace(selection.Reading)) return;
            // ローマ字のまま入った文は、日本語にする所が無ければ何もしない (英字をローマ字として読んだ候補を出さない)
            if (Sentences.IsRomajiText(selection.Text))
            {
                ConversionStart.StartRomajiReconversion(state, env, selection);
                return;
            }
            var begun = CompositionLifecycle.Begin(state, env, reconversion: selection);
            var input = CompositionLifecycle.UpdateInput(state, begun, begun with { Text = begun.Text.AppendReading(selection.Reading) with { Mode = DisplayMode.Hiragana } }).Input;
            ConversionStart.StartConversion(state, input, env, preferJapanese: true);
            return;
        }
        // 日本語入力のときの Shift+Space は全角スペース (Microsoft IME と同じ: issue #24)。英数状態では普通の空白のまま。
        // 設定「スペースの幅」が全角では、Space が全角で Shift+Space が半角 (issue #259)
        var spaceWidth = env.Settings.SpaceWidth;
        if (key.Vk == VirtualKeys.Space && !direct && (spaceWidth == Config.SpaceWidth.FullWidth || key.Shift))
        {
            // 「スペースの幅」が半角なら Shift+Space も半角 (issue #708)
            var shifted = key.Shift;
            var halfWidth = spaceWidth switch
            {
                Config.SpaceWidth.FullWidth => shifted,
                Config.SpaceWidth.HalfWidth => true,
                Config.SpaceWidth.Standard => false,
                _ => throw new InvalidOperationException($"不明な SpaceWidth: {spaceWidth}"),
            };
            CompositionCommit.CommitText(state, env, ComposedText.Of(halfWidth ? SpanKind.English : SpanKind.Japanese, halfWidth ? " " : "　"));
            return;
        }
        var c = KeyStrokes.CharOf(key);
        var letter = VirtualKeys.IsLetter(key.Vk) && c is { } l && char.IsAsciiLetter(l);
        if (letter && direct)
        {
            // 英数状態: ローマ字かどうか判定する (打鍵はすぐ送る)。大文字で始まる語は英語なのでそのまま通す。
            if (env.ClassifyDirect is null || key.Shift || char.IsAsciiLetterUpper(c!.Value))
            {
                Diagnostics.Log.Info($"英数状態: {Diagnostics.Log.Text(c.ToString()!, env.Settings.LogTypedText)}は大文字 / Shift なので英語のまま");
                CompositionOutput.PassCurrent(env);
                CompositionLifecycle.StartEnglishWord(state);
            }
            else CompositionDirectInput.Hold(state, CompositionLifecycle.StartJudging(state, env), env, key);
            return;
        }
        // 句読点・かぎかっこ・長音・中黒・数字でも入力を始める (、。「」ー・)。英数状態ではそのまま通す。
        if (letter || (c is { } symbol && StartsWithSymbol(symbol) && !direct))
        {
            var begun = CompositionLifecycle.Begin(state, env);
            CompositionLifecycle.UpdateInput(state, begun, begun with { Text = begun.Text.Append(c!.Value) });
            return;
        }
        CompositionOutput.PassCurrent(env);
    }

    /// <summary>SKY 配列の打鍵 (issue #1415)。キーをローマ字の綴りにして足す。英語の判定はしない (ひらがなで見せる)。配列のキーとして扱ったら true。</summary>
    private static bool HandleSkyLayout(CompositionState state, CompositionEnv env, KeyPress key)
    {
        if (CompositionLifecycle.IsDirect(state) || env.Settings.RomajiLayout != RomajiLayout.Sky || key.Shift || SkyLayout.Romaji(key.Position) is not { } romaji) return false;
        var input = state.Scene is CompositionScene.WithInput scene ? TypingKeys.CommitBeforeTyping(state, scene, env) : CompositionLifecycle.Begin(state, env);
        var text = input.Text.Mode == DisplayMode.Auto ? input.Text with { Mode = DisplayMode.Hiragana } : input.Text;
        CompositionLifecycle.UpdateInput(state, input, input with { Text = romaji.Aggregate(text, (s, c) => s.Append(c)) });
        return true;
    }
}
