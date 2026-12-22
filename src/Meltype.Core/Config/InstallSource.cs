// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Meltype Contributors

using System.Collections.Immutable;

namespace Meltype.Config;

/// <summary>
/// Meltype の入れ方。設定アプリの「今すぐ更新を確認」は、これで更新の方法 (<see cref="UpdateRoute"/>) と、プレリリース版も更新の対象かを決める。
/// Windows のインストール版と <see cref="Other"/> は Meltype が新しい版を確認し、ほかはパッケージマネージャーが更新する。
/// </summary>
public enum InstallSource
{
    /// <summary>ZIP・DMG・Windows のポータブル版・見分けられない入れ方。リリースのページを案内する。</summary>
    Other,
    /// <summary>Windows のインストーラー (winget で入れたときも同じ)。Meltype が新しい版をダウンロードして入れ替える。</summary>
    WindowsInstaller,
    /// <summary>ソースからビルドした版 (linux/build-cli.sh --install などで入れたもの)。リリースでなく、ソースを更新してビルドし直す。</summary>
    SelfBuilt,
    Homebrew,
    Apt,
    Dnf,
    Pacman,
    Flatpak,
    Nix,
}

public static class InstallSources
{
    /// <summary>Homebrew の置き場所 (Apple シリコンと Intel)。</summary>
    private static readonly ImmutableArray<string> HomebrewPrefixes = ["opt/homebrew", "usr/local"];

    /// <summary>
    /// この Meltype の入れ方。
    /// Mac・Linux では、リリース (タグ) でないビルドは版にコミット ID が付く (<see cref="ProjectInfo.BuildCommit"/>) ので、ソースからのビルドとみなす
    /// (linux/build-cli.sh --install は .deb・.rpm を入れるので、パッケージのデータベースでは apt・dnf に見える)。
    /// Nix は .git の無いソースからビルドするので、コミット ID が付かない。
    /// Windows は、コミット ID が付いてもポータブル版でなければインストール版にする (/pack のテスト版を入れた人も、次のリリースに更新する)。
    /// </summary>
    public static InstallSource Current =>
        OperatingSystem.IsWindows() ? AppPaths.IsPortable ? InstallSource.Other : InstallSource.WindowsInstaller
        : ProjectInfo.BuildCommit is not null ? InstallSource.SelfBuilt
        : Detect("/", AppContext.BaseDirectory, Environment.GetEnvironmentVariable("PATH"), OperatingSystem.IsMacOS(), OperatingSystem.IsLinux());

    /// <summary>
    /// Mac・Linux の入れ方を、ファイルがあるかだけで見分ける (パッケージマネージャーのコマンドは実行しない)。root はファイルシステムのルート (テストでは一時フォルダー)。
    /// Linux はパッケージマネージャーのデータベースにある meltype で見分ける。dnf (rpm) のデータベースは SQLite で読めないので、
    /// apt・pacman で入れていない Linux で dnf があれば dnf とみなす (今は rpm を zip で入れる道が無い)。
    /// </summary>
    public static InstallSource Detect(string root, string appDirectory, string? path, bool mac, bool linux)
    {
        if (appDirectory.StartsWith("/nix/store/", StringComparison.Ordinal)) return InstallSource.Nix;
        if (mac) return HomebrewCask(root) is null ? InstallSource.Other : InstallSource.Homebrew;
        if (!linux) return InstallSource.Other;
        // fcitx5 の Flatpak の extension は、fcitx5 の Flatpak の中で動く
        if (File.Exists(Path.Combine(root, ".flatpak-info"))) return InstallSource.Flatpak;
        if (File.Exists(Path.Combine(root, "var/lib/dpkg/info/meltype.list"))) return InstallSource.Apt;
        var pacman = Path.Combine(root, "var/lib/pacman/local");
        // pacman のデータベースは「名前-版-リリース」のフォルダー (meltype-1.9.0-1)。meltype-fcitx5 などのほかのパッケージと分けるため、名前の後は数字で始まる版だけ
        if (Directory.Exists(pacman) && Directory.EnumerateDirectories(pacman, "meltype-*").Any(d => Path.GetFileName(d)["meltype-".Length..] is [>= '0' and <= '9', ..])) return InstallSource.Pacman;
        if ((path ?? "").Split(':', StringSplitOptions.RemoveEmptyEntries).Any(dir => File.Exists(Path.Combine(root, dir.TrimStart('/'), "dnf")))) return InstallSource.Dnf;
        return InstallSource.Other;
    }

    /// <summary>Homebrew の cask (正式版とプレリリースのチャンネル。Casks/)。</summary>
    private static readonly ImmutableArray<string> HomebrewCasks = ["meltype", "meltype@pre"];

    /// <summary>入れた Homebrew の cask (無ければ null)。</summary>
    private static string? HomebrewCask(string root) =>
        HomebrewCasks.FirstOrDefault(cask => HomebrewPrefixes.Any(prefix => Directory.Exists(Path.Combine(root, prefix, "Caskroom", cask))));

    /// <summary>Meltype が新しい版を確認する入れ方か (プレリリース版も含めるかを、設定「プレリリース版も含める」で決める)。</summary>
    public static bool DeliveredByMeltype(InstallSource source) => source is InstallSource.WindowsInstaller or InstallSource.Other;

    /// <summary>この Meltype で、プレリリース版も更新の対象か。setting は設定「プレリリース版も含める」。</summary>
    public static bool IncludesPrereleases(InstallSource source, bool setting) => IncludesPrereleases(source, "/", setting, ProjectInfo.CoreVersion);

