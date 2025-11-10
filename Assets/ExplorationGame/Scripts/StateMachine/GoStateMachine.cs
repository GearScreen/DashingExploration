using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GoStateMachine : MonoBehaviour
{
    public StateMachine stateMachine = new StateMachine();
    
    void Start()
    {
        
    }
    
    void Update()
    {
        stateMachine.Tick();
    }
}
