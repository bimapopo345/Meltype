# 見た目の色

Meltype の色は、ロゴ (`web/public/favicon.svg`) の水色 `#3AAEE8` とピンク `#FF8AB4` を基にしたパステルの配色にする。

色は画面・Web サイト・画像ごとにリテラルで持つ。

## Meltype カラーパレット

設定アプリと Web サイトは、同じ意味の色にこのパレットの名前と値を使う。設定アプリは `Melt<名前>` (`src/Meltype.Settings/MeltypeTheme.cs`)、Web サイトは名前を kebab-case にした CSS の変数 (`web/public/assets/css/site.css` の `--primary-soft` など) にする。パレットに無い色は、使う側で役割の名前を付けて持つ (設定アプリの色は下の「設定アプリ」に書く)。

パレットの色を足す・変える・消すときは、この表と `site.css`・`MeltypeTheme.cs` の両方を同じ PR で更新する。片方でしか使わない色も、もう片方に同じ名前で足せるように表に書く。

ライトは、淡い水色の地・淡い桜色の地に白いカードを浮かせ、線を淡い青灰にする (線を濃くすると、淡い地の上で文字より目立つ。ピンクの線は画面全体をピンクに見せる)。ダークは、GNOME の設定 (libadwaita) のような明るめの灰色の地にし、地・カード・入力欄の順に面を明るくする。ダークは彩度と、地・文字・線の明るさの差を絞る (線を明るくし、文字を白に近づけると、OS のハイコントラストの画面に見える)。

…Ink は、その面・淡い地に載せる文字とアイコン。

| 意味 | 名前 | 用途 | ライト | ダーク |
| --- | --- | --- | --- | --- |
| 地 | Background | ページの地 | `#F7FBFE` | `#252429` |
| | Tint | 淡い桜色の地 (設定アプリの左の一覧・入力プレビュー) | `#FFEFF5` | `#2F2B32` |
| | Card | カード | `#FFFFFF` | `#36353B` |
| | Inset | カードの中の区画 (コード・表の見出し・デモの帯) | `#F5F3F8` | `#2C2B31` |
| | Field | 入力欄・プルダウン | `#FFFFFF` | `#424148` |
| 線 | Line | カードの線・行の区切り (装飾なので 3:1 は要らない) | `#E3E8F8` | `#49434D` |
| | ControlLine | 入力欄・プルダウン・OFF のスイッチ・枠だけのボタンの線 | `#4A90BD` | `#81909F` |
| 文字 | Ink | 文字 | `#3A3348` | `#EDEAF1` |
| | Muted | 説明の文字 | `#6B6079` | `#B9B4C3` |
| 操作 (水色) | Accent | 確定のボタン・リンク・フォーカス | `#09699C` | `#7FC3E8` |
| | AccentInk | Accent・SecondaryInk の地に載せる文字 | `#FFFFFF` | `#112333` |
| | Button | ふつうのボタンの地 | `#CBE7F9` | `#3D5568` |
| | ButtonInk | ふつうのボタンの文字 | `#075985` | `#CBE6F5` |
| | Switch | スイッチ・チェックの ON | `#1897DB` | `#6DB6DE` |
| | RowHover | 押せる行に乗せたとき | `#EAF4FC` | `#3B434D` |
| 装飾 | PrimarySoft / PrimaryInk | 水色: 見出しの帯・節の見出し・インラインコード | `#DDF1FC` / `#09699C` | `#2D4658` / `#7FC3E8` |
| | SecondarySoft / SecondaryInk | ピンク: 節の見出し・強調 (太字)・必須の印 | `#FFDCE9` / `#A52C60` | `#533443` / `#F7B5CD` |
| | TertiarySoft / TertiaryInk | 青紫: 3 つ目の分類 | `#E4E9FC` / `#3F5BBE` | `#363D5C` / `#B3C1F8` |
| | NeutralSoft / NeutralInk | 灰色: 色で目立たせない分類 | `#EAEDF3` / `#4F5A73` | `#4A4952` / `#CDD1DB` |
| 状態 | SuccessSoft / SuccessInk | 成功・完了 | `#DDF3EA` / `#17694F` | `#2B4A40` / `#8FDABD` |
| | WarningSoft / WarningInk | 注意 | `#FFF0D9` / `#8A5300` | `#4A3E2A` / `#F0C17A` |
| | ErrorSoft / ErrorInk | エラー | `#FFE6EA` / `#B1263C` | `#4F3034` / `#FFA599` |
| ブランド (ライト / ダークで変えない) | Sky | ロゴの水色。装飾の線・グラデーション | `#3AAEE8` | |
| | Pink | ロゴのピンク。フォーカスの枠・装飾 | `#FF8AB4` | |
| | Brand | 設定アプリの FluentAvalonia のアクセントの色・テーマで変えない図の水色 (`MeltypeTheme.Brand`) | `#4FB9EE` | |

