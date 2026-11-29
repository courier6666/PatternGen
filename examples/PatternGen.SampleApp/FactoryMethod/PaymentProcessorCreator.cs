using System;

namespace PatternGen.SampleApp;

public partial class PaymentProcessorCreator
{
    // The model omits options.factoryMethod, so the generated factory method uses the default name Create().
    public string Pay(decimal amount) => FormattableString.Invariant($"Paid {amount:0.00} via {Create()}");
}
