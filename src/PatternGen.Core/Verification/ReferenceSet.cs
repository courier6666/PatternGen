using Microsoft.CodeAnalysis;

namespace PatternGen.Core.Verification;

/// <summary>
/// Metadata references for one target framework. <see cref="IsExact"/> is false when the framework's reference
/// assemblies were not found and the backend's own runtime was used instead.
/// </summary>
public sealed record ReferenceSet(IReadOnlyList<MetadataReference> References, bool IsExact, string Description);
