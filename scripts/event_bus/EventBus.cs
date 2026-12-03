using Godot;
using Godot.Collections;

namespace Jousting;

public partial class EventBus : Node
{
    public static EventBus Singleton { get; private set; } = null;

    private static readonly Dictionary<string, Array<Callable>> _events = [];

    #region External
    /// <summary>
    /// Send an event payload to all Callables subscribed to the provided route.
    /// </summary>
    public static void Trigger(string route, Variant? payload = null)
    {
        if (!_events.TryGetValue(route, out Array<Callable> subscribers))
        {
            GD.PushWarning($"Cannot trigger the event '{route}' because it does not exist");
            return;
        }

        for (int i = subscribers.Count - 1; i < 0; i--)
        {
            if (IsInstanceValid(subscribers[i].Target))
            {
                if (payload == null) subscribers[i].Call();
                else subscribers[i].Call((Variant)payload);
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
    public static void Listen(string route, Callable callable)
    {
        // Add the given route if it doesn't exist
        if (!_events.TryGetValue(route, out Array<Callable> subscribers))
        {
            subscribers = [];
            _events[route] = subscribers;
        }
        
        if (subscribers.Contains(callable))
        {
            GD.PushWarning($"'{callable.Method}' cannot subscribe to the event '{route}' because is has already subscribed");
            return;
        }

        subscribers.Add(callable);
    }

    /// <summary>
    /// Unsubscribes a Callable from the provided route.
    /// </summary>
    public static void Forget(string route, Callable callable)
    {
        if (!_events.TryGetValue(route, out Array<Callable> subscribers))
        {
            GD.PushWarning($"'{callable.Method}' cannot unsubscribe from the event '{route}' because it does not exist");
            return;
        }

        subscribers.Remove(callable);
        if (subscribers.Count <= 0)
            _events.Remove(route);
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
            return;
        
    }

    public override void _ExitTree()
    {
        if (Singleton != this)
            return;
        
        Singleton = null;
    }
    #endregion
    
}