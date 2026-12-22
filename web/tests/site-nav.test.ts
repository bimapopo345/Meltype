/* SPDX-License-Identifier: GPL-3.0-or-later */
/* Copyright (C) 2026 Meltype Contributors */

import assert from "node:assert/strict";
import { describe, it } from "node:test";

import { siteNav } from "../src/site-nav.ts";

const current = (html: string) =>
  [...html.matchAll(/<a [^>]*aria-current="page"[^>]*>([^<]*)<\/a>/g)].map(
    (m) => m[1],
  );
const hrefs = (html: string) =>
  [...html.matchAll(/href="([^"]*)"/g)].map((m) => m[1]);

describe("ヘッダーのナビ", () => {
  it("どのページでも同じリンクを同じ順に並べる", () => {
    const top = hrefs(siteNav("/"));
    for (const path of [
      "/guide/",
      "/guide/linux/",
      "/typing/",
      "/report/",
      "/nothing",
    ])
      assert.deepEqual(hrefs(siteNav(path)), top);
  });

  it("今いるページとその下のページに aria-current を付け、トップの節へのリンクには付けない", () => {
    assert.deepEqual(current(siteNav("/")), []);
    assert.deepEqual(current(siteNav("/guide/linux/")), ["使い方ガイド"]);
    assert.deepEqual(current(siteNav("/report/")), ["問題を報告する"]);
  });
});
