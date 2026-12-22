/* SPDX-License-Identifier: GPL-3.0-or-later */
/* Copyright (C) 2026 Meltype Contributors */

import {
  at,
  detectOs,
  escapeHtml,
  formatDate,
  formatNumber,
  getJson,
  icon,
  initCopyButtons,
  initHeader,
  prefersReducedMotion,
  requireElement,
} from "./common.js";
import { formatBytes } from "./report-schema.js";

/** @typedef {ReturnType<typeof detectOs>} Os */

/**
 * トップの見本の 1 つの例。web/scripts/make-demo.ts が Meltype で実際に打って public/assets/demo.generated.json に書く
 * @typedef {object} Demo
 * @property {string} keys 打つキー
 * @property {string} app
 * @property {string} note
 * @property {string} context 入力欄のキャレットの前にある文字
 * @property {Frame[]} frames keys を 1 文字ずつ打ったあとの表示 (keys と同じ数)
 * @property {string} committed Enter を押したあとに入力欄に入った文字
 */
/** @typedef {{ committed: string, composing: string }} Frame */

/**
 * @param {number} ms
 * @param {AbortSignal} signal
 * @returns {Promise<void>}
 */
const sleep = (ms, signal) =>
  new Promise((resolve, reject) => {
    const timer = setTimeout(resolve, ms);
    signal.addEventListener(
      "abort",
      () => {
        clearTimeout(timer);
        reject(new DOMException("stopped", "AbortError"));
      },
      { once: true },
    );
  });

async function initDemo() {
  const root = document.querySelector("[data-demo]");
  if (!root) return;
  const line = requireElement("[data-demo-line]", Element, root);
  const keys = requireElement("[data-demo-keys]", Element, root);
  const app = requireElement("[data-demo-app]", Element, root);
  const note = requireElement("[data-demo-note]", Element, root);
  const press = requireElement("[data-demo-press]", Element, root);
  const picker = requireElement("[data-demo-picker]", Element, root);
  /** @type {Demo[]} */
  const demos = await getJson("/assets/demo.generated.json");
  const reduced = prefersReducedMotion();
  let current = 0;
  /** @type {AbortController | null} */
  let controller = null;
  let paused = reduced;
  let visible = true;

  const buttons = demos.map((demo, index) => {
    const button = document.createElement("button");
    button.type = "button";
    button.textContent = demo.keys;
    button.setAttribute("aria-pressed", "false");
    button.addEventListener("click", () => start(index));
    picker.append(button);
    return button;
  });
  const playButton = document.createElement("button");
  playButton.type = "button";
  playButton.className = "demo-play";
  picker.append(playButton);
  const syncPlay = () => {
    playButton.textContent = paused ? "▶ 再生" : "❚❚ 止める";
    playButton.setAttribute(
      "aria-label",
      paused ? "見本の再生を始める" : "見本の再生を止める",
    );
  };
  playButton.addEventListener("click", () => {
    paused = !paused;
    syncPlay();
    if (paused) stop();
    else start(current);
  });
  syncPlay();

  /**
   * @param {Demo} demo
   * @param {Frame} frame
   * @param {boolean} typing キャレットを出す (Enter を押す前)
   */
  function render(demo, frame, typing) {
    const parts = [];
    if (demo.context)
      parts.push(`<span class="ctx">${escapeHtml(demo.context)}</span>`);
    parts.push(`<span class="committed">${escapeHtml(frame.committed)}</span>`);
    if (frame.composing)
      parts.push(
        `<span class="composing">${escapeHtml(frame.composing)}</span>`,
      );
    if (typing) parts.push('<span class="caret"></span>');
    line.innerHTML = parts.join("");
  }

  /** @param {string} name */
  function showKey(name) {
    press.innerHTML = name ? `<kbd>${escapeHtml(name)}</kbd>` : "";
  }

  /** @param {number} index */
  function select(index) {
    const demo = at(demos, index);
    buttons.forEach((button, i) =>
      button.setAttribute("aria-pressed", String(i === index)),
    );
    app.textContent = demo.app;
    note.textContent = demo.note;
    showKey("");
    return demo;
  }

  /** @param {Demo} demo */
  function showDone(demo) {
    keys.textContent = demo.keys;
    render(demo, { committed: demo.committed, composing: "" }, false);
  }

  /**
   * @param {number} index
   * @param {AbortSignal} signal
   */
  async function play(index, signal) {
    const demo = select(index);
    keys.textContent = "";
    render(demo, { committed: "", composing: "" }, true);
    await sleep(500, signal);
    for (const [i, frame] of demo.frames.entries()) {
      keys.textContent = demo.keys.slice(0, i + 1);
      render(demo, frame, true);
      await sleep(demo.keys[i] === " " ? 140 : 70 + Math.random() * 90, signal);
    }
    await sleep(900, signal);
    showKey("Enter");
    showDone(demo);
    await sleep(2600, signal);
    showKey("");
  }

  function stop() {
    if (controller) controller.abort();
    controller = null;
  }

  /** @param {number} index */
  async function start(index) {
    stop();
    current = index;
    if (paused || !visible) {
      showDone(select(index));
      return;
    }
    controller = new AbortController();
    const { signal } = controller;
    try {
      for (;;) {
        await play(current, signal);
        current = (current + 1) % demos.length;
      }
    } catch (e) {
      if (!(e instanceof DOMException && e.name === "AbortError")) throw e;
    }
  }

  const observer = new IntersectionObserver((entries) => {
    const now = at(entries, entries.length - 1).isIntersecting;
    if (now === visible) return;
    visible = now;
    // 見えないあいだは止めて、打ち終わった形にしておく (途中の文字のまま残さない)
    if (!visible || !paused) start(current);
  });
  observer.observe(root);
  document.addEventListener("visibilitychange", () => {
    if (document.hidden) stop();
    else if (!paused && visible) start(current);
  });
  start(0);
}

