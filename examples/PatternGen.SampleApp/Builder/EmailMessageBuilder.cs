namespace PatternGen.SampleApp;

public partial class EmailMessageBuilder
{
    public EmailMessageBuilder SendTo(string address)
    {
        _product.To = address;
        return this;
    }

    public EmailMessageBuilder WithSubject(string subject)
    {
        _product.Subject = subject;
        return this;
    }

    public EmailMessageBuilder WithBody(string body)
    {
        _product.Body = body;
        return this;
    }
}
