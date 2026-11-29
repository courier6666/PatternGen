namespace PatternGen.Api;

/// <summary>Resolves the <c>Templates:Path</c> setting to the template catalog directory.</summary>
public static class TemplatesPathResolver
{
    /// <summary>
    /// A rooted path is used as is. A relative path is tried against the content root first
    /// (e.g. <c>../../templates</c> in Development, pointing at the repository), then against the
    /// application base directory, where the build copies <c>templates/</c>. If neither exists, the
    /// content-root candidate is returned so the catalog's error names the configured location.
    /// </summary>
    public static string Resolve(string configured, string contentRootPath, string appBaseDirectory)
    {
        if (Path.IsPathRooted(configured))
            return configured;

        var fromContentRoot = Path.GetFullPath(Path.Combine(contentRootPath, configured));
        if (Directory.Exists(fromContentRoot))
            return fromContentRoot;

        var fromAppBase = Path.GetFullPath(Path.Combine(appBaseDirectory, configured));
        return Directory.Exists(fromAppBase) ? fromAppBase : fromContentRoot;
    }
}
