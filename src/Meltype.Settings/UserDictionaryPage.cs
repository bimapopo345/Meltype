// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Meltype Contributors

using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Meltype.Config;
using Meltype.Ime;
using Meltype.Dictionary;

namespace Meltype.SettingsApp;

/// <summary>ユーザー辞書 (userdict.txt) の登録・編集・削除・取り込み・書き出し。入力している Meltype は、次に入力を始めたときに読み直す。</summary>
internal static class UserDictionaryPage
{
    public const string Title = "ユーザー辞書";

    // 同梱の語 (語の辞書の活用する語・dictionaries/special/cheap-zenzai-clone.txt・zenzai-guesses-wrong.txt) は読まない。この画面で扱うのは userdict.txt の語だけ
    private static UserDictionary Open() => new(AppPaths.UserDictionaryFile, builtIn: false);

    public static Control Build(Window owner) => new Editor(owner).View();

    /// <summary>
    /// 画面 1 つ分の状態と操作。欄どうしが互いを見る (分類を変えたら一覧を作り直す・編集中なら登録のボタンの表を変える) ので、
    /// ページを作る関数の中の入れ子の関数にせず、状態を持つクラスにする (循環的複雑度: #3362)。
    /// </summary>
    private sealed class Editor(Window owner)
    {
        private const string AllCategories = "すべての分類";
        private const string NoCategory = "分類なし";

        private readonly TypedReading _typed = new(AppPaths.DataDirectory);
        private readonly TextBox _reading = new() { PlaceholderText = "読み (ローマ字・ひらがな)", Width = 220 };
        private readonly TextBlock _preview = Pages.Hint("");
        private readonly TextBox _word = new() { PlaceholderText = "単語", Width = 220 };
        // 分類: 登録・取り込み・「分類を変える」で語に付ける名前 (Google 日本語入力の辞書を分ける使い方の代わり)
        private readonly AutoCompleteBox _category = new() { PlaceholderText = "分類 (なくてもよい)", Width = 220, FilterMode = AutoCompleteFilterMode.Contains };
        private readonly ComboBox _categoryFilter = new() { MinWidth = 160 };
        private readonly TextBlock _message = Pages.Message();
        private readonly TextBox _filter = new() { PlaceholderText = "絞り込み (読み・単語)", Width = 220 };
        private readonly ListBox _list = new()
        {
            SelectionMode = SelectionMode.Multiple,
            MaxHeight = 420,
            ItemTemplate = new FuncDataTemplate<UserWord>((w, _) => new TextBlock { Text = w is null ? "" : $"{w.Reading}　→　{w.Word}" + (w.Category.Length > 0 ? $"　［{w.Category}］" : "") }),
        };
        private readonly TextBlock _count = Pages.Hint("");
        private readonly TextBlock _editingHint = Pages.Hint("");
        private readonly Button _edit = new() { Content = "編集" };
        private readonly Button _update = new() { Content = "更新" };
        // 登録を目立たせる: 読み・単語の欄の Enter と同じ操作 (編集中でも Enter は登録。元の語を変えるのは「更新」だけ)
        private readonly Button _register = new() { Content = "登録", Classes = { "accent" } };
        private readonly Button _cancel = new() { Content = "編集を終了" };
        private UserWord? _editing;

        // 絞り込みの一覧を作り直すと SelectionChanged が出るので、作り直している間は読み直さない
        private bool _reloading;

        /// <summary>欄を作って操作をつなぎ、画面を返す。</summary>
        public StackPanel View()
        {
            _preview.VerticalAlignment = VerticalAlignment.Center;
            // 欄の名前はプレースホルダーにしか無い。読み上げはプレースホルダーを名前として読まないので、同じ文字を名前にする
            AutomationProperties.SetName(_reading, "読み");
            AutomationProperties.SetName(_word, "単語");
            AutomationProperties.SetName(_category, "分類");
            AutomationProperties.SetName(_categoryFilter, "表示する分類");
            AutomationProperties.SetName(_filter, "絞り込み");
            WireEvents();
            Reload();
            RefreshButtons();
            return Layout();
        }

