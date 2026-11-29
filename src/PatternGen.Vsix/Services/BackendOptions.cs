using System.ComponentModel;
using Microsoft.VisualStudio.Shell;

namespace PatternGen.Vsix.Services
{
    public sealed class BackendOptions : DialogPage
    {
        [Category("PatternGen")]
        [DisplayName("Backend base URL")]
        [Description("Base URL of the PatternGen HTTP API. The API's default launch profile listens on http://127.0.0.1:5020.")]
        public string BaseUrl { get; set; } = "http://127.0.0.1:5020";

        [Category("PatternGen")]
        [DisplayName("Request timeout (seconds)")]
        [Description("How long to wait for the backend to respond.")]
        public int TimeoutSeconds { get; set; } = 60;

        [Category("PatternGen")]
        [DisplayName("Generated files folder")]
        [Description("Project folder for regenerated files (overwritten on every generation), as <folder>/<Pattern>/<file>. Scaffolds go to <Pattern>/<file> and are never overwritten.")]
        public string GeneratedFolder { get; set; } = "Generated";
    }
}
