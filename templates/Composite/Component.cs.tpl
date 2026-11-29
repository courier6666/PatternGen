{{#if namespace}}
namespace {{namespace}};

{{/if}}
public interface {{roles.component}}
{
    void {{options.operationMethod}}();
}
