{{#each usings}}using {{this}};
{{/each}}
{{#if namespace}}
{{#if usings}}

{{/if}}namespace {{namespace}};
{{/if}}

public partial class {{roles.subject}}
{
    private readonly {{options.collectionType}}<{{roles.observer}}> _observers = new();
{{#if constraints.mustHaveSubscribe}}
    public void Subscribe({{roles.observer}} o) => _observers.Add(o);
{{/if}}
{{#if constraints.mustHaveUnsubscribe}}
    public void Unsubscribe({{roles.observer}} o) => _observers.Remove(o);
{{/if}}
    public void {{options.notifyMethod}}()
    {
        foreach (var o in _observers) o.Update(this);
    }
}
