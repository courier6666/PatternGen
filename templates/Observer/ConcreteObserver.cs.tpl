{{#if namespace}}
namespace {{namespace}};

{{/if}}
public class {{this}} : {{roles.observer}}
{
{{#if options.typedUpdate}}
    public void Update({{roles.subject}} subject)
{{/if}}
{{#unless options.typedUpdate}}
    public void Update(object subject)
{{/unless}}
    {
        // TODO: react to changes of {{roles.subject}}.
    }
}
