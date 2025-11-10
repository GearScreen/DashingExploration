using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StateMachine
{
    public State currentState;

    public void Tick() //Deletable
    {
        currentState?.Tick();
    }

    public void SetState(State state)
    {
        currentState?.OnExit();
        currentState = state;
        currentState?.OnEnter();
    }
}
