using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ReferenceHolder : MonoBehaviour
{
    public RefHolder refHolder;
    
    public List<Pair<string, List<Component>>> groupRef = new List<Pair<string, List<Component>>>();
    
    public T GetRef<T>(string refName) where T : Component
    {
        return refHolder.GetRef<T>(refName);
    }

    public GameObject GetGameObject(string goName)
    {
        return refHolder.GetGameObject(goName);
    }

    public List<T> GetGroup<T>(string groupName)
    {
        return Gears.CastListElements<T, Component>(groupRef.Find(p => p.value1 == groupName).value2);
    }
}

[Serializable]
public class RefHolder
{
    public List<Pair<string, Component>> references = new List<Pair<string, Component>>(); //Name, Ref

    public List<GameObject> goRef = new List<GameObject>();

    public T GetRef<T>(string refName) where T : Component
    {
        return (T) references.Find(p => p.value1 == refName).value2;
    }
    
    public GameObject GetGameObject(string goName)
    {
        return goRef.Find(p => p.name == goName);
    }
}
