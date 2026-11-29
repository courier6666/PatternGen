{{#each usings}}using {{this}};
{{/each}}
{{#if namespace}}
{{#if usings}}

{{/if}}namespace {{namespace}};
{{/if}}

{{#each entity.attributes}}
[{{this.type}}{{#if this.arguments}}({{#each this.arguments}}{{#if this.name}}{{this.name}} = {{/if}}{{literal this.value}}{{#unless @last}}, {{/unless}}{{/each}}){{/if}}]
{{/each}}
public {{#if entity.isAbstract}}abstract {{/if}}partial {{entity.keyword}} {{entity.name}}{{#if entity.baseTypes}} : {{#each entity.baseTypes}}{{this}}{{#unless @last}}, {{/unless}}{{/each}}{{/if}}
{
{{#each entity.properties}}
    {{#each this.modifiers}}{{this}} {{/each}}{{this.type}} {{this.name}} { {{options.accessors}} }
{{/each}}
{{#each entity.methods}}
{{#if this.isDeclarationOnly}}
    {{#each this.modifiers}}{{this}} {{/each}}{{this.returnType}} {{this.name}}({{#each this.params}}{{this.type}} {{this.name}}{{#unless @last}}, {{/unless}}{{/each}});
{{/if}}
{{/each}}
}
