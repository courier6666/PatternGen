{{#each usings}}using {{this}};
{{/each}}
{{#if namespace}}
{{#if usings}}

{{/if}}namespace {{namespace}};
{{/if}}

public interface {{roles.product}}
{
{{#each roleEntities.product.properties}}
    {{this.type}} {{this.name}} { get; }
{{/each}}
{{#each roleEntities.product.methods}}
    {{this.returnType}} {{this.name}}({{#each this.params}}{{this.type}} {{this.name}}{{#unless @last}}, {{/unless}}{{/each}});
{{/each}}
}
