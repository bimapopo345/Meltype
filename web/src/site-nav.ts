/* SPDX-License-Identifier: GPL-3.0-or-later */
/* Copyright (C) 2026 Meltype Contributors */

// サイトのヘッダーのナビ。どのページも同じ項目にするので、HTML には空の <nav data-site-nav> だけを書き、Worker がここの中身を入れる。
// 報告ダッシュボード (内部向け) は自分のナビを持つ。

type Link = { label: string; href: string; className?: string };

const LINKS: Link[] = [
  { label: "できること", href: "/#features" },
  { label: "インストール", href: "/#install" },
  { label: "使い方ガイド", href: "/guide/" },
  { label: "更新情報", href: "/#updates" },
  { label: "タイピング", href: "/typing/" },
  { label: "問題を報告する", href: "/report/", className: "nav-report" },
];

// data-download-link は、トップでは site.js が OS に合わせて書き換える
const DOWNLOAD = `<a class="btn btn-small" href="https://github.com/meltype/Meltype/releases/latest" data-download-link><svg class="ic"><use href="/assets/img/icons.svg#i-download"/></svg>ダウンロード</a>`;

/** pathname のページのナビの中身。そのページ (と、その下のページ) へのリンクに aria-current を付ける。 */
export function siteNav(pathname: string): string {
  const links = LINKS.map(({ label, href, className }) => {
    const current = !href.includes("#") && pathname.startsWith(href);
    const attributes = [
      `href="${href}"`,
      className ? `class="${className}"` : "",
      current ? 'aria-current="page"' : "",
    ].filter(Boolean);
    return `<a ${attributes.join(" ")}>${label}</a>`;
  });
  return [...links, DOWNLOAD].join("");
}
