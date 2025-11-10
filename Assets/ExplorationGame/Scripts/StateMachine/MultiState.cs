using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class MultiState : State
{
    public Dictionary<string, State> currentStates;
    public Dictionary<string, State> currentFixedStates;

    public Dictionary<string, State> allState = new Dictionary<string, State>();

    public override void Tick()
    {
        foreach (var state in currentStates)
            state.Value?.Tick();
    }
    
    public override void FixedTick()
    {
        foreach (var state in currentFixedStates)
            state.Value?.Tick();
    }

    public override void OnEnter()
    {
        foreach (var state in allState)
            state.Value?.OnEnter();
    }

    public override void OnExit()
    {
        foreach (var state in allState)
            state.Value?.OnExit();
    }

    public void AddState(string key, State state)
    {
        state?.OnEnter();
        currentStates.Add(key, state);
    }

    public State RemoveState(string key)
    {
        var removedState = currentStates[key];
        currentStates[key]?.OnExit();
        currentStates.Remove(key);
        return removedState;
    }

    public static MultiState GetMultiStateFrom(StateMachine stateMachine)
    {
        if (stateMachine.currentState is MultiState state)
            return state;
       
        return null;
    }

    public MultiState(Dictionary<string, State> currentStates = null, Dictionary<string, State> currentFixedStates = null)
    {
        this.currentStates = currentStates ?? new Dictionary<string, State>();
        this.currentFixedStates = currentFixedStates ?? new Dictionary<string, State>();
        
        allState.AddRange(currentStates);
        allState.AddRange(currentFixedStates);
    }
}
