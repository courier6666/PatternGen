{{#each usings}}using {{this}};
{{/each}}
{{#if namespace}}
{{#if usings}}

{{/if}}namespace {{namespace}};
{{/if}}

public class {{this}} : {{roles.creator}}
{
    public override {{roles.product}} {{options.factoryMethod}}()
    {
        throw new System.NotImplementedException();
    }
}
