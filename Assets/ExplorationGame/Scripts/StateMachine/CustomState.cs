using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CustomState : State
{
    public Dictionary<string, object> properties = new Dictionary<string, object>();

    public Action tickAction;
    public Action onEnterAction;
    public Action onExitAction;
    
    public override void OnEnter()
    {
        onEnterAction?.Invoke();
    }
    
    public override void Tick()
    {
        tickAction?.Invoke();
    }

    public override void OnExit()
    {
        onExitAction?.Invoke();
    }

    public CustomState(Action tickAction, Action onEnterAction = null, Action onExitAction = null)
    {
        this.tickAction = tickAction;
        this.onEnterAction = onEnterAction;
        this.onExitAction = onExitAction;
    }
}
