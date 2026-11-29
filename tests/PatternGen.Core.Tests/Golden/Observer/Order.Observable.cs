using System;
using System.Collections.Generic;

public partial class Order
{
    private readonly List<IObserver> _observers = new();
    public void Subscribe(IObserver o) => _observers.Add(o);
    public void Unsubscribe(IObserver o) => _observers.Remove(o);
    public void Notify()
    {
        foreach (var o in _observers) o.Update(this);
    }
}