        private void WireEvents()
        {
            _register.Click += (_, e) =>
            {
                e.Handled = true;
                Register();
            };
            _cancel.Click += (_, e) =>
            {
                e.Handled = true;
                EndEditing();
            };
            _edit.Click += (_, e) =>
            {
                e.Handled = true;
                EditSelected();
            };
            _update.Click += (_, e) =>
            {
                e.Handled = true;
                UpdateWord();
            };
            _categoryFilter.SelectionChanged += (_, _) => Reload();
            _reading.TextChanged += (_, _) =>
            {
                _preview.Text = (_reading.Text ?? "").Any(char.IsAsciiLetter) ? "→ " + _typed.ToHiragana(_reading.Text!) : "";
                RefreshButtons();
            };
            _word.TextChanged += (_, _) => RefreshButtons();
            _list.SelectionChanged += (_, _) =>
            {
                if (_editing is { } target && (_list.SelectedItems?.Count != 1 || !Equals(_list.SelectedItem, target))) EndEditing();
                else RefreshButtons();
            };
            _filter.TextChanged += (_, _) => Reload();
            foreach (var box in new[] { _reading, _word })
            {
                box.KeyDown += (_, e) =>
                {
                    if (e.Key != Key.Enter) return;
                    e.Handled = true;
                    Register();
                };
            }
            _list.KeyDown += (_, e) =>
            {
                if (e.Key == Key.Delete) RemoveSelected();
            };
        }

        private StackPanel Layout() =>
            Pages.Layout(Title, "読みはローマ字でも打てます。",
                Pages.Card(
                    Pages.Row(_reading, _preview),
                    Pages.Row(_word),
                    Pages.Row(_category),
                    _editingHint,
                    // 登録・更新・編集を終了を 1 列に並べる (最小の窓でも、入力欄のすぐ下に見える)
                    Pages.Row(_register, _update, _cancel),
                    _message),
                Pages.Row(_filter, _categoryFilter, _count),
                _list,
                Pages.Row(Import(), Export(), _edit, Remove(), SetCategory()));

        private void Reload()
        {
            if (_reloading) return;
            _reloading = true;
            try
            {
                Fill();
            }
            finally
            {
                _reloading = false;
            }
        }

        private void Fill()
        {
            var query = (_filter.Text ?? "").Trim();
            var dictionary = Open();
            var categories = dictionary.Categories;
            var chosen = _categoryFilter.SelectedItem as string ?? AllCategories;
            List<string> choices = [AllCategories, NoCategory, .. categories];
            if (!choices.Contains(chosen)) chosen = AllCategories;
            _categoryFilter.ItemsSource = choices;
            _categoryFilter.SelectedItem = chosen;
            _category.ItemsSource = categories;
            // 新しく登録したものから
            var shown = dictionary.Words.Reverse()
                .Where(w => chosen == AllCategories || w.Category == (chosen == NoCategory ? "" : chosen))
                .Where(w => query.Length == 0 || w.Reading.Contains(query) || w.Word.Contains(query, StringComparison.CurrentCultureIgnoreCase)).ToList();
            _list.ItemsSource = shown;
            _count.Text = shown.Count == dictionary.Count ? $"{dictionary.Count} 語" : $"{shown.Count} / {dictionary.Count} 語";
        }

        private void RefreshButtons()
        {
            _edit.IsEnabled = _list.SelectedItems?.Count == 1;
            var kana = _typed.ToHiragana(_reading.Text ?? "").Trim();
            var text = _word.Text ?? "";
            _update.IsEnabled = _editing is { } target && CanUpdate(target, kana, text);
            _cancel.IsVisible = _editing is not null;
            _editingHint.IsVisible = _editing is not null;
            _editingHint.Text = _editing is { } entry ? $"編集中: {entry.Reading} → {entry.Word}" : "";
        }

        private static bool CanUpdate(UserWord target, string kana, string text) =>
            kana.Length >= UserDictionary.MinRegisteredReadingLength && !string.IsNullOrWhiteSpace(text)
            && (kana != target.Reading || text != target.Word);

        private void EditSelected()
        {
            if (_list.SelectedItems?.Count != 1 || _list.SelectedItem is not UserWord selected) return;
            _editing = selected;
            _reading.Text = selected.Reading;
            _word.Text = selected.Word;
            RefreshButtons();
            Pages.Show(_message, "読みか単語を直して「更新」を押してください。");
            _reading.Focus();
        }

