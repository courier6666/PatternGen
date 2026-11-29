using System;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.VisualStudio.Shell;
using PatternGen.Vsix.Commands;
using PatternGen.Vsix.Services;
using PatternGen.Vsix.ToolWindows;
using Task = System.Threading.Tasks.Task;

namespace PatternGen.Vsix
{
    [PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
    [InstalledProductRegistration("#110", "#112", "0.1.0")]
    [ProvideMenuResource("Menus.ctmenu", 1)]
    [ProvideToolWindow(typeof(PatternGenWindow))]
    [ProvideOptionPage(typeof(BackendOptions), "PatternGen", "Backend", 0, 0, true)]
    [Guid(PackageGuids.PatternGenPackageString)]
    public sealed class PatternGenPackage : AsyncPackage
    {
        protected override async Task InitializeAsync(
            CancellationToken cancellationToken,
            IProgress<ServiceProgressData> progress)
        {
            await JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
            await GenerateCommand.InitializeAsync(this);
        }
    }
}