リリースノートの OS のタグは、設定アプリでは …Soft の地に …Ink の文字を載せる。GitHub で見るタグの画像 (`docs/images/make-headings.py` の `TAG_COLORS`) は、地の色が選べない (ライトとダークで同じ画像を出す) ので、ライトの …Ink を地にし、白い文字を載せる。

| タグ | パレットの色 | GitHub の画像の地 | 白い文字 / 地 |
| --- | --- | --- | --- |
| Windows、Windows (Meltype IME) | Primary | `#09699C` | 6.0:1 |
| Mac、Mac・Linux | Secondary | `#A52C60` | 6.7:1 |
| Linux | Tertiary | `#3F5BBE` | 6.1:1 |
| Android | Success | `#17694F` | 6.6:1 |
| 端末版 | Neutral | `#4F5A73` | 6.9:1 |

文字は置く地のどれに対しても 4.5:1、押せる部品 (スイッチ・入力欄の線) とアイコンは 3:1 を満たす。パレットの主な組み合わせ:

| 組み合わせ | ライト | ダーク |
| --- | --- | --- |
| Muted / Tint・Inset | 5.3:1 | 6.9:1 |
| Accent / Background | 5.7:1 | 8.0:1 |
| AccentInk / Accent | 6.0:1 | 8.3:1 |
| PrimaryInk / PrimarySoft | 5.1:1 | 5.1:1 |
| SecondaryInk / SecondarySoft | 5.3:1 | 6.4:1 |
| TertiaryInk / TertiarySoft | 5.0:1 | 6.0:1 |
| NeutralInk / NeutralSoft | 5.9:1 | 5.8:1 |
| SuccessInk / SuccessSoft | 5.7:1 | 6.0:1 |
| WarningInk / WarningSoft | 5.6:1 | 6.3:1 |
| ErrorInk / ErrorSoft | 5.5:1 | 6.1:1 |
| Switch / Card | 3.2:1 | |
| ControlLine / Tint | 3.1:1 | |

Switch は、文字を載せないので、ロゴの水色に近い明るさにする (Accent の濃い水色にすると、一般的な設定アプリと見分けが付かなくなる)。

## 設定アプリ

値は `src/Meltype.Settings/MeltypeTheme.cs` に置き、ページの側では色・角・余白・文字の大きさを書かずに、そこのクラスと名前を使う。

### 色の役割

色の名前 (`Melt…`) は役割で付け、水色・ピンクなどの色の名前を入れない。左の一覧で行ごとに交互にする 2 色は Primary (水色)・Secondary (ピンク) と呼ぶ。

ロゴの雪の結晶 (水色) と M (ピンク) の関係を、画面の役割にする。

- 水色: 押せる・変えられるもの。スイッチ・ボタン・入力欄の線・リンク・フォーカス。
- 今いる場所 (左の一覧で選んでいるページ) だけに、色の付いた地・文字・塗りつぶしたアイコンの台を付ける。選んでいないページのアイコンには、台を付けない (全部の行に台を付けると、今いる場所より目立つ)。
- 左の一覧のアイコンと、行に乗せたとき・選んだときの色は、一覧に出している順に水色とピンクを交互にする (`MainWindow.NavigationItem`)。ロゴの 2 色を見せるための装飾で、ページの種類は表さない。
- ページの見出しのアイコンの台は、どのページでも水色にする (ページの地が水色なので、ピンクにすると浮く)。
- ダークは、ボタン・選んでいるページ・見出しのアイコンの台にライトと同じ役割の色を付ける。

パレットに無い、設定アプリだけの色:

