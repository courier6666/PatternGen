using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using EnvDTE;
using EnvDTE80;
using Microsoft.VisualStudio.Shell;
using PatternGen.Contracts;
using Task = System.Threading.Tasks.Task;

namespace PatternGen.Vsix.Services
{
    /// <summary>
    /// Writes verified files into the active project:
    /// regenerated files to &lt;generatedFolder&gt;/&lt;Pattern&gt;/ (always overwritten),
    /// scaffolds to &lt;Pattern&gt;/ only when no file of that name exists in the project yet (never overwritten).
    /// </summary>
    internal sealed class ProjectFileWriter
    {
        private readonly IAsyncServiceProvider _services;

        public ProjectFileWriter(IAsyncServiceProvider services)
        {
            _services = services;
        }

        public async Task<WriteResult> WriteAsync(IReadOnlyList<GeneratedFile> files, string generatedFolder)
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

            var dte = (DTE2)await _services.GetServiceAsync(typeof(DTE));
            if (dte?.Solution == null) return new WriteResult(0, 0);

            var active = ProjectContextCollector.ActiveProject(dte);
            var projectDir = active == null ? null : Path.GetDirectoryName(active.FullName);
            if (string.IsNullOrEmpty(projectDir)) return new WriteResult(0, 0);

            var existingNames = new HashSet<string>(
                Directory.EnumerateFiles(projectDir, "*.cs", SearchOption.AllDirectories).Select(Path.GetFileName),
                System.StringComparer.OrdinalIgnoreCase);

            int written = 0, skipped = 0;
            foreach (var file in files)
            {
                var pattern = string.IsNullOrEmpty(file.Pattern) ? string.Empty : file.Pattern;
                var folder = file.Scaffold ? pattern : Path.Combine(generatedFolder ?? string.Empty, pattern);
                var absolute = Path.Combine(projectDir, folder, file.RelativePath.Replace('/', Path.DirectorySeparatorChar));

                if (file.Scaffold && (File.Exists(absolute) || existingNames.Contains(Path.GetFileName(absolute))))
                {
                    skipped++;
                    continue;
                }

                var directory = Path.GetDirectoryName(absolute);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                    Directory.CreateDirectory(directory);

                File.WriteAllText(absolute, file.Content);
                try { active.ProjectItems.AddFromFile(absolute); }
                catch { /* already included, ignore */ }
                written++;
            }

            try { active.Save(); } catch { /* non-fatal */ }
            return new WriteResult(written, skipped);
        }
    }
}
