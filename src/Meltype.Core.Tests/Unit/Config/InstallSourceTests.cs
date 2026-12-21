// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Meltype Contributors

using Meltype.Config;

namespace Meltype.Tests;

/// <summary>入れ方と、プレリリース版も更新の対象かを見分ける (設定アプリの「今すぐ更新を確認」の案内)。Mac・Linux の入れ方は、パッケージマネージャーが置くファイルで見分ける。</summary>
public static class InstallSourceTests
{
    private const string App = "/opt/meltype/";

    private static InstallSource Linux(TempDirectory root, string? path = "/usr/local/bin:/usr/bin", string app = App) =>
        InstallSources.Detect(root.Path, app, path, mac: false, linux: true);

    [Fact]
    public static void Detect_FindsTheLinuxPackageManager()
    {
        using (var root = new TempDirectory())
        {
            root.Write("var/lib/dpkg/info/meltype.list", "");
            Assert.Equal(InstallSource.Apt, Linux(root));
        }
        using (var root = new TempDirectory())
        {
            root.Write("var/lib/pacman/local/meltype-1.9.0-1/desc", "");
            Assert.Equal(InstallSource.Pacman, Linux(root));
        }
        using (var root = new TempDirectory())
        {
            // meltype-fcitx5 だけが入っていても、meltype は pacman で入れていない
            root.Write("var/lib/pacman/local/meltype-fcitx5-1.9.0-1/desc", "");
            Assert.Equal(InstallSource.Other, Linux(root));
            // dnf の rpm のデータベースは読めないので、dnf があれば dnf とみなす
            root.Write("usr/bin/dnf", "");
            Assert.Equal(InstallSource.Dnf, Linux(root));
            Assert.Equal(InstallSource.Other, Linux(root, path: null));
            // fcitx5 の Flatpak の中で動いている
            root.Write(".flatpak-info", "");
            Assert.Equal(InstallSource.Flatpak, Linux(root));
        }
        using (var root = new TempDirectory())
        {
            Assert.Equal(InstallSource.Nix, Linux(root, app: "/nix/store/abc-meltype-1.9.0/opt/meltype/"));
            Assert.Equal(InstallSource.Other, Linux(root));
        }
    }

