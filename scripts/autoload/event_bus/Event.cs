using Godot;
using Godot.Collections;

namespace Jousting;

public partial class Event : Node
{
    public static Event Singleton { get; private set; } = null;

    private static readonly Dictionary<Route, Array<Callable>> _events = [];

    #region External
    /// <summary>
    /// Send an event payload to all Callables subscribed to the provided route.
    /// </summary>
    public static void Trigger(Route route, Variant? payload = null)
    {
        if (!_events.TryGetValue(route, out Array<Callable> listeners))
        {
            GD.PushWarning($"Cannot trigger the event '{route}' because it does not exist");
            return;
        }

        for (int i = listeners.Count - 1; i >= 0; i--)
        {
            Callable listener = listeners[i];
            bool stale = listener.Delegate?.Target is GodotObject obj && !IsInstanceValid(obj);
            if (listener.Delegate == null)
            {
                stale = !IsInstanceValid(listener.Target);
            }

            if (!stale)
            {
                if (payload == null)
                {
                    listener.Call();
                }
                else
                {
                    listener.Call((Variant)payload);
                }
            }
            else
            {
                _events[route].RemoveAt(i);
            }
        }
    }

    /// <summary>
    /// Subscribes a Callable to the provided route.
    /// </summary>
    public static void Listen(Route route, Callable callable)
    {
        // Add the given route if it doesn't exist
        if (!_events.TryGetValue(route, out Array<Callable> subscribers))
        {
            subscribers = [];
            _events[route] = subscribers;
        }
        
        if (subscribers.Contains(callable))
        {
            string methodName = callable.Delegate?.Method.Name ?? callable.Method?.ToString();
            GD.PushWarning($"'{methodName}' cannot subscribe to the event '{route}' because is has already subscribed");
            return;
        }

        subscribers.Add(callable);
    }

    /// <summary>
    /// Unsubscribes a Callable from the provided route.
    /// </summary>
    public static void Forget(Route route, Callable callable)
    {
        if (!_events.TryGetValue(route, out Array<Callable> subscribers))
        {
            string methodName = callable.Delegate?.Method.Name ?? callable.Method?.ToString();
            GD.PushWarning($"'{methodName}' cannot unsubscribe from the event '{route}' because it does not exist");
            return;
        }

        subscribers.Remove(callable);
        if (subscribers.Count <= 0)
        {
            _events.Remove(route);
        }
    }
    #endregion

    #region Lifecycle
    public override void _EnterTree()
    {
        if (Singleton != null)
        {
            QueueFree();
            return;
        }

        Singleton = this;
        ProcessMode = ProcessModeEnum.Always;
    }

    public override void _Ready()
    {
        if (Singleton != this)
        {
            return;
        }
        
    }

    public override void _ExitTree()
    {
        if (Singleton != this)
        {
            return;
        }
        
        Singleton = null;
    }
    #endregion
    
}