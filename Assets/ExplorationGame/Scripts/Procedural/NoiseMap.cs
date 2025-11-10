using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

[Serializable]
public class NoiseMap 
{
    [Header("Settings")]
    public int mapHeight = 32;
    public int mapWidth = 32;

    public float originX;
    public float originY;

    public BiomeSettings biomeSettings;
    
    public float[,] mapNoise;

    void Start()
    {
        
    }
    
    void Update()
    {
        
    }
    
    public void GenerateNoiseMap()
    {
        mapNoise = new float[mapWidth, mapHeight];
        
        ForEachValue((x, y, noise) =>
        {
            var sampleX = originX + x / (mapWidth * biomeSettings.noiseScale);
            var sampleY = originY + y / (mapHeight * biomeSettings.noiseScale);
            var noiseValue = Mathf.PerlinNoise(sampleX, sampleY);

            noiseValue = Mathf.Clamp(noiseValue, biomeSettings.minContrast, biomeSettings.maxContrast);
            noiseValue = Mathf.InverseLerp(biomeSettings.minContrast, biomeSettings.maxContrast, noiseValue);
            mapNoise[x, y] = noiseValue;
        });
    }

    public void GenerateRandomMap(float seedRange)
    {
        originX = Random.Range(-seedRange, seedRange);
        originY = Random.Range(-seedRange, seedRange);
        GenerateNoiseMap();
    }

    public void Crackle(List<Pair<float, float>> crackleRanges, int power = 1)
    {
        List<Vector2Int> modifiedNoise = new List<Vector2Int>();

        List<float> biomeValues = crackleRanges.Select(range => Mathf.Lerp(range.value1, range.value2, .5f)).ToList();
        biomeValues.Add(1f);
         
        ForEachValue((x, y, noise) =>
        {
            if (modifiedNoise.Contains(new Vector2Int(x, y)))
                return;

            for (int i = 0; i < crackleRanges.Count; i++)
            {
                if (!(crackleRanges[i].value1 <= noise) || !(noise <= crackleRanges[i].value2) ||
                    x + power >= mapWidth - power || x - power < 0 || y + power >= mapHeight - power || y - power < 0) 
                    continue;

                var coord = new Vector2Int(x, y);
                
                for (int j = 0; j < 2; j++)
                {
                    for (int k = 0; k < 2; k++)
                    {
                        var v = new Vector2Int(x, y);
                        v += j == 0 ? new Vector2Int(Gears.Minimize(k, 0, -1), 0) :
                            new Vector2Int(0, Gears.Minimize(k, 0, -1));

                        //Debug.Log($"X : {x}  Y : {y} -> Noise1 : {noise} Noise2 : {mapNoise[v.x, v.y]} -> Same Biome? : {SameBiome(noise, mapNoise[v.x, v.y])}");
                        if (SameBiome(noise, mapNoise[v.x, v.y], biomeValues)) 
                            continue;
                        
                        coord = v;
                        j = 2;
                        k = 2;
                    }
                }

                if (coord == new Vector2Int(x, y))
                    continue;

                //Debug.Log($"Swap : {coord} :  {mapNoise[coord.x, coord.y]}  <->  {x}, {y} : {mapNoise[x, y]}");

                var storedNoise = mapNoise[coord.x, coord.y];
                mapNoise[coord.x, coord.y] = noise;
                mapNoise[x, y] = storedNoise;
                modifiedNoise.Add(new Vector2Int(x, y));
                modifiedNoise.Add(new Vector2Int(coord.x, coord.y));
            }
        });
    }

    public static float[,] ClampNoise(NoiseMap noiseMap, float minValue, float maxValue)
    {
        float[,] endNoise = new float[noiseMap.mapWidth, noiseMap.mapHeight];

        for (int i = 0; i < noiseMap.mapWidth; i++)
        {
            for (int j = 0; j < noiseMap.mapHeight; j++)
            {
                endNoise[i, j] = Mathf.Clamp(noiseMap.mapNoise[i, j], minValue, maxValue);
            }
        }

        return endNoise;
    }

    public static float[,] CombineNoiseMax(NoiseMap[] noiseMaps, int mapWidth, int mapHeight, int startX = 0, int startY = 0)
    {
        var endNoise = new float[mapWidth, mapHeight];

        var mapWidthClamp = mapWidth;
        var mapHeightClamp = mapHeight;
        
        foreach (var noiseMap in noiseMaps)
        {
            if (noiseMap.mapWidth < startX + mapWidth)
                mapWidthClamp = noiseMap.mapWidth - startX;
            
            if (noiseMap.mapHeight < startY + mapHeight)
                mapWidthClamp = noiseMap.mapHeight - startY;
        }

        for (int i = 0; i < mapWidthClamp; i++)
        {
            for (int j = 0; j < mapHeightClamp; j++)
            {
                var maximumValue = 0f;
                
                for (int k = 0; k < noiseMaps.Length; k++)
                    if (noiseMaps[k].mapNoise[i + startX, j + startY] > maximumValue)
                        maximumValue = noiseMaps[k].mapNoise[i + startX, j + startY];

                endNoise[i, j] = maximumValue;
            }
        }
        
        return endNoise;
    }
    
    public static float[,] CombineNoiseAdd(NoiseMap[] noiseMaps, int mapWidth, int mapHeight, int startX = 0, int startY = 0)
    {
        float[,] endNoise = new float[mapWidth, mapHeight];

        int mapWidthClamp = mapWidth;
        int mapHeightClamp = mapHeight;
        
        foreach (var noiseMap in noiseMaps)
        {
            if (noiseMap.mapWidth < startX + mapWidth)
            {
                mapWidthClamp = noiseMap.mapWidth - startX;
            }
            
            if (noiseMap.mapHeight < startY + mapHeight)
            {
                mapWidthClamp = noiseMap.mapHeight - startY;
            }
        }

        for (int i = 0; i < mapWidthClamp; i++)
        {
            for (int j = 0; j < mapHeightClamp; j++)
            {
                float value = 0f;
                
                for (int k = 0; k < noiseMaps.Length; k++)
                {
                    value += noiseMaps[k].mapNoise[i + startX, j + startY];
                }

                endNoise[i, j] = value;
            }
        }
        
        return endNoise;
    }

    #region Utility
    
    public void ForEachValue(Action<int, int, float> elementAction)
    {
        for (var x = 0; x < mapWidth; x++)
        {
            for (var y = 0; y < mapHeight; y++)
            {
                elementAction(x, y, mapNoise[x, y]);
            }
        }
    }

    public float AverageNoise()
    {
        var total = 0f;
        
        ForEachValue((x, y, noise) => total += noise);

        return total / mapNoise.Length;
    }

    public float PercentNoiseBellow(float value)
    {
        var count = 0;
        
        ForEachValue((x, y, noise) =>
        {
            if (noise <= value)
                count++;
        });

        return (float) Math.Round((float) count / mapNoise.Length, 2);
    }
    
    public static bool SameBiome(float noise1, float noise2, List<float> biomeValues)
    {
        float lastBiomeValue = 0;

        foreach (var biomeValue in biomeValues)
        {
            var b1 = lastBiomeValue < noise1 && noise1 <= biomeValue;
            var b2 = lastBiomeValue < noise2 && noise2 <= biomeValue;
                
            if (b1 && !b2 || !b1 && b2)
                return false;
                
            if (b1)
                return true;

            lastBiomeValue = biomeValue;
        }
            
        return false;
    }

    public void SetWidthHeight(int value)
    {
        mapWidth = value;
        mapHeight = value;
    }

    #endregion
}
