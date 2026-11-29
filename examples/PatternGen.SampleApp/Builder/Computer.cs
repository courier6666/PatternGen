namespace PatternGen.SampleApp;

public class Computer
{
    public string Cpu { get; internal set; } = "unknown CPU";

    public int RamGb { get; internal set; }

    public int StorageGb { get; internal set; }

    public override string ToString() => $"{Cpu}, {RamGb} GB RAM, {StorageGb} GB SSD";
}
