using System;
using System.IO;

namespace PatternGen.SampleApp;

/// <summary>One runnable sample. <see cref="Name"/> matches the sample request file: samples/{Name}.request.json.</summary>
public sealed record Demo(string Name, Action<TextWriter> Run);
