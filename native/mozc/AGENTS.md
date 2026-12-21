`build-mozc.sh` の Mozc のチェックアウト (1 つ目の引数。既定は `~/mozc`) は、ビルドのための作業場所で、Meltype のどのブランチにも属さない。
スクリプトはビルドのたびに、`mozc.patch` が書き換えるファイルを戻してから `mozc.patch` を当て、辞書の `BUILD.bazel` と `dictionary_ut.txt`・`dictionary_meltype.txt` を書き換える。
そこにある未コミットの変更は、最後にスクリプトを実行した Meltype のチェックアウトの版で、作業中の変更ではない。
パッチを変えるときは、チェックアウトのファイルを編集し、`git -C ~/mozc diff -- <パッチが書き換えるファイル>` で `mozc.patch` を作り直す。

パッチは Mozc のプロファイル (`MELTYPE_MOZC_PROFILE`) と IPC (macOS も Unix ソケット) を変え、Mozc の命令では取れない変換の結果を返す命令 (`CONVERT_SENTENCES`) を足す。変換の手順は Core (`src/Meltype.Core/Conversion/Engines/MozcServer.cs`) が Mozc の命令 (`commands.proto`) で組み立て、パッチには入れない。
パッチで足す proto の番号 (命令・フィールド) は、`MOZC_COMMIT` を上げたときに Mozc が足すものと重ならないよう 1000 番台にする。

`src/` は Mozc の `src/` のうち Core が使うファイル (命令の `.proto` と品詞の表) の写しで、`MOZC_COMMIT` の版にパッチを当てたものと同じでなければならない (ビルドスクリプトが比べて止める)。