function initSnow() {
  const found = document.querySelector("[data-snow]");
  if (!(found instanceof HTMLCanvasElement) || prefersReducedMotion()) return;
  const canvas = found;
  const context2d = canvas.getContext("2d");
  if (!context2d) throw new Error("canvas の 2D コンテキストを作れません");
  const context = context2d;
  const palettes = {
    light: ["rgba(127,208,245,0.55)", "rgba(178,224,248,0.85)"],
    dark: ["rgba(255,255,255,0.5)", "rgba(158,220,248,0.4)"],
  };
  /** @type {{ x: number, y: number, r: number, speed: number, drift: number, color: string }[]} */
  let flakes = [];
  let width = 0;
  let height = 0;
  let frame = 0;
  let running = false;

  function resize() {
    const ratio = Math.min(window.devicePixelRatio || 1, 2);
    width = canvas.clientWidth;
    height = canvas.clientHeight;
    canvas.width = width * ratio;
    canvas.height = height * ratio;
    context.setTransform(ratio, 0, 0, ratio, 0, 0);
    const colors =
      palettes[
        getComputedStyle(document.documentElement).colorScheme === "dark"
          ? "dark"
          : "light"
      ];
    const count = Math.round(Math.min(18, width / 70));
    flakes = Array.from({ length: count }, () => ({
      x: Math.random() * width,
      y: Math.random() * height,
      r: 1.2 + Math.random() * 2,
      speed: 0.12 + Math.random() * 0.25,
      drift: Math.random() * Math.PI * 2,
      color: at(colors, Math.floor(Math.random() * colors.length)),
    }));
  }

  function tick() {
    context.clearRect(0, 0, width, height);
    for (const flake of flakes) {
      flake.y += flake.speed;
      flake.drift += 0.008;
      flake.x += Math.sin(flake.drift) * 0.25;
      if (flake.y > height + 6) {
        flake.y = -6;
        flake.x = Math.random() * width;
      }
      context.beginPath();
      context.fillStyle = flake.color;
      context.arc(flake.x, flake.y, flake.r, 0, Math.PI * 2);
      context.fill();
    }
    frame = requestAnimationFrame(tick);
  }

  /** @param {boolean} on */
  function setRunning(on) {
    if (on === running) return;
    running = on;
    if (on) frame = requestAnimationFrame(tick);
    else cancelAnimationFrame(frame);
  }

  resize();
  window.addEventListener("resize", resize);
  window
    .matchMedia("(prefers-color-scheme: dark)")
    .addEventListener("change", resize);
  new IntersectionObserver((entries) =>
    setRunning(
      at(entries, entries.length - 1).isIntersecting && !document.hidden,
    ),
  ).observe(canvas);
  document.addEventListener("visibilitychange", () =>
    setRunning(!document.hidden),
  );
}

