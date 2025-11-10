using UnityEngine;

[CreateAssetMenu(fileName = "PM01", menuName = "ScriptableObjects/AutoTransform/PosMovement", order = 2)]
public class PosMovement_AutoAction : ScriptableObject
{
    public float speed = 1;
    public Vector3 posDirection;
    public bool tpStartPos;
}
