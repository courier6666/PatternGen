{{#each usings}}using {{this}};
{{/each}}
{{#if namespace}}
{{#if usings}}

{{/if}}namespace {{namespace}};
{{/if}}

public partial class {{roles.context}}
{
    private {{roles.strategy}} _{{camel options.strategyProperty}};
{{#if constraints.mustHaveSetter}}

    public void Set{{options.strategyProperty}}({{roles.strategy}} strategy) => _{{camel options.strategyProperty}} = strategy;
{{/if}}

{{#if options.isVoid}}
    public void Run{{options.strategyMethod}}({{#each options.parameters}}{{this.type}} {{this.name}}{{#unless @last}}, {{/unless}}{{/each}})
        => _{{camel options.strategyProperty}}?.{{options.strategyMethod}}({{#each options.parameters}}{{this.name}}{{#unless @last}}, {{/unless}}{{/each}});
{{/if}}
{{#unless options.isVoid}}
    public {{options.strategyReturnType}} Run{{options.strategyMethod}}({{#each options.parameters}}{{this.type}} {{this.name}}{{#unless @last}}, {{/unless}}{{/each}})
        => (_{{camel options.strategyProperty}} ?? throw new System.InvalidOperationException("No {{roles.strategy}} has been set."))
            .{{options.strategyMethod}}({{#each options.parameters}}{{this.name}}{{#unless @last}}, {{/unless}}{{/each}});
{{/unless}}
}
