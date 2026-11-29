namespace PatternGen.Vsix.Services
{
    internal sealed class WriteResult
    {
        public WriteResult(int written, int skippedScaffolds)
        {
            Written = written;
            SkippedScaffolds = skippedScaffolds;
        }

        public int Written { get; }

        public int SkippedScaffolds { get; }
    }
}
