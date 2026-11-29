using System.Runtime.InteropServices;
using Microsoft.VisualStudio.Shell;

namespace PatternGen.Vsix.ToolWindows
{
    [Guid(PackageGuids.PatternGenWindowString)]
    public sealed class PatternGenWindow : ToolWindowPane
    {
        private readonly PatternGenControl _control;

        public PatternGenWindow() : base(null)
        {
            Caption = "PatternGen";
            _control = new PatternGenControl();
            Content = _control;
        }

        /// <summary>The owning package is assigned by the shell after construction; hand it to the control here.</summary>
        public override void OnToolWindowCreated()
        {
            base.OnToolWindowCreated();
            _control.Package = Package as PatternGenPackage;
        }
    }
}
