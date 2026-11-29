{{#if namespace}}
namespace {{namespace}};

{{/if}}
public class {{roles.leaf}} : {{roles.component}}
{
    public void {{options.operationMethod}}()
    {
        // TODO: what a single {{roles.leaf}} does.
    }
}
