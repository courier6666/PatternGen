namespace PatternGen.SampleApp;

public partial class Customer
{
    public string DisplayName()
    {
        return $"{Name} <{Email}>";
    }
}
