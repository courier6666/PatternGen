{{#each usings}}using {{this}};
{{/each}}
{{#if namespace}}
{{#if usings}}

{{/if}}namespace {{namespace}};
{{/if}}

public partial class {{entity.name}}
{
{{#each entity.methods}}
{{#unless this.isDeclarationOnly}}
    {{#each this.modifiers}}{{this}} {{/each}}{{this.returnType}} {{this.name}}({{#each this.params}}{{this.type}} {{this.name}}{{#unless @last}}, {{/unless}}{{/each}})
    {
        throw new System.NotImplementedException();
    }
{{/unless}}
{{/each}}
}
