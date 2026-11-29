namespace PatternGen.SampleApp;

public sealed class WalletProcessorCreator : PaymentProcessorCreator
{
    public override IPaymentProcessor Create() => new WalletProcessor();
}
