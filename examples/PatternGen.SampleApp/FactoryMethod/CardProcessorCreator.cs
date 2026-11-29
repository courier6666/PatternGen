namespace PatternGen.SampleApp;

public sealed class CardProcessorCreator : PaymentProcessorCreator
{
    public override IPaymentProcessor Create() => new CardProcessor();
}
