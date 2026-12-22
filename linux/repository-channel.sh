# SPDX-License-Identifier: GPL-3.0-or-later
# Copyright (C) 2026 Meltype Contributors
# shellcheck shell=bash disable=SC2034
#
# Sourced by linux/build-*-repository.sh with the channel as the argument. Sets:
#   channel_path  the directory of the channel under https://pkg.meltype.moe ("" or "pre/")
#   channel_name  the repository name: the dnf repo id and .repo file, and the pacman database and pacman.conf section
#   channel_title the repository title shown by dnf and flatpak
# stable has only releases; pre has both releases and prereleases (.github/workflows/packages.yml).
# Registered users depend on these; .github/workflows/packages.yml lists the URLs.
case "${1:-}" in
  stable)
    channel_path=""
    channel_name=meltype
    channel_title=Meltype
    ;;
  pre)
    channel_path="pre/"
    channel_name=meltype-pre
    channel_title="Meltype (prerelease)"
    ;;
  *)
    echo "Error: the channel must be stable or pre: ${1:-}" >&2
    exit 2
    ;;
esac
