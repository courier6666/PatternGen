using System;
using System.ComponentModel.Design;
using Microsoft.VisualStudio.Shell;
using PatternGen.Vsix.ToolWindows;
using Task = System.Threading.Tasks.Task;

namespace PatternGen.Vsix.Commands
{
    internal static class GenerateCommand
    {
        public static async Task InitializeAsync(AsyncPackage package)
        {
            await package.JoinableTaskFactory.SwitchToMainThreadAsync(package.DisposalToken);
            var service = await package.GetServiceAsync(typeof(IMenuCommandService)) as IMenuCommandService;
            if (service == null) return;

            var commandId = new CommandID(PackageGuids.PatternGenCmdSet, PackageIds.GenerateCommandId);
            var command = new MenuCommand((s, e) => Execute(package), commandId);
            service.AddCommand(command);
        }

        private static void Execute(AsyncPackage package)
        {
            _ = package.JoinableTaskFactory.RunAsync(async () =>
            {
                await package.JoinableTaskFactory.SwitchToMainThreadAsync();
                var window = await package.ShowToolWindowAsync(
                    typeof(PatternGenWindow),
                    0,
                    create: true,
                    cancellationToken: package.DisposalToken);
                if (window?.Frame == null)
                    throw new NotSupportedException("Cannot create PatternGen tool window.");
            });
        }
    }
}
