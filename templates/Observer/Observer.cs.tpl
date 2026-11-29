{{#if namespace}}
namespace {{namespace}};

{{/if}}
public interface {{roles.observer}}
{
{{#if options.typedUpdate}}
    void Update({{roles.subject}} subject);
{{/if}}
{{#unless options.typedUpdate}}
    void Update(object subject);
{{/unless}}
}
