using System;
using System.IO;

namespace PatternGen.SampleApp;

public sealed class Screw : IBomPart
{
    private readonly string _size;
    private readonly decimal _unitCost;
    private readonly int _quantity;
    private readonly TextWriter _output;

    public Screw(string size, decimal unitCost, int quantity, TextWriter output)
    {
        _size = size;
        _unitCost = unitCost;
        _quantity = quantity;
        _output = output;
    }

    public void PrintCost()
        => _output.WriteLine(FormattableString.Invariant($"{_size} screw x {_quantity} = {_unitCost * _quantity:0.00}"));
}
