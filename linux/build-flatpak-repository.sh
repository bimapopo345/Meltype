#!/usr/bin/env bash
# SPDX-License-Identifier: GPL-3.0-or-later
# Copyright (C) 2026 Meltype Contributors
#
# Build a signed, single-version Flatpak (OSTree) repository of the channel (stable or pre) for https://pkg.meltype.moe
# and the meltype.flatpakrepo file that users pass to `flatpak remote-add`.
# Signs the commits and the summary with the same key as the apt repository.
# Usage: APT_SIGNING_KEY_B64=... APT_SIGNING_KEY_PASSPHRASE=... \
#        bash linux/build-flatpak-repository.sh <channel> <site-root> <.flatpak>...
# Takes the org.fcitx.Fcitx5.Addon.Meltype bundles (linux/build-flatpak.sh) for x86_64 and aarch64.
# Needs: flatpak, ostree, gpg
set -euo pipefail

if [[ $# -lt 3 ]]; then
  echo "Usage: $0 <stable|pre> <output root> <.flatpak>..." >&2
  exit 2
fi

# shellcheck source=repository-channel.sh source-path=SCRIPTDIR
source "$(dirname "$0")/repository-channel.sh" "$1"
site_root="$2"
shift 2
id=org.fcitx.Fcitx5.Addon.Meltype
# The branch is stable in both channels: it is the version of the fcitx5 Flatpak's extension point, so the channels are separate remotes.
expected="runtime/$id/aarch64/stable runtime/$id/x86_64/stable"
repo="$site_root/${channel_path}flatpak"
rm -rf "${repo:?}"

if [[ -z "${APT_SIGNING_KEY_B64:-}" ]]; then
  echo "Error: set the APT_SIGNING_KEY_B64 environment variable." >&2
  exit 1
fi

gpg_home="$(mktemp -d)"
chmod 700 "$gpg_home"
trap 'gpgconf --homedir "$gpg_home" --kill gpg-agent; rm -rf "$gpg_home"' EXIT
export GNUPGHOME="$gpg_home"
printf '%s' "$APT_SIGNING_KEY_B64" | base64 --decode | gpg --batch --import

fingerprint="$(gpg --batch --with-colons --list-secret-keys | awk -F: '$1 == "sec" { want = 1; next } want && $1 == "fpr" { print $10; exit }')"
if [[ -z "$fingerprint" ]]; then
  echo "Error: no private signing key was found in APT_SIGNING_KEY_B64." >&2
  exit 1
fi
# meltype.flatpakrepo carries the key, and users who added the remote keep verifying with it, so a different key must not be published.
# docs/LINUX.md writes the fingerprint for pacman-key --lsign-key.
documented="$(sed -n 's/.*pacman-key --lsign-key \([0-9A-F]*\).*/\1/p' "$(dirname "$0")/../docs/LINUX.md")"
if [[ "$documented" != "$fingerprint" ]]; then
  echo "Error: the signing key $fingerprint differs from the fingerprint in docs/LINUX.md ($documented)." >&2
  exit 1
fi
# flatpak signs through gpgme, which has no option for a passphrase. Give the passphrase to gpg-agent beforehand.
if [[ -n "${APT_SIGNING_KEY_PASSPHRASE:-}" ]]; then
  echo allow-preset-passphrase > "$gpg_home/gpg-agent.conf"
  gpgconf --homedir "$gpg_home" --kill gpg-agent
  gpg --batch --with-colons --with-keygrip --list-secret-keys "$fingerprint" | awk -F: '$1 == "grp" { print $10 }' |
    while read -r keygrip; do
      "$(gpgconf --list-dirs libexecdir)/gpg-preset-passphrase" --preset -P "$APT_SIGNING_KEY_PASSPHRASE" "$keygrip"
    done
fi

mkdir -p "$repo"
ostree init --mode=archive --repo="$repo"
for bundle in "$@"; do
  if [[ ! -f "$bundle" ]]; then
    echo "Error: bundle not found: $bundle" >&2
    exit 1
  fi
  flatpak build-import-bundle --gpg-sign="$fingerprint" "$repo" "$bundle"
done
# Two bundles of the same architecture import into the same ref, so check the refs, not the bundles.
refs="$(ostree refs --repo="$repo" | sort | tr '\n' ' ')"
if [[ "$refs" != "$expected " || $# -ne 2 ]]; then
  echo "Error: expected one bundle for each of $expected, got $# bundles with $refs." >&2
  exit 1
fi
flatpak build-update-repo --gpg-sign="$fingerprint" --title="$channel_title" --default-branch=stable "$repo"

cat > "$repo/meltype.flatpakrepo" <<EOF
[Flatpak Repo]
Title=$channel_title
Url=https://pkg.meltype.moe/${channel_path}flatpak/
Homepage=https://github.com/meltype/Meltype
Comment=Meltype for the fcitx5 Flatpak (org.fcitx.Fcitx5)
GPGKey=$(gpg --batch --export "$fingerprint" | base64 -w0)
EOF

echo "Signed Flatpak repository created at $repo"
