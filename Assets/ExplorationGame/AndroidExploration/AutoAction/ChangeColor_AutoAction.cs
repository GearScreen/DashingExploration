using UnityEngine;

[CreateAssetMenu(fileName = "CC01", menuName = "ScriptableObjects/AutoTransform/ChangeColor", order = 1)]
public class ChangeColor_AutoAction : ScriptableObject
{
    [Header("Settings")] 
    public bool affectChild;
    public bool stopChildBehaviour;
    public bool fade;

    [Header("Duration")] 
    public bool overlap;
    public float duration = 1;
    public float timeBetweenAction = 1;
    
    [Header("Color")]
    public bool getStartColor;
    public bool useSourceAlpha;
    public Color startColor;
    public Color endColor;
}

