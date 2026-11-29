using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using EnvDTE;
using EnvDTE80;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using PatternGen.Contracts;
using Task = System.Threading.Tasks.Task;

namespace PatternGen.Vsix.Services
{
    /// <summary>
    /// Collects the active project's sources and the settings that change how it compiles (target framework,
    /// output type, nullable, language version, implicit usings, defines, shared frameworks, references),
    /// so the backend verifies generated code the way the project's build would.
    /// </summary>
    internal sealed class ProjectContextCollector
    {
        private readonly IAsyncServiceProvider _services;

        public ProjectContextCollector(IAsyncServiceProvider services)
        {
            _services = services;
        }

        public async Task<ProjectContext> CollectAsync()
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

            var dte = (DTE2)await _services.GetServiceAsync(typeof(DTE));
            if (dte?.Solution == null) return new ProjectContext();

            var active = ActiveProject(dte);
            if (active == null) return new ProjectContext();

            var projectDir = Path.GetDirectoryName(active.FullName) ?? string.Empty;
            var sources = new List<SourceFileDto>();
            CollectCsFiles(active.ProjectItems, projectDir, sources);

            var msbuild = await MsBuildPropertiesAsync(active);
            string Prop(string name) => msbuild.TryGetValue(name, out var v) && !string.IsNullOrWhiteSpace(v) ? v.Trim() : null;

            var frameworks = new List<string>();
            if (IsTrue(Prop("UsingMicrosoftNETSdkWeb"))) frameworks.Add("Microsoft.AspNetCore.App");
            if (IsTrue(Prop("UseWPF")) || IsTrue(Prop("UseWindowsForms"))) frameworks.Add("Microsoft.WindowsDesktop.App");

            return new ProjectContext
            {
                ProjectName = active.Name,
                RootNamespace = Prop("RootNamespace") ?? DteProperty(active, "RootNamespace") ?? active.Name,
                TargetFramework = Prop("TargetFramework") ?? DteProperty(active, "TargetFrameworkMoniker") ?? "net8.0",
                OutputType = Prop("OutputType") ?? "Library",
                Nullable = Prop("Nullable"),
                LangVersion = Prop("LangVersion"),
                ImplicitUsings = IsTrue(Prop("ImplicitUsings")) || string.Equals(Prop("ImplicitUsings"), "enable", StringComparison.OrdinalIgnoreCase),
                PreprocessorSymbols = (Prop("DefineConstants") ?? string.Empty)
                    .Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => s.Trim())
                    .Where(s => s.Length > 0)
                    .ToArray(),
                FrameworkReferences = frameworks,
                References = CollectReferences(active),
                SourceFiles = sources
            };
        }

        internal static Project ActiveProject(DTE2 dte)
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            if (dte.ActiveSolutionProjects is object[] selected && selected.Length > 0 && selected[0] is Project p)
                return p;
            foreach (Project project in dte.Solution.Projects)
                return project;
            return null;
        }

        /// <summary>Evaluated MSBuild properties of the active configuration, through IVsBuildPropertyStorage.</summary>
        private async Task<Dictionary<string, string>> MsBuildPropertiesAsync(Project project)
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var solution = await _services.GetServiceAsync(typeof(SVsSolution)) as IVsSolution;
            if (solution == null || ErrorHandler.Failed(solution.GetProjectOfUniqueName(project.UniqueName, out var hierarchy)))
                return result;
            if (!(hierarchy is IVsBuildPropertyStorage storage))
                return result;

            var configuration = ActiveConfigurationName(project);
            foreach (var name in new[]
            {
                "RootNamespace", "TargetFramework", "OutputType", "Nullable", "LangVersion", "ImplicitUsings",
                "DefineConstants", "UsingMicrosoftNETSdkWeb", "UseWPF", "UseWindowsForms"
            })
            {
                if (ErrorHandler.Succeeded(storage.GetPropertyValue(name, configuration, (uint)_PersistStorageType.PST_PROJECT_FILE, out var value)))
                    result[name] = value;
            }
            return result;
        }

        /// <summary>Resolved assembly references (including NuGet packages) of the project.</summary>
        private static IReadOnlyList<string> CollectReferences(Project project)
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            var paths = new List<string>();
            try
            {
                if (project.Object is VSLangProj.VSProject vsProject)
                {
                    foreach (VSLangProj.Reference reference in vsProject.References)
                    {
                        var path = reference.Path;
                        if (!string.IsNullOrEmpty(path) && File.Exists(path))
                            paths.Add(path);
                    }
                }
            }
            catch (Exception)
            {
                // References are optional context; without them the backend still verifies against the framework.
            }
            return paths;
        }

        private static void CollectCsFiles(ProjectItems items, string projectDir, List<SourceFileDto> sink)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            if (items == null) return;

            foreach (ProjectItem item in items)
            {
                for (short i = 1; i <= item.FileCount; i++)
                {
                    string path = null;
                    try { path = item.FileNames[i]; }
                    catch { /* folder items throw */ }

                    if (!string.IsNullOrEmpty(path)
                        && path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)
                        && File.Exists(path))
                    {
                        sink.Add(new SourceFileDto
                        {
                            Path = RelativeTo(projectDir, path),
                            Content = File.ReadAllText(path)
                        });
                    }
                }

                if (item.ProjectItems != null)
                    CollectCsFiles(item.ProjectItems, projectDir, sink);
            }
        }

        private static string RelativeTo(string projectDir, string path)
        {
            if (string.IsNullOrEmpty(projectDir)) return path;
            var root = projectDir.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            return path.StartsWith(root, StringComparison.OrdinalIgnoreCase)
                ? path.Substring(root.Length).Replace(Path.DirectorySeparatorChar, '/')
                : path;
        }

        private static bool IsTrue(string value) => string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);

        private static string DteProperty(Project project, string name)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            try { return project.Properties.Item(name).Value as string; }
            catch (Exception) { return null; }
        }

        private static string ActiveConfigurationName(Project project)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            try { return project.ConfigurationManager.ActiveConfiguration.ConfigurationName; }
            catch (Exception) { return null; }
        }
    }
}
