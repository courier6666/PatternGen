{{#each usings}}using {{this}};
{{/each}}
{{#if namespace}}
{{#if usings}}

{{/if}}namespace {{namespace}};
{{/if}}

public interface {{roles.strategy}}
{
    {{options.strategyReturnType}} {{options.strategyMethod}}({{#each options.parameters}}{{this.type}} {{this.name}}{{#unless @last}}, {{/unless}}{{/each}});
}
