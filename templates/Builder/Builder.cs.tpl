{{#each usings}}using {{this}};
{{/each}}
{{#if namespace}}
{{#if usings}}

{{/if}}namespace {{namespace}};
{{/if}}

public partial class {{roles.builder}}
{
    private {{roles.product}} _product = new();
{{#if options.generateWithMethods}}
{{#each roleEntities.product.properties}}

    public {{roles.builder}} With{{pascal this.name}}({{this.type}} value)
    {
        _product.{{this.name}} = value;
        return this;
    }
{{/each}}
{{/if}}

    public {{roles.product}} {{options.buildMethod}}()
    {
        var product = _product;
        _product = new();
        return product;
    }
}