// スクロールして見えてきたところを、下からふわっと出す。
// 並んだカードは少しずつずらして出す。動きを減らす設定のときは何もしない (最初から全部見える)。
const REVEAL =
  ".sec-title, .lead, .cards-3 > *, .pills, .group-head, .feat, .os-tabs, .os-panel, .release, .faq > *, .thanks-block, .star-history, .badges, #license .body-text, #license .fold";

function initReveal() {
  if (prefersReducedMotion() || !("IntersectionObserver" in window)) return;
  const targets = [
    ...document.querySelectorAll(`main .section :is(${REVEAL})`),
  ];
  const observer = new IntersectionObserver(
    (entries) => {
      for (const entry of entries) {
        if (!entry.isIntersecting) continue;
        entry.target.classList.add("is-in");
        observer.unobserve(entry.target);
      }
    },
    { rootMargin: "0px 0px -8% 0px", threshold: 0.08 },
  );
  /** @param {Element} element */
  const watch = (element) => {
    if (!(element instanceof HTMLElement || element instanceof SVGElement))
      throw new Error("dataset と style の無い要素は出せません");
    if (element.hasAttribute("data-reveal")) return;
    const parent = element.parentElement;
    if (!parent) throw new Error("親の無い要素は出せません");
    const siblings = [...parent.children].filter((child) =>
      child.matches(REVEAL),
    );
    const index = Math.max(0, siblings.indexOf(element));
    element.dataset.reveal = "";
    element.style.setProperty(
      "--reveal-delay",
      `${Math.min(index % 3, 2) * 0.07}s`,
    );
    observer.observe(element);
  };
  targets.forEach(watch);
  document.documentElement.classList.add("has-reveal");
  // 後から差し込まれる更新情報も同じように出す
  const releases = document.querySelector("[data-releases]");
  if (releases)
    new MutationObserver(() =>
      releases.querySelectorAll(".release").forEach(watch),
    ).observe(releases, { childList: true });
}

// role="tab" の並び (tabs) と、それぞれで開く panels の切り替え。キー操作は WAI-ARIA のタブのとおり (矢印・Home・End)。
// OS・機能の種類・更新情報のタブで同じ動きにするため、切り替えはここだけで行う。
// shown は隠れていた panel を開いたとき、clicked はタブを押したときに呼ぶ。選んだ番号で切り替える関数を返す。
/** @type {Record<string, number | undefined>} */
const ARROW_STEPS = { ArrowRight: 1, ArrowDown: 1, ArrowLeft: -1, ArrowUp: -1 };

/**
 * @param {HTMLElement[]} tabs
 * @param {HTMLElement[]} panels
 * @param {{ shown?: (panel: HTMLElement) => void, clicked?: (event: MouseEvent, tab: HTMLElement) => void }} [callbacks]
 * @returns {(index: number, focus: boolean) => void}
 */
