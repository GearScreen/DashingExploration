using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(NoiseMapDraw))]
public class NoiseMapEditor : Editor
{
    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();

        GUILayout.BeginHorizontal();
        
        if (GUILayout.Button("Draw Map"))
        {
            //Debug.Log("Draw map");

            NoiseMapDraw noiseMap = (NoiseMapDraw) target;

            noiseMap.noiseMap.GenerateNoiseMap();
            NoiseMapDraw.DrawNoiseMap(noiseMap.mapDraw, noiseMap.noiseMap, noiseMap.startColor, noiseMap.endColor);
        }
        
        if (GUILayout.Button("Populate TileMap"))
        {
            //Debug.Log("Populate TileMap");

            NoiseMapDraw noiseMap = (NoiseMapDraw) target;

            noiseMap.noiseMap.GenerateNoiseMap();
            noiseMap.PopulateTileMapFlat();
        }
        
        GUILayout.EndHorizontal();
        
        GUILayout.BeginHorizontal();
        
        if (GUILayout.Button("Frame Chunk"))
        {
            //Debug.Log("Populate TileMap");

            var noiseMap = (NoiseMapDraw) target;
            noiseMap.FrameChunk();
        }
        
        GUILayout.EndHorizontal();
    }
}
