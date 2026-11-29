{{#each usings}}using {{this}};
{{/each}}
{{#if namespace}}
{{#if usings}}

{{/if}}namespace {{namespace}};
{{/if}}

public abstract partial class {{roles.creator}}
{
    public abstract {{roles.product}} {{options.factoryMethod}}();
}
