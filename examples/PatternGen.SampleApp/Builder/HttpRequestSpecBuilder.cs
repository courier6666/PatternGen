namespace PatternGen.SampleApp;

public partial class HttpRequestSpecBuilder
{
    public HttpRequestSpecBuilder Get(string url) => WithMethod("GET", url);

    public HttpRequestSpecBuilder Post(string url) => WithMethod("POST", url);

    public HttpRequestSpecBuilder WithHeader(string name, string value)
    {
        _product.Headers[name] = value;
        return this;
    }

    private HttpRequestSpecBuilder WithMethod(string method, string url)
    {
        _product.Method = method;
        _product.Url = url;
        return this;
    }
}
