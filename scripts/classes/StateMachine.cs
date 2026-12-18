using Godot;
using System;
using System.Collections.Generic;

/// <summary>
/// Generic state machine used by other scripts. States are declared as a collection of enums and functions.
/// A state's associated functions are called whenever the state is active.
/// </summary>
public sealed class StateMachine<State> where State : notnull
{
    private readonly record struct Handlers(Action<float> Process, Action Enter, Action Exit);

    private readonly Dictionary<State, Handlers> _states = [];

    private bool _hasActive;
    private Handlers _active; // Cached so [Process()] never touches the state dictionary

    private bool _busy;
    private bool _hasPending;
    private State _pending;

    public State CurrentState { get; private set; } = default;
    
    /// <summary>
    /// Call during initialization to add a state and assign function delegates that are handled
    /// and called by the state machine when the state becomes active.
    /// </summary>
    public void AddState(State state, Action<float> process, Action enter = null, Action exit = null)
    {
        _states[state] = new Handlers(process, enter, exit);
    }

    /// <summary>
    /// Set the initial state for this state machine to process. Should only be called once after
    /// all states have been registered with [AddState()] during initialization.
    /// </summary>
    public void SetInitialState(State state)
    {
        if (!_states.ContainsKey(state))
        {
            GD.PushError($"No state with name {state}");
            return;
        }

        if (_hasActive)
        {
            GD.PushWarning("Initial state has already been set");
            return;
        }
        
        Transition(state);
    }

    /// <summary>
    /// Change the current state of the state machine. If the state machine is busy, changed state
    /// is queued and applied at the start of the next [Process()] call.
    /// </summary>
    public void ChangeState(State state)
    {
        if (!_states.ContainsKey(state))
        {
            GD.PushError($"No state with name {state}");
            return;
        }

        if (_hasActive && EqualityComparer<State>.Default.Equals(CurrentState, state))
        {
            GD.PushWarning($"Tried changing to the currently active state");
            return;
        }

        if (_busy)
        {
            _pending = state;
            _hasPending = true;
            return;
        }

        _hasPending = false;

        Transition(state);
    }

    /// <summary>
    /// Process the state machine and run the code assigned to [CurrentState]. This function should
    /// be called every frame.
    /// </summary>
    public void Process(float delta)
    {
        if (_hasPending)
        {
            State next = _pending;
            _hasPending = false;
            Transition(next);
        }

        if (!_hasActive) return;

        _busy = true;

        try
        {
            _active.Process?.Invoke(delta);
        }
        finally
        {
            _busy = false;
        }
    }

    private void Transition(State next)
    {
        _busy = true;

        try
        {
            if (_hasActive)
                _active.Exit?.Invoke();
            
            _active = _states[next];
            _hasActive = true;
            CurrentState = next;

            _active.Enter?.Invoke();
        }
        finally
        {
            _busy = false;
        }
    }
}