function initTablist(tabs, panels, { shown, clicked } = {}) {
  /**
   * @param {number} index
   * @param {boolean} focus
   */
  const select = (index, focus) => {
    tabs.forEach((tab, i) => {
      const on = i === index;
      const panel = at(panels, i);
      tab.setAttribute("aria-selected", String(on));
      tab.tabIndex = on ? 0 : -1;
      if (on && panel.hidden) {
        panel.hidden = false;
        if (shown) shown(panel);
      } else if (!on) {
        panel.hidden = true;
      }
    });
    if (focus) at(tabs, index).focus();
  };
  tabs.forEach((tab, index) => {
    tab.addEventListener("click", (event) => {
      select(index, false);
      if (clicked) clicked(event, tab);
    });
    tab.addEventListener("keydown", (event) => {
      const step = ARROW_STEPS[event.key];
      if (event.key === "Home") select(0, true);
      else if (event.key === "End") select(tabs.length - 1, true);
      else if (step) select((index + step + tabs.length) % tabs.length, true);
      else return;
      event.preventDefault();
    });
  });
  return select;
}

/** @param {Os} os */
function initTabs(os) {
  const list = document.querySelector("[data-tabs]");
  if (!list) return;
  const tabs = [...list.querySelectorAll('[role="tab"]')].filter(
    (tab) => tab instanceof HTMLElement,
  );
  const select = initTablist(
    tabs,
    tabs.map((tab) => {
      const id = tab.getAttribute("aria-controls");
      const panel = id === null ? null : document.getElementById(id);
      if (!panel) throw new Error(`${id} のタブの中身がありません`);
      return panel;
    }),
  );
  const preferred = tabs.findIndex((tab) => tab.dataset.os === os);
  if (preferred >= 0) select(preferred, false);
}

// 「混ぜて打つ」「変換」などの機能の種類をタブにして、選んだ 1 つだけを出す。
// (前はページ内リンクだったため、6 つの節が全部開いたまま縦に並び、開閉できるように見えて閉じられなかった)
// JS が動かないときは今までどおり全部見える。#f-code のようなリンクで来たときはその種類を開く。
function initFeatureTabs() {
  const list = document.querySelector(".pills");
  if (!list) return;
  const tabs = [...list.querySelectorAll('a[href^="#f-"]')].filter(
    (tab) => tab instanceof HTMLElement,
  );
  const panels = tabs
    .map((tab) => document.querySelector(String(tab.getAttribute("href"))))
    .filter((panel) => panel instanceof HTMLElement);
  if (panels.length !== tabs.length) return;
  list.setAttribute("role", "tablist");
  tabs.forEach((tab, index) => {
    const panel = at(panels, index);
    tab.id = `tab-${panel.id}`;
    tab.setAttribute("role", "tab");
    tab.setAttribute("aria-controls", panel.id);
    panel.setAttribute("role", "tabpanel");
    panel.setAttribute("aria-labelledby", tab.id);
  });
  const select = initTablist(tabs, panels, {
    shown: (panel) => {
      // 開いた節の中身はスクロールで出す動きを待たずに見せ、節ごとふわっと出す
      panel
        .querySelectorAll("[data-reveal]")
        .forEach((element) => element.classList.add("is-in"));
      panel.classList.remove("is-entering");
      void panel.offsetWidth;
      panel.classList.add("is-entering");
    },
    clicked: (event, tab) => {
      event.preventDefault();
      history.replaceState(null, "", tab.getAttribute("href"));
      tab.scrollIntoView({ block: "nearest", inline: "nearest" });
    },
  });
  panels.forEach((panel) => (panel.hidden = true));
  const fromHash = panels.findIndex(
    (panel) => `#${panel.id}` === location.hash,
  );
  select(Math.max(0, fromHash), false);
  list.classList.add("is-tabs");
}

function initScrollSpy() {
  // ナビはどのページでも同じ (src/site-nav.ts) なので、トップの節へのリンクは /#features の形
  const links = [...document.querySelectorAll('.site-nav a[href^="/#"]')];
  /** @type {Map<Element, Element[]>} */
  const targets = new Map();
  for (const link of links) {
    const target = document.querySelector(
      String(link.getAttribute("href")).slice(1),
    );
    if (!target) continue;
    const list = targets.get(target);
    if (list) list.push(link);
    else targets.set(target, [link]);
  }
  /** @type {Set<Element>} */
  const visible = new Set();
  const observer = new IntersectionObserver(
    (entries) => {
      for (const entry of entries) {
        if (entry.isIntersecting) visible.add(entry.target);
        else visible.delete(entry.target);
      }
      const current = [...targets].find(([t]) => visible.has(t));
      links.forEach((link) => link.classList.remove("is-current"));
      if (current)
        current[1].forEach((link) => link.classList.add("is-current"));
    },
    { rootMargin: "-30% 0px -60% 0px" },
  );
  targets.forEach((_, target) => observer.observe(target));
}

