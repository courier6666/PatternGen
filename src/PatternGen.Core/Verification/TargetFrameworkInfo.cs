using System.Text.RegularExpressions;

namespace PatternGen.Core.Verification;

/// <summary>A parsed target framework: family (NETCoreApp, NETFramework, NETStandard) and version.</summary>
public sealed record TargetFrameworkInfo(string Family, Version Version)
{
    public const string NetCoreApp = ".NETCoreApp";
    public const string NetFramework = ".NETFramework";
    public const string NetStandard = ".NETStandard";

    private static readonly Regex Moniker = new(@"^(?<family>\.NET\w+),Version=v(?<version>[\d.]+)", RegexOptions.IgnoreCase);
    private static readonly Regex ShortName = new(@"^(?<prefix>netcoreapp|netstandard|net)(?<version>[\d.]+)(-.*)?$", RegexOptions.IgnoreCase);

    /// <summary>Short folder name used by reference packs: net8.0, netstandard2.1, v4.7.2.</summary>
    public string Folder => Family switch
    {
        NetFramework => $"v{Version.ToString(Version.Build >= 0 ? 3 : 2)}",
        NetStandard => $"netstandard{Version.Major}.{Version.Minor}",
        _ => Version.Major >= 5 ? $"net{Version.Major}.{Version.Minor}" : $"netcoreapp{Version.Major}.{Version.Minor}"
    };

    public static TargetFrameworkInfo? Parse(string? tfm)
    {
        if (string.IsNullOrWhiteSpace(tfm)) return null;
        tfm = tfm.Trim();

        var moniker = Moniker.Match(tfm);
        if (moniker.Success && Version.TryParse(PadVersion(moniker.Groups["version"].Value), out var mv))
        {
            var family = moniker.Groups["family"].Value;
            if (family.Equals(NetCoreApp, StringComparison.OrdinalIgnoreCase)) return new(NetCoreApp, mv);
            if (family.Equals(NetFramework, StringComparison.OrdinalIgnoreCase)) return new(NetFramework, mv);
            if (family.Equals(NetStandard, StringComparison.OrdinalIgnoreCase)) return new(NetStandard, mv);
            return null;
        }

        var shortName = ShortName.Match(tfm);
        if (!shortName.Success) return null;
        var prefix = shortName.Groups["prefix"].Value.ToLowerInvariant();
        var digits = shortName.Groups["version"].Value;

        if (prefix == "netstandard" || prefix == "netcoreapp")
            return Version.TryParse(PadVersion(digits), out var v)
                ? new(prefix == "netstandard" ? NetStandard : NetCoreApp, v)
                : null;

        // "net8.0" is .NET (Core); "net472" / "net48" is .NET Framework.
        if (digits.Contains('.'))
            return Version.TryParse(PadVersion(digits), out var core) && core.Major >= 5 ? new(NetCoreApp, core) : null;
        var parts = digits.Select(c => c.ToString()).ToArray();
        return Version.TryParse(PadVersion(string.Join(".", parts)), out var fx) ? new(NetFramework, fx) : null;
    }

    private static string PadVersion(string v) => v.Contains('.') ? v : v + ".0";
}