    /// <summary>
    /// パッケージマネージャーで入れたときは、プレリリースのチャンネル (docs/LINUX.md・docs/MACOS.md の「プレリリース版」) を登録したかで決める。
    /// root はファイルシステムのルート、version は今の版。
    /// </summary>
    public static bool IncludesPrereleases(InstallSource source, string root, bool setting, string version) => source switch
    {
        InstallSource.WindowsInstaller or InstallSource.Other => setting,
        InstallSource.Homebrew => HomebrewCask(root) == "meltype@pre",
        InstallSource.Apt => AptSources(root).Any(line => line.Contains("pkg.meltype.moe/pre/apt", StringComparison.Ordinal)),
        InstallSource.Dnf => File.Exists(Path.Combine(root, "etc/yum.repos.d/meltype-pre.repo"))
            && !File.ReadLines(Path.Combine(root, "etc/yum.repos.d/meltype-pre.repo")).Any(line => line.Replace(" ", "", StringComparison.Ordinal) == "enabled=0"),
        InstallSource.Pacman => File.Exists(Path.Combine(root, "etc/pacman.conf")) && File.ReadLines(Path.Combine(root, "etc/pacman.conf")).Any(line => line.Trim() == "[meltype-pre]"),
        // 登録した remote は fcitx5 の Flatpak のサンドボックスの中から読めないので、今の版がプレリリースかで決める
        // (プレリリースのチャンネルで正式版に更新した後は、次のプレリリース版を通知しない。flatpak update では更新される)
        InstallSource.Flatpak => ProjectInfo.IsPrerelease(version),
        // flake とソースからのビルドは main などのソースを使うので、リリースのチャンネルが無い
        InstallSource.Nix or InstallSource.SelfBuilt => false,
        _ => throw new ArgumentOutOfRangeException(nameof(source), source, null),
    };

    /// <summary>
    /// apt のリポジトリの有効な登録 (sources.list と sources.list.d の .list の行と、.sources の段落)。
    /// コメントにした行と Enabled: no の段落は除く (プレリリースのチャンネルの行をコメントにして戻した人もいる)。
    /// </summary>
    private static IEnumerable<string> AptSources(string root)
    {
        var list = Path.Combine(root, "etc/apt/sources.list");
        var directory = Path.Combine(root, "etc/apt/sources.list.d");
        var files = (Directory.Exists(directory) ? Directory.EnumerateFiles(directory) : []).Append(list);
        foreach (var file in files.Where(file => File.Exists(file) && Path.GetExtension(file) is ".sources" or ".list"))
        {
            var lines = File.ReadLines(file).Select(line => line.Trim()).Where(line => !line.StartsWith('#'));
            if (Path.GetExtension(file) == ".list")
            {
                foreach (var line in lines) yield return line;
                continue;
            }
            // .sources (deb822) は空行で段落を分ける
            foreach (var paragraph in string.Join('\n', lines).Split("\n\n", StringSplitOptions.RemoveEmptyEntries))
            {
                var disabled = paragraph.Split('\n').Any(line => line.Replace(" ", "", StringComparison.Ordinal).Equals("Enabled:no", StringComparison.OrdinalIgnoreCase));
                if (!disabled) yield return paragraph;
            }
        }
    }

    /// <summary>パッケージのデータベースでは、リポジトリから入れたかファイルから入れたかを見分けられない。ファイルから入れたときは、コマンドで更新されない。</summary>
    private const string FromFile = "リポジトリを登録せずにファイルから入れたときは、リリースのページから新しいファイルを入れ直してください。";

    /// <summary>入れ方の更新の方法。prerelease は、プレリリース版も更新の対象か (Homebrew の cask の名前が違う)。</summary>
    public static UpdateRoute Route(InstallSource source, bool prerelease) => source switch
    {
        InstallSource.WindowsInstaller => new UpdateRoute.Download(),
        InstallSource.Other => new UpdateRoute.ReleasePage(),
        InstallSource.SelfBuilt => new UpdateRoute.Rebuild(),
        InstallSource.Homebrew => new UpdateRoute.Command($"brew upgrade --cask {(prerelease ? "meltype@pre" : "meltype")}", null),
        InstallSource.Apt => new UpdateRoute.Command("sudo apt update && sudo apt upgrade", FromFile),
        InstallSource.Dnf => new UpdateRoute.Command("sudo dnf upgrade", FromFile),
        InstallSource.Pacman => new UpdateRoute.Command("sudo pacman -Syu", FromFile),
        InstallSource.Flatpak => new UpdateRoute.Command("flatpak update", null),
        InstallSource.Nix => new UpdateRoute.Command("nix flake update meltype", "flake.nix のあるフォルダーで実行し、NixOS (home-manager) の設定を作り直してください。"),
        _ => throw new ArgumentOutOfRangeException(nameof(source), source, null),
    };
}

/// <summary>新しい版への更新の方法。</summary>
public abstract record UpdateRoute
{
    private UpdateRoute() { }

    /// <summary>Meltype が新しい版をダウンロードして入れ替える。</summary>
    public sealed record Download : UpdateRoute;

    /// <summary>リリースのページから入れ直してもらう。</summary>
    public sealed record ReleasePage : UpdateRoute;

    /// <summary>ソースを更新してビルドし直してもらう (リリースは確認しない)。</summary>
    public sealed record Rebuild : UpdateRoute;

    /// <summary>更新のコマンド (コピーして端末で実行してもらう) と、その後にすること。</summary>
    public sealed record Command(string Text, string? After) : UpdateRoute;
}