// Linux はディストリビューションごとに入れ方が違うので、パッケージは直接落とさずに docs/LINUX.md の手順へ案内する。
/** @type {Partial<Record<Os, string>>} */
const OS_ASSET = { windows: "setup.exe", mac: "mac.zip" };
/** @type {Partial<Record<Os, string>>} */
const OS_LABEL = {
  windows: "Windows 版をダウンロード",
  mac: "Mac 版をダウンロード",
  linux: "Linux 版の入れ方",
};

/** @param {string} text */
function inline(text) {
  /** @type {string[]} */
  const codes = [];
  let html = escapeHtml(text).replace(/`([^`]+)`/g, (_, code) => {
    codes.push(`<code>${code}</code>`);
    return `\u0000${codes.length - 1}\u0000`;
  });
  html = html
    // 画像は代わりの文字にする
    .replace(
      /&lt;img src=&quot;[^&]*&quot; alt=&quot;([^&]*)&quot;.*?&gt;/g,
      "$1",
    )
    .replace(
      /(^|[\s(,])#(\d+)(?=[\s,)]|$)/g,
      '$1<a class="issue" href="https://github.com/meltype/Meltype/issues/$2">#$2</a>',
    )
    .replace(/\[([^\]]+)\]\((https?:\/\/[^\s)]+)\)/g, '<a href="$2">$1</a>')
    .replace(
      /(^|[\s(])(https:\/\/github\.com\/[\w.-]+\/[\w.-]+\/(?:pull|issues)\/(\d+))/g,
      '$1<a href="$2">#$3</a>',
    )
    .replace(/(^|[\s(])(https?:\/\/[^\s<]+)/g, '$1<a href="$2">$2</a>')
    .replace(/\*\*([^*]+)\*\*/g, "<strong>$1</strong>")
    .replace(/(^|[\s(（])@([A-Za-z0-9-]+(?:\[bot\])?)/g, (_, lead, login) =>
      login.endsWith("[bot]")
        ? `${lead}@${login}`
        : `${lead}<a href="https://github.com/${login}">@${login}</a>`,
    );
  return html.replace(/\u0000(\d+)\u0000/g, (_, index) =>
    at(codes, Number(index)),
  );
}

// トップの更新情報には、リリースノートの最初の段落 (版の要約) だけを出す。見出し・一覧・先頭の画像 (<p align="center">) の行から始まる段落は飛ばす
/** @param {string} notes */
function releaseSummary(notes) {
  const block = notes
    .split(/\n\s*\n/)
    .map((b) => b.trim())
    .find((b) => b && !/^(#|<|!\[|[-*] |\|)/.test(b));
  return block ? block.split("\n").map(inline).join("<br>") : "";
}

/**
 * /api/github の本文 (web/src/github.ts の fetchSummary)
 * @typedef {{ name: string, size: number, url: string, digest: string | null }} Asset
 * @typedef {{ tag: string, name: string, prerelease: boolean, publishedAt: string, url: string, notes: string, assets: Asset[] }} Release
 * @typedef {{ login: string, avatar: string, url: string }} Contributor
 * @typedef {{ stars: number, totalDownloads: number, releases: Release[], contributors: Contributor[], sponsors: string[] }} GitHubSummary
 */

/**
 * @param {Release} release
 * @param {string} suffix
 */
function assetFor(release, suffix) {
  return release.assets.find((asset) => asset.name.endsWith(suffix));
}

/**
 * @param {Release} release
 * @param {Release | undefined} latest
 */
function renderRelease(release, latest) {
  const badges = [];
  if (release === latest)
    badges.push('<span class="badge is-sky">最新の版</span>');
  if (release.prerelease)
    badges.push('<span class="badge is-pink">プレビュー版</span>');
  return `<article class="release${release === latest ? " is-latest" : ""}">
    <div class="release-head">
      <h3><a href="${escapeHtml(release.url)}">${escapeHtml(release.name)}</a></h3>
      ${badges.join("")}
      <span class="release-date">${formatDate(release.publishedAt)}</span>
    </div>
    <p class="release-summary">${releaseSummary(release.notes || "")}</p>
    <a class="release-more" href="${escapeHtml(release.url)}">変更点をすべて読む (GitHub)${icon("external")}</a>
  </article>`;
}

// 通常版とプレビュー版は、混ぜて日付順に並べると版の流れが分かりにくいので、タブで分ける (#2618)
/** @param {GitHubSummary} data */
function renderReleases(data) {
  const box = document.querySelector("[data-releases]");
  if (!box || !data.releases.length) return;
  const stable = data.releases.filter((r) => !r.prerelease);
  // 最新の通常版より古いプレビュー版は、その通常版に含まれるので出さない
  const preview = data.releases.filter(
    (r) =>
      r.prerelease &&
      (!stable[0] || new Date(r.publishedAt) > new Date(stable[0].publishedAt)),
  );
  const lists = [
    { id: "releases-stable", label: "通常版", releases: stable },
    { id: "releases-preview", label: "プレビュー版", releases: preview },
  ].filter((list) => list.releases.length);
  const tablist =
    lists.length > 1
      ? `<div class="pills is-tabs" role="tablist" aria-label="版の種類">${lists
          .map(
            (list) =>
              `<button type="button" role="tab" id="tab-${list.id}" aria-controls="${list.id}">${list.label}</button>`,
          )
          .join("")}</div>`
      : "";
  box.innerHTML =
    tablist +
    lists
      .map(
        (list) =>
          `<div class="release-list" id="${list.id}"${tablist ? ` role="tabpanel" aria-labelledby="tab-${list.id}"` : ""}>${list.releases.map((release) => renderRelease(release, stable[0])).join("")}</div>`,
      )
      .join("");
  const tabs = [...box.querySelectorAll('[role="tab"]')].filter(
    (tab) => tab instanceof HTMLElement,
  );
  if (tabs.length)
    initTablist(
      tabs,
      [...box.querySelectorAll(".release-list")].filter(
        (list) => list instanceof HTMLElement,
      ),
    )(0, false);
}

/** @param {GitHubSummary} data */
function renderPeople(data) {
  const sponsors = document.querySelector("[data-sponsors]");
  if (sponsors && data.sponsors.length) {
    sponsors.innerHTML = data.sponsors
      .map(
        (login) =>
          `<li><a href="https://github.com/${escapeHtml(login)}" title="@${escapeHtml(login)}"><img src="https://github.com/${escapeHtml(login)}.png?size=120" alt="@${escapeHtml(login)}" width="60" height="60" loading="lazy"></a></li>`,
      )
      .join("");
  }
  const contributors = document.querySelector("[data-contributors]");
  if (contributors && data.contributors.length) {
    contributors.innerHTML = data.contributors
      .map((person) => {
        const avatar = `${person.avatar}${person.avatar.includes("?") ? "&" : "?"}s=120`;
        return `<li><a href="${escapeHtml(person.url)}" title="@${escapeHtml(person.login)}"><img src="${escapeHtml(avatar)}" alt="@${escapeHtml(person.login)}" width="60" height="60" loading="lazy"></a></li>`;
      })
      .join("");
    const count = document.querySelector("[data-contributor-count]");
    if (count) count.textContent = `${data.contributors.length} 人`;
  }
}

/**
 * @param {GitHubSummary} data
 * @param {Os} os
 */
function applyDownloads(data, os) {
  const latest = data.releases.find((r) => !r.prerelease);
  if (!latest) return;
  const version = latest.tag.replace(/^v/, "");
  const stats = {
    stars: formatNumber(data.stars),
    downloads: formatNumber(data.totalDownloads),
    version: latest.tag,
  };
  for (const [key, value] of Object.entries(stats)) {
    const element = document.querySelector(`[data-stat="${key}"]`);
    if (element) element.textContent = value;
  }
  document
    .querySelectorAll("[data-version-inline]")
    .forEach((element) => (element.textContent = version));
  document.querySelectorAll("[data-asset-link]").forEach((link) => {
    if (!(link instanceof HTMLAnchorElement)) return;
    const suffix = link.dataset.assetLink;
    if (suffix === undefined) return;
    const asset = assetFor(latest, suffix);
    if (!asset) return;
    link.href = asset.url;
    const code = link.querySelector("code");
    if (code) code.textContent = asset.name;
  });
  // OS が分からない PC では、いちばん使われている Windows のインストーラーを直接落とす。
  // スマホでは落としても使えないので、リリースのページのままにする。
  const target = OS_ASSET[os]
    ? os
    : os === "mobile" || os === "linux"
      ? null
      : "windows";
  const suffix = target && OS_ASSET[target];
  const asset = suffix ? assetFor(latest, suffix) : null;
  const main = document.querySelector("[data-download-main]");
  if (asset && target && main instanceof HTMLAnchorElement) {
    main.href = asset.url;
    requireElement("[data-download-label]", Element, main).textContent =
      OS_LABEL[target] ?? "";
    requireElement("[data-download-meta]", Element, main).textContent =
      `${latest.tag}・${asset.name.split("-").pop()}・${formatBytes(asset.size)}`;
    document
      .querySelectorAll("[data-download-link]:not([data-download-main])")
      .forEach((link) => {
        if (link instanceof HTMLAnchorElement) link.href = asset.url;
      });
  } else if (main && target) {
    requireElement("[data-download-meta]", Element, main).textContent =
      `${latest.tag}・Windows 10 / 11`;
  }
  const hashes = document.querySelector("[data-hashes]");
  const digests = latest.assets.flatMap((a) =>
    a.digest ? [{ name: a.name, digest: a.digest }] : [],
  );
  if (hashes instanceof HTMLElement && digests.length) {
    hashes.innerHTML =
      `<p>${escapeHtml(latest.tag)} の SHA-256:</p>` +
      digests
        .map(
          (a) =>
            `<div><b>${escapeHtml(a.name)}</b><br><code>${escapeHtml(a.digest.replace(/^sha256:/, ""))}</code></div>`,
        )
        .join("");
    hashes.hidden = false;
  }
}

/** @param {Os} os */
async function loadGitHub(os) {
  try {
    /** @type {GitHubSummary} */
    const data = await getJson("/api/github");
    applyDownloads(data, os);
    renderReleases(data);
    renderPeople(data);
  } catch (e) {
    console.warn("GitHub の情報を読めませんでした", e);
  }
}

/** @param {Os} os */
function initDownloadLabel(os) {
  const main = document.querySelector("[data-download-main]");
  if (!(main instanceof HTMLAnchorElement)) return;
  const label = OS_LABEL[os];
  if (label)
    requireElement("[data-download-label]", Element, main).textContent = label;
  const meta = () => requireElement("[data-download-meta]", Element, main);
  if (os === "mac") meta().textContent = "macOS 14.0 以降・Apple シリコン";
  if (os === "linux") {
    main.href =
      "https://github.com/meltype/Meltype/blob/main/docs/LINUX.md#インストール";
    meta().textContent = "IBus / fcitx5";
  }
  if (os === "mobile")
    meta().textContent = "PC で開いてください・Windows 10 / 11";
}

initHeader();
initCopyButtons();
const os = detectOs();
initDownloadLabel(os);
initTabs(os);
initFeatureTabs();
initScrollSpy();
initSnow();
initReveal();
initDemo();
loadGitHub(os);
