using System.IO;

namespace PatternGen.SampleApp;

public sealed class Employee : IOrgUnit
{
    private readonly string _name;
    private readonly string _role;
    private readonly TextWriter _output;

    public Employee(string name, string role, TextWriter output)
    {
        _name = name;
        _role = role;
        _output = output;
    }

    public void ShowStructure() => _output.WriteLine($"{_name}, {_role}");
}
