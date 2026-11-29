namespace PatternGen.SampleApp;

public partial class ComputerBuilder
{
    public ComputerBuilder WithCpu(string cpu)
    {
        _product.Cpu = cpu;
        return this;
    }

    public ComputerBuilder WithRam(int gigabytes)
    {
        _product.RamGb = gigabytes;
        return this;
    }

    public ComputerBuilder WithStorage(int gigabytes)
    {
        _product.StorageGb = gigabytes;
        return this;
    }
}
