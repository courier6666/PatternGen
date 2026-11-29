namespace PatternGen.SampleApp;

public partial class Department
{
    // _children is declared in the generated half of this class.
    public int DirectUnits => _children.Count;
}
