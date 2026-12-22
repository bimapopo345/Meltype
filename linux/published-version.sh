#!/usr/bin/env bash
# SPDX-License-Identifier: GPL-3.0-or-later
# Copyright (C) 2026 Meltype Contributors
#
# Prints the version of the repository published under s3://meltype-packages/<prefix>, or nothing if it has none
# (a channel not published yet, or a repository published before .github/workflows/packages.yml wrote the version file).
# packages.yml uploads <prefix>/version last, so it names the version whose index is complete.
# Usage: AWS_ENDPOINT_URL=... AWS_ACCESS_KEY_ID=... AWS_SECRET_ACCESS_KEY=... bash linux/published-version.sh <prefix>
# Needs: aws
set -euo pipefail

if [[ $# -ne 1 ]]; then
  echo "Usage: $0 <prefix>" >&2
  exit 2
fi
key="$1/version"
# aws s3 cp exits 1 both for a missing object and for a failed request, so list first: the listing succeeds with no keys.
keys="$(aws s3api list-objects-v2 --bucket meltype-packages --prefix "$key" --query 'Contents[].Key' --output text)"
if ! grep -qxF "$key" <<< "${keys//$'\t'/$'\n'}"; then
  exit 0
fi
aws s3 cp "s3://meltype-packages/$key" - | tr -d '[:space:]'
