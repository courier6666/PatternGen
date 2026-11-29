using System;

namespace PatternGen.Vsix
{
    internal static class PackageGuids
    {
        public const string PatternGenPackageString = "F7E6D5C4-B3A2-4B1A-9F8E-D2C1B0A98765";
        public static readonly Guid PatternGenPackage = new Guid(PatternGenPackageString);

        public const string PatternGenCmdSetString = "A1B2C3D4-E5F6-4A1B-9C2D-E3F4A5B6C7D8";
        public static readonly Guid PatternGenCmdSet = new Guid(PatternGenCmdSetString);

        public const string PatternGenWindowString = "B2C3D4E5-F6A7-4B2C-A3D4-E5F6A7B8C9D0";
        public static readonly Guid PatternGenWindow = new Guid(PatternGenWindowString);
    }

    internal static class PackageIds
    {
        public const int PatternGenMenuGroup = 0x1020;
        public const int GenerateCommandId = 0x0100;
    }
}
