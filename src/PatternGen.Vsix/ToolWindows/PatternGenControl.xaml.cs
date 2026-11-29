using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Microsoft.Win32;
using Newtonsoft.Json.Linq;
using PatternGen.Contracts;
using PatternGen.Vsix.Services;

namespace PatternGen.Vsix.ToolWindows
{
    public partial class PatternGenControl : UserControl
    {
        public PatternGenControl()
        {
            InitializeComponent();
        }

        /// <summary>Owning package, set by <see cref="PatternGenWindow"/> once the shell has created the window.</summary>
        internal PatternGenPackage Package { get; set; }

        private async Task<PatternGenPackage> GetPackageAsync()
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            if (Package != null) return Package;

            // Fallback: ask the shell for the (loaded) package instance. A package is not a global service,
            // so GetGlobalService(typeof(PatternGenPackage)) always returns null.
            if (await ServiceProvider.GetGlobalServiceAsync(typeof(SVsShell)) is IVsShell shell)
            {
                var guid = new Guid(PackageGuids.PatternGenPackageString);
                if (ErrorHandler.Succeeded(shell.LoadPackage(ref guid, out var loaded)))
                    Package = loaded as PatternGenPackage;
            }

            return Package ?? throw new InvalidOperationException("PatternGen package is not loaded.");
        }

        private void OnLoad(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "JSON model (*.json)|*.json|All files (*.*)|*.*",
                Title = "Load PatternGen model"
            };
            if (dialog.ShowDialog() == true)
            {
                ModelEditor.Text = File.ReadAllText(dialog.FileName);
                SetStatus($"Loaded {Path.GetFileName(dialog.FileName)}");
            }
        }

        private void OnGenerate(object sender, RoutedEventArgs e)
        {
            SetStatus("Generating…");
            WriteButton.IsEnabled = false;

            _ = ThreadHelper.JoinableTaskFactory.RunAsync(async () =>
            {
                try
                {
                    var response = await GenerateAsync();
                    await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
                    RenderResponse(response);
                }
                catch (Exception ex)
                {
                    await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
                    SetStatus($"Error: {ex.Message}");
                    MessageBox.Show(ex.Message, "PatternGen", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            });
        }

        private async Task<GenerateResponse> GenerateAsync()
        {
            if (string.IsNullOrWhiteSpace(ModelEditor.Text))
                throw new InvalidOperationException("Enter or load a JSON model first.");

            var package = await GetPackageAsync();
            var options = (BackendOptions)package.GetDialogPage(typeof(BackendOptions));

            var collector = new ProjectContextCollector((IAsyncServiceProvider)package);
            var projectContext = await collector.CollectAsync();

            var model = JToken.Parse(ModelEditor.Text);
            var request = new GenerateRequest
            {
                Model = model,
                ProjectContext = projectContext
            };

            using var client = new BackendClient(options.BaseUrl, TimeSpan.FromSeconds(options.TimeoutSeconds));
            return await client.GenerateAsync(request, CancellationToken.None);
        }

        private void RenderResponse(GenerateResponse response)
        {
            FilesList.ItemsSource = response.Files;
            DiagnosticsList.ItemsSource = response.Diagnostics;

            if (response.Success)
            {
                MainTabs.SelectedIndex = 1;
                WriteButton.IsEnabled = response.Files.Count > 0;
                var scaffolds = response.Files.Count(f => f.Scaffold);
                SetStatus($"Generated {response.Files.Count - scaffolds} file(s) and {scaffolds} scaffold(s), {response.Diagnostics.Count} diagnostic(s).");
            }
            else
            {
                MainTabs.SelectedIndex = 2;
                WriteButton.IsEnabled = false;
                SetStatus($"Generation failed: {response.Diagnostics.Count} diagnostic(s).");
            }
        }

        private void OnWrite(object sender, RoutedEventArgs e)
        {
            if (!(FilesList.ItemsSource is System.Collections.Generic.IReadOnlyList<GeneratedFile> files) || files.Count == 0)
                return;

            SetStatus("Writing files…");
            _ = ThreadHelper.JoinableTaskFactory.RunAsync(async () =>
            {
                try
                {
                    var package = await GetPackageAsync();
                    var options = (BackendOptions)package.GetDialogPage(typeof(BackendOptions));
                    var writer = new ProjectFileWriter((IAsyncServiceProvider)package);
                    var result = await writer.WriteAsync(files, options.GeneratedFolder);
                    await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
                    SetStatus(result.SkippedScaffolds == 0
                        ? $"Wrote {result.Written} file(s) into the active project."
                        : $"Wrote {result.Written} file(s); kept {result.SkippedScaffolds} existing scaffold(s) unchanged.");
                }
                catch (Exception ex)
                {
                    await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
                    SetStatus($"Write failed: {ex.Message}");
                    MessageBox.Show(ex.Message, "PatternGen", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            });
        }

        private void OnFileSelected(object sender, SelectionChangedEventArgs e)
        {
            FilePreview.Text = FilesList.SelectedItem is GeneratedFile f ? f.Content : string.Empty;
        }

        private void SetStatus(string text) => StatusText.Text = text;
    }
}