        private void UpdateWord()
        {
            if (_editing is not { } target) return;
            var kana = _typed.ToHiragana(_reading.Text ?? "").Trim();
            var text = _word.Text ?? "";
            if (!CanUpdate(target, kana, text)) return;
            if (Open().Edit(target, kana, text) is { } error)
            {
                Pages.Show(_message, error, error: true);
                return;
            }
            FinishEntry("更新しました。");
        }

        private void EndEditing()
        {
            _editing = null;
            Pages.Show(_message, "");
            RefreshButtons();
        }

        private void FinishEntry(string text)
        {
            _editing = null;
            Pages.Show(_message, text);
            _reading.Text = "";
            _word.Text = "";
            Reload();
            RefreshButtons();
            _reading.Focus();
        }

        private void Register()
        {
            var kana = _typed.ToHiragana(_reading.Text ?? "");
            if (Open().Add(kana, _word.Text ?? "", _category.Text ?? "") is { } error)
            {
                Pages.Show(_message, error, error: true);
                return;
            }
            FinishEntry($"登録しました: {kana} → {_word.Text ?? ""}");
        }

        private void RemoveSelected()
        {
            var selected = _list.SelectedItems?.OfType<UserWord>().ToList() ?? [];
            if (selected.Count == 0) return;
            try
            {
                var dictionary = Open();
                foreach (var w in selected) dictionary.Remove(w);
                Pages.Show(_message, $"{selected.Count} 語を削除しました。");
            }
            catch (IOException ex)
            {
                Pages.Show(_message, $"削除できませんでした: {ex.Message}", error: true);
            }
            Reload();
        }

        private void SetCategoryOfSelected()
        {
            var selected = _list.SelectedItems?.OfType<UserWord>().ToList() ?? [];
            if (selected.Count == 0) return;
            var name = (_category.Text ?? "").Trim();
            try
            {
                Open().SetCategory(selected, name);
                Pages.Show(_message, name.Length > 0 ? $"{selected.Count} 語を「{name}」に分けました。" : $"{selected.Count} 語の分類を外しました。");
            }
            catch (Exception ex) when (ex is IOException or ArgumentException)
            {
                Pages.Show(_message, $"分類を変えられませんでした: {ex.Message}", error: true);
            }
            Reload();
        }

        private Button Import() => SettingEditors.Button("取り込む…", async () =>
        {
            if (await Pages.OpenFile(owner, "ユーザー辞書を取り込む", "辞書のテキストファイル・macOS のユーザ辞書", ["*.txt", "*.plist"]) is not { } bytes) return;
            try
            {
                var result = UserDictionaryFile.Parse(bytes);
                // 取り込んだ語には、分類の欄の名前を付ける (辞書ファイルごとに分けられるように)
                var name = (_category.Text ?? "").Trim();
                var added = Open().AddRange(result.Words.Select(w => w with { Category = name }));
                var duplicates = result.Words.Count - added;
                Pages.Show(_message, $"{added} 語を登録しました。" + (duplicates > 0 ? $" 登録済みの語: {duplicates}。" : "") +
                    (result.Skipped > 0 ? $" 読みがかなでない・短すぎるなどで飛ばした行: {result.Skipped}。" : ""));
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or FormatException or System.Xml.XmlException)
            {
                Pages.Show(_message, $"取り込めませんでした: {ex.Message}", error: true);
            }
            Reload();
        });

        private Button Export() => SettingEditors.Button("書き出す…", async () =>
        {
            var dictionary = Open();
            if (await Pages.SaveFile(owner, "ユーザー辞書を書き出す", "辞書のテキストファイル", "*.txt", $"Meltype-ユーザー辞書-{DateTime.Now:yyyyMMdd}.txt", UserDictionaryFile.Export(dictionary.Words)))
                Pages.Show(_message, $"{dictionary.Count} 語を書き出しました。Microsoft IME・Google 日本語入力・ATOK の辞書ツールで取り込めます。");
        });

        private Button Remove() => SettingEditors.Button("選んだ語を削除", RemoveSelected);

        private Button SetCategory() => SettingEditors.Button("選んだ語を分類の欄の名前に分ける", SetCategoryOfSelected);
    }
}
