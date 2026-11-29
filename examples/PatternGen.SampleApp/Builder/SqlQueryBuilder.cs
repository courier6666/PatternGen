namespace PatternGen.SampleApp;

public partial class SqlQueryBuilder
{
    public SqlQueryBuilder From(string table)
    {
        _product.Table = table;
        return this;
    }

    public SqlQueryBuilder Select(params string[] columns)
    {
        _product.Columns.AddRange(columns);
        return this;
    }

    public SqlQueryBuilder Filter(string condition)
    {
        _product.Where = condition;
        return this;
    }
}
