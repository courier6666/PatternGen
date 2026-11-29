{{#each usings}}using {{this}};
{{/each}}
{{#if namespace}}
{{#if usings}}

{{/if}}namespace {{namespace}};
{{/if}}

public partial class {{roles.composite}} : {{roles.component}}
{
    private readonly {{options.collectionType}}<{{roles.component}}> _children = new();

    public System.Collections.Generic.IEnumerable<{{roles.component}}> Children => _children;

    public void Add({{roles.component}} child) => _children.Add(child);
    public void Remove({{roles.component}} child) => _children.Remove(child);

    public void {{options.operationMethod}}()
    {
        foreach (var c in _children) c.{{options.operationMethod}}();
    }
}
