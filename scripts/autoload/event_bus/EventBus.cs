using Godot;
using Godot.Collections;

namespace Jousting;

public partial class EventBus : Node
{
    private static readonly Dictionary<EventName, Array<Callable>> _events = [];

    public static EventBus Singleton { get; private set; } = null;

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

    public override void _ExitTree()
    {
        if (Singleton != this)
        {
            return;
        }
        
        Singleton = null;
    }
    #endregion

    #region Event api
    /// <summary>
    /// Connects a Callable to an event. The Callable will be called when the provided route is triggered.
    /// </summary>
    public static void Connect(EventName route, Callable callable)
    {
        // Add the given route if it doesn't exist
        if (!_events.TryGetValue(route, out Array<Callable> listeners))
        {
            listeners = [];
            _events[route] = listeners;
        }
        
        if (listeners.Contains(callable))
        {
            string methodName = callable.Delegate?.Method.Name ?? callable.Method?.ToString();
            GD.PushWarning($"'{methodName}' cannot subscribe to the event '{route}' because is has already subscribed");
            return;
        }

        listeners.Add(callable);
    }

    /// <summary>
    /// Disconnects a Callable from an event. The Callable will no longer be called when the provided route is triggered.
    /// </summary>
    public static void Disconnect(EventName route, Callable callable)
    {
        if (!_events.TryGetValue(route, out Array<Callable> listeners))
        {
            string methodName = callable.Delegate?.Method.Name ?? callable.Method?.ToString();
            GD.PushWarning($"'{methodName}' cannot unsubscribe from the event '{route}' because it does not exist");
            return;
        }

        listeners.Remove(callable);
        if (listeners.Count <= 0)
        {
            _events.Remove(route);
        }
    }

    /// <summary>
    /// Triggers an event, which calls each Callable connected to the provided route.
    /// </summary>
    public static void Trigger(EventName route, Variant? args = null)
    {
        if (!_events.TryGetValue(route, out Array<Callable> listeners))
        {
            GD.PushWarning($"Cannot trigger the event '{route}' because it does not exist");
            return;
        }

        for (int i = listeners.Count - 1; i >= 0; i--)
        {
            Callable callable = listeners[i];
            bool stale = callable.Delegate?.Target is GodotObject obj && !IsInstanceValid(obj);
            if (callable.Delegate == null)
            {
                stale = !IsInstanceValid(callable.Target);
            }

            if (!stale)
            {
                if (args == null)
                {
                    callable.Call();
                }
                else
                {
                    callable.Call((Variant)args);
                }
            }
            else
            {
                _events[route].RemoveAt(i);
            }
        }
    }
    #endregion
    
}