/* SPDX-License-Identifier: GPL-3.0-or-later */
/* Copyright (C) 2026 Meltype Contributors */

// トップの見本 (打ったキーと、出てくる文字) の 1 キーごとの表示を、Meltype で実際に打って public/assets/demo.generated.json に書く。
// 見本の表示は手で書かず、例 (EXAMPLES) を直してから作り直す。判定・変換を変えて表示が変わったときも作り直す。
//   node web/scripts/make-demo.ts
// DevTools の --repro で打つので、.NET と mozc_server (MELTYPE_MOZC か tools/fetch-mozc.ts) が要る。Web サイトのビルドでは作らないので、作った JSON をコミットする。
import { execFileSync } from "node:child_process";
import { writeFileSync } from "node:fs";
import { fileURLToPath } from "node:url";

import type { Demo, Frame } from "../public/assets/js/site.js";

const root = fileURLToPath(new URL("../..", import.meta.url));
const devtools = [
  "run",
  "--no-build",
  "-c",
  "Release",
  "--project",
  "src/Meltype.Core.DevTools",
  "--",
];

const EXAMPLES: Omit<Demo, "frames" | "committed">[] = [
  {
    keys: "kyouhagoogledekensaku",
    app: "メモ帳",
    note: "英単語は英字のまま、日本語は打つそばから漢字に",
    context: "",
  },
  {
    keys: "ashitanomeetingwotsuika",
    app: "Slack",
    note: "日本語の文の中の英単語だけが英字に",
    context: "",
  },
  {
    keys: "konohonhaatsui",
    app: "メモ帳",
    note: "前の語に合わせて漢字を選ぶ",
    context: "",
  },
  {
    keys: "I want to go to the park",
    app: "Discord",
    note: "英文はそのまま入る",
    context: "",
  },
  {
    keys: "pythonnobug",
    app: "VS Code",
    note: "コードではコメントと文字列の中だけ日本語に",
    context: "// ",
  },
];

type Repro = { committed: string; composing: string | null };

function repro(keys: string, last: "none" | "enter", context: string): Repro {
  const args = [...devtools, "--repro", keys, last];
  if (context) args.push("--context", context);
  const result = JSON.parse(
    execFileSync("dotnet", args, { cwd: root, encoding: "utf8" }),
  );
  if (result.engine !== "Mozc")
    throw new Error(`Mozc で変換できていません (engine: ${result.engine})`);
  return result;
}

execFileSync(
  "dotnet",
  ["build", "-c", "Release", "src/Meltype.Core.DevTools"],
  { cwd: root, stdio: "inherit" },
);
const demos: Demo[] = EXAMPLES.map((example) => {
  const frames: Frame[] = [];
  for (let i = 1; i <= example.keys.length; i++) {
    const keys = example.keys.slice(0, i);
    // --repro は打つキーの前後の空白を除くので、空白で終わるところは、空白の前までの表示のあとに空白を打った形にする
    // (英語の後の空白は、その英語を確定する)
    if (keys.endsWith(" ")) {
      const before = frames.at(-1);
      if (!before)
        throw new Error(`空白で始まる例は打てません: ${example.keys}`);
      frames.push({
        committed: `${before.committed}${before.composing} `,
        composing: "",
      });
      continue;
    }
    const { committed, composing } = repro(keys, "none", example.context);
    frames.push({ committed, composing: composing ?? "" });
  }
  const { committed, composing } = repro(
    example.keys,
    "enter",
    example.context,
  );
  if (composing)
    throw new Error(
      `Enter のあとに確定していない文字があります: ${example.keys} → ${composing}`,
    );
  console.log(`${example.keys} → ${committed}`);
  return { ...example, frames, committed };
});
writeFileSync(
  new URL("../public/assets/demo.generated.json", import.meta.url),
  `${JSON.stringify(demos, null, 2)}\n`,
);