| 名前 | 用途 | ライト | ダーク |
| --- | --- | --- | --- |
| MeltNavPrimaryIcon | 選んでいないページのアイコン (水色) | `#2380BC` | `#99BED8` |
| MeltNavSecondaryIcon | 選んでいないページのアイコン (ピンク) | `#C94F82` | `#DDA9BD` |
| MeltNavPrimaryHover | 選んでいない行に乗せたときの地 (水色) | `#E0F1FC` | `#2D3A45` |
| MeltNavSecondaryHover | 選んでいない行に乗せたときの地 (ピンク) | `#FFE1EB` | `#44333C` |
| MeltNavPrimarySelected | 選んでいるページの地 (水色) | `#D0EAFA` | `#2D4658` |
| MeltNavPrimarySelectedInk | 選んでいるページの文字 (水色) | `#09699C` | `#7FC3E8` |
| MeltNavSecondarySelected | 選んでいるページの地 (ピンク) | `#FFD9E7` | `#533443` |
| MeltNavSecondarySelectedInk | 選んでいるページの文字 (ピンク) | `#A52C60` | `#F7B5CD` |
| MeltNavPrimaryTileSelected | 選んでいるページのアイコンの台 (水色) | `#1679B8` | `#6DB6DE` |
| MeltNavSecondaryTileSelected | 選んでいるページのアイコンの台 (ピンク) | `#D2457A` | `#E584A8` |
| MeltHeaderTile | ページの見出しのアイコンの台 | `#D6EEFC` | `#37536A` |
| MeltHeaderTileInk | その上のアイコン | `#1679B8` | `#A0D6F2` |
| MeltEmpty | 図 (打鍵数) の 0 のマス・空の帯 | `#F1EEF4` | `#45434B` |

設定アプリだけの色の、ライトの主な組み合わせ:

| 組み合わせ | 比 |
| --- | --- |
| 選んでいるページの文字 MeltNavSecondarySelectedInk / MeltNavSecondarySelected | 5.2:1 |
| 選んでいるページの文字 MeltNavPrimarySelectedInk / MeltNavPrimarySelected | 4.8:1 |
| ボタンの文字 MeltButtonInk / MeltButton | 5.9:1 |
| 選んでいないページのアイコン MeltNavPrimaryIcon / MeltTint | 3.9:1 |
| 選んでいないページのアイコン MeltNavSecondaryIcon / MeltTint | 3.8:1 |
| 見出しのアイコン MeltHeaderTileInk / MeltHeaderTile | 3.9:1 |

ライト / ダークで変えない色:

| 名前 | 用途 | 値 |
| --- | --- | --- |
| 打鍵数の図のキーの色 | 少ないキーは `#DDF1FC` から Brand、多いキーは `#FFB8D2` から `#FF6FA3` | |
| 打鍵数の図の右手の帯 | 左手の帯は Brand | `#FF8AB4` |
| 打鍵数の 14 日の棒 | 今日の棒は `#DA4D84`。白い地とダークのカードの地のどちらでも 3:1 を満たす | `#1092D6` |

### 形・余白・文字

部品は平らな面にし、縁の厚み・影・グラデーションで立体に見せない (下の縁を厚くすると、スキューモーフィックな古い画面に見える)。ボタンとアイコンの台は線を付けず、面の色だけで見せる。

| 項目 | 値 |
| --- | --- |
| カード | 角 12・線 1 |
| ボタン | 角 8・線なし |
| 入力欄 | 角 8・線 1 |
| アイコンの台 | 一覧 26 (角 7)、ページの見出し 40 (角 10) |
| ページの左右の余白 | 24 |
| 行の左右の余白 | 16 |
| 行の高さ | 最小 48。スイッチの行は 64 ほど (スイッチ自体の高さで決まる)。説明の行数で伸びる |
| 文字 | ページの見出し 24・小見出し 16・項目名 14 (SemiBold)・説明 13 |

### 部品

- 設定は、分類ごとに 1 枚のカード (`section`) に行 (`row`) を区切り線で並べる。1 項目 1 枚にすると、線と角が項目の数だけ並ぶ。独立したまとまり (辞書の登録欄・図) は `card` にする。
- 別のページを開く行 (`rowButton`) は右に「›」を出し、乗せると水色の地になる。通常の行は乗せても変えない。
- 行の幅が 480 より狭いと、スイッチ以外の部品を名前の下に回す。ボタンの列は折り返す。
- キーの名前 (入力モード切り替えキー) は、線で囲んだ平らなキーキャップ (`keycap`) にする。
- フォーカスは FluentAvalonia の既定の二重線のまま (黒と白なので、どの地でも見える)。
