{{#each usings}}using {{this}};
{{/each}}
{{#if namespace}}
{{#if usings}}

{{/if}}namespace {{namespace}};
{{/if}}

public class {{this}} : {{roles.strategy}}
{
    public {{options.strategyReturnType}} {{options.strategyMethod}}({{#each options.parameters}}{{this.type}} {{this.name}}{{#unless @last}}, {{/unless}}{{/each}})
    {
        throw new System.NotImplementedException();
    }
}
