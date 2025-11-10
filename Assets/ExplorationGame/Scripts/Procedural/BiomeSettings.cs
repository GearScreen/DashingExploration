using System.Collections;
using System.Collections.Generic;
using UnityEngine;
    
[CreateAssetMenu(fileName = "BiomeSettings", menuName = "ScriptableObjects/Biomes")]
public class BiomeSettings : ScriptableObject
{
    [Header("Contrast")] [Range(0, 1)] public float minContrast = 0f;
    [Range(0, 1)] public float maxContrast = 1f;

    public float noiseScale = 0.5f;
    public float offsetX;
    public float offsetY;
}