    [Fact]
    public static void Detect_FindsHomebrewOnMac()
    {
        using var root = new TempDirectory();
        Assert.Equal(InstallSource.Other, InstallSources.Detect(root.Path, "/Library/Input Methods/Meltype.app/", null, mac: true, linux: false));
        root.Write("opt/homebrew/Caskroom/meltype/1.9.0/.metadata", "");
        Assert.Equal(InstallSource.Homebrew, InstallSources.Detect(root.Path, "/Library/Input Methods/Meltype.app/", null, mac: true, linux: false));
        using (var pre = new TempDirectory())
        {
            pre.Write("usr/local/Caskroom/meltype@pre/1.9.1-pre.1/.metadata", "");
            Assert.Equal(InstallSource.Homebrew, InstallSources.Detect(pre.Path, "/Library/Input Methods/Meltype.app/", null, mac: true, linux: false));
        }
        // Windows はどれにも当たらない (ポータブル版はリリースのページを案内する)
        Assert.Equal(InstallSource.Other, InstallSources.Detect(root.Path, @"C:\Meltype\", null, mac: false, linux: false));
    }

    private static bool Prerelease(InstallSource source, TempDirectory root, bool setting = true, string version = "1.9.0") =>
        InstallSources.IncludesPrereleases(source, root.Path, setting, version);

    [Fact]
    public static void IncludesPrereleases_FollowsTheRegisteredChannelOfThePackageManager()
    {
        // パッケージマネージャーで入れたときは、登録したチャンネルで決まり、設定「プレリリース版も含める」は使わない
        (InstallSource Source, string File, string Stable, string Pre)[] channels =
        [
            (InstallSource.Apt, "etc/apt/sources.list.d/meltype.sources", "URIs: https://pkg.meltype.moe/apt\n", "URIs: https://pkg.meltype.moe/pre/apt\n"),
            (InstallSource.Pacman, "etc/pacman.conf", "[options]\n\n[meltype]\nServer = https://pkg.meltype.moe/arch/$arch\n",
                "[options]\n\n[meltype-pre]\nServer = https://pkg.meltype.moe/pre/arch/$arch\n"),
        ];
        foreach (var (source, file, stable, pre) in channels)
        {
            using var root = new TempDirectory();
            Assert.False(Prerelease(source, root), $"{source}: 登録が無い");
            root.Write(file, stable);
            Assert.False(Prerelease(source, root), $"{source}: 正式版のチャンネル");
            root.Write(file, pre);
            Assert.True(Prerelease(source, root, setting: false), $"{source}: プレリリースのチャンネル");
        }
        using (var root = new TempDirectory())
        {
            // dnf は正式版とプレリリースのリポジトリを両方登録する
            root.Write("etc/yum.repos.d/meltype.repo", "[meltype]\n");
            Assert.False(Prerelease(InstallSource.Dnf, root));
            root.Write("etc/yum.repos.d/meltype-pre.repo", "[meltype-pre]\n");
            Assert.True(Prerelease(InstallSource.Dnf, root, setting: false));
            root.Write("etc/yum.repos.d/meltype-pre.repo", "[meltype-pre]\nenabled=0\n");
            Assert.False(Prerelease(InstallSource.Dnf, root), "無効にしたプレリリースのリポジトリ");
        }
        using (var root = new TempDirectory())
        {
            // コメントにした行・無効にした段落は登録に数えない
            root.Write("etc/apt/sources.list", "# deb https://pkg.meltype.moe/pre/apt stable main\ndeb https://pkg.meltype.moe/apt stable main\n");
            root.Write("etc/apt/sources.list.d/meltype.sources",
                "Types: deb\nURIs: https://pkg.meltype.moe/apt\n\nTypes: deb\nURIs: https://pkg.meltype.moe/pre/apt\nEnabled: no\n");
            Assert.False(Prerelease(InstallSource.Apt, root));
            root.Write("etc/apt/sources.list.d/meltype.sources", "Types: deb\n# URIs: https://pkg.meltype.moe/apt\nURIs: https://pkg.meltype.moe/pre/apt\n");
            Assert.True(Prerelease(InstallSource.Apt, root));
        }
        using (var root = new TempDirectory())
        {
            root.Write("opt/homebrew/Caskroom/meltype/1.9.0/.metadata", "");
            Assert.False(Prerelease(InstallSource.Homebrew, root));
        }
        using (var root = new TempDirectory())
        {
            root.Write("opt/homebrew/Caskroom/meltype@pre/1.9.1-pre.1/.metadata", "");
            Assert.True(Prerelease(InstallSource.Homebrew, root, setting: false));
        }
    }

    [Fact]
    public static void IncludesPrereleases_FollowsTheSettingWhenMeltypeChecksForUpdates()
    {
        using var root = new TempDirectory();
        foreach (var source in new[] { InstallSource.WindowsInstaller, InstallSource.Other })
        {
            Assert.True(InstallSources.DeliveredByMeltype(source), source.ToString());
            Assert.True(Prerelease(source, root, setting: true), source.ToString());
            Assert.False(Prerelease(source, root, setting: false, version: "1.9.1-pre.1"), source.ToString());
        }
        foreach (var source in Enum.GetValues<InstallSource>().Except([InstallSource.WindowsInstaller, InstallSource.Other]))
            Assert.False(InstallSources.DeliveredByMeltype(source), source.ToString());
    }

    [Fact]
    public static void IncludesPrereleases_OfSelfBuilt_IsFalse()
    {
        // ソースからのビルドは、設定・版・登録したチャンネルによらず、リリースを確認しない
        using var root = new TempDirectory();
        root.Write("etc/yum.repos.d/meltype-pre.repo", "[meltype-pre]\n");
        Assert.False(Prerelease(InstallSource.SelfBuilt, root, setting: true, version: "1.9.1-pre.1"));
        Assert.False(InstallSources.DeliveredByMeltype(InstallSource.SelfBuilt));
    }

    [Fact]
    public static void IncludesPrereleases_OfFlatpak_FollowsTheVersion()
    {
        // Flatpak の remote は fcitx5 のサンドボックスの中から読めないので、今の版がプレリリースかで決める
        using var root = new TempDirectory();
        Assert.True(Prerelease(InstallSource.Flatpak, root, setting: false, version: "1.9.1-pre.1"));
        Assert.False(Prerelease(InstallSource.Flatpak, root, setting: true, version: "1.9.0"));
    }

    [Fact]
    public static void Route_DownloadsOnlyForTheWindowsInstaller()
    {
        foreach (var source in Enum.GetValues<InstallSource>())
        {
            var route = InstallSources.Route(source, prerelease: false);
            switch (source)
            {
                case InstallSource.WindowsInstaller: Assert.True(route is UpdateRoute.Download, source.ToString()); break;
                case InstallSource.Other: Assert.True(route is UpdateRoute.ReleasePage, source.ToString()); break;
                case InstallSource.SelfBuilt: Assert.True(route is UpdateRoute.Rebuild, source.ToString()); break;
                default: Assert.True(route is UpdateRoute.Command { Text.Length: > 0 }, source.ToString()); break;
            }
        }
        // Homebrew は cask の名前がチャンネルで違う
        Assert.Equal(new UpdateRoute.Command("brew upgrade --cask meltype@pre", null), InstallSources.Route(InstallSource.Homebrew, prerelease: true));
    }
}
