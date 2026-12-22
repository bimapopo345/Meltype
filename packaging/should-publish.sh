#!/usr/bin/env bash
# SPDX-License-Identifier: GPL-3.0-or-later
# Copyright (C) 2026 Meltype Contributors
#
# Prints true if <version> may replace <published> (the version a repository or cask has now, empty if none), false if it is older.
# The repositories (.github/workflows/packages.yml) and the Homebrew casks hold only one version,
# so a release of an older line (1.8.1 after 1.9.0, or after 1.9.0-pre.1 in the prerelease channel) must not replace a newer one.
# The same version prints true, so a rerun publishes again.
# Versions compare like the packages: - becomes ~ (1.9.0~pre.1 < 1.9.0), and sort -V orders ~ the same way as dpkg.
# Usage: bash packaging/should-publish.sh <version> <published>
set -euo pipefail

if [[ $# -ne 2 ]]; then
  echo "Usage: $0 <version> <published>" >&2
  exit 2
fi
for version in "$1" "$2"; do
  if [[ -n "$version" && ! "$version" =~ ^[0-9][A-Za-z0-9.+-]*$ ]]; then
    echo "Error: not a version: $version" >&2
    exit 2
  fi
done

new="${1//-/\~}"
published="${2//-/\~}"
if [[ -z "$published" || "$new" == "$published" ]]; then
  echo true
elif [[ "$(printf '%s\n%s\n' "$new" "$published" | sort -V | head -n 1)" == "$new" ]]; then
  echo "$1 is older than the published $2." >&2
  echo false
else
  echo true
fi
