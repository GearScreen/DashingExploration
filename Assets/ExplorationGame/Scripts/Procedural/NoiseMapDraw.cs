using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Tilemaps;
using Random = UnityEngine.Random;

public class NoiseMapDraw : MonoBehaviour
{
    [Header("Noise Maps Settings")]
    public int lvlGenerationMapSize;
    
    public NoiseMap noiseMap;
    public NoiseMap noiseMapBiomes;
    public NoiseMap noiseMapBackGround;
    
    public Dictionary<string, object> propertysBag = new Dictionary<string, object>();
    
    [Header("Texture Settings")]
    public Color startColor = Color.white;
    public Color endColor = Color.black;
    
    public Renderer mapDraw;
    public SpriteRenderer mapSpriteR;

    [Header("TileMap Settings")]
    public Tilemap tilemap;
    
    public Tile redTile, blueTile, greenTile, blanckTile, greyTile;

    [Header("TileMap Level Generation")]
    public List<Vector2Int> currentChunks;
    
    [HideInInspector] public int seedRange = 99999;

    private int halfWidth, halfHeight;

    public float originXOffSet, originYOffSet;
    
    public Vector2Int currentChunk => GetChunk(Gears.gameManager.player.intPos2);

    public Dictionary<Vector2Int, ChunkInfo> chunkInfos = new Dictionary<Vector2Int, ChunkInfo>();
    public Dictionary<Vector2Int, ChunkInfo> gapChunks = new Dictionary<Vector2Int, ChunkInfo>();

    public Func<Vector2Int, Vector2Int, float, bool> mapGenerationCondition;
    
    [Header("Biomes Settings")]
    public List<Pair<float, Tile>> biomes;

    private float xMaxDistance;
    private float yMaxDistance;
    
    [Header("Bonuses")]
    public int percentChanceToLootBonus = 1;

    [NonSerialized] public List<Pair<int, Bonus>> biomeRedLootTable, biomeBlueLootTable, biomeYellowLootTable;
    
    public Action<Vector2Int, bool> onPopulateChunk;

    public UnityEvent updateEvent;

    public Vector2Int chunkToFrame;

    void Start()
    {
        //Biomes Loot Tables
        biomeRedLootTable = new List<Pair<int, Bonus>>{new Pair<int, Bonus>(10, Gears.gears.speedBonus)};
        biomeBlueLootTable = new List<Pair<int, Bonus>>{new Pair<int, Bonus>(10, Gears.gears.jumpForceBonus)};
        biomeYellowLootTable = new List<Pair<int, Bonus>>{new Pair<int, Bonus>(10, Gears.gears.bombLayerBonus)};
        
        biomes = new List<Pair<float, Tile>>{new Pair<float, Tile>(.33f, redTile), new Pair<float, Tile>(.66f, blueTile), 
            new Pair<float, Tile>(1f, greenTile)};

        //Setup Level Generation
        xMaxDistance = noiseMap.mapWidth / 5f;
        yMaxDistance = noiseMap.mapWidth / 4f;

        GetTileMapHalfSize();

        //BackGround
        CreateNewBgParallax("bgOriginX1", "bgOriginY1", "pList1");
        CreateNewBgParallax("bgOriginX2", "bgOriginY2", "pList2", .7f, 18);

        updateEvent?.Invoke();
    }
    
    void Update()
    {
        updateEvent?.Invoke();
    }

    #region Texture

    public static Color[] CreateColorMapFromNoiseMap(NoiseMap noiseMap, Color startColor, Func<int, int, Color> endColor)
    {
        var colorMap = new Color[noiseMap.mapWidth * noiseMap.mapHeight];
        
        noiseMap.ForEachValue((x, y, noise) => 
            colorMap[x * noiseMap.mapWidth + y] = Color.Lerp(startColor, endColor(x, y), noiseMap.mapNoise[y, x]));
        //colorMap[x * noiseMap.mapWidth + y] = noise >= .5f ? endColor(x, y) : startColor);

        return colorMap;
    }

    public static Texture2D CreateTextureFromNoiseMap(NoiseMap noiseMap, Color startColor, Func<int, int, Color> endColor)
    {
        var colorMap = CreateColorMapFromNoiseMap(noiseMap, startColor, endColor);

        var texture = new Texture2D(noiseMap.mapWidth, noiseMap.mapHeight);
        texture.SetPixels(colorMap);
        texture.Apply();

        return texture;
    }
    
    public static void DrawNoiseMap(Renderer renderer, NoiseMap noiseMap, Color startColor, Color endColor)
    {
        renderer.sharedMaterial.mainTexture = CreateTextureFromNoiseMap(noiseMap, startColor, (x, y) => endColor);
        renderer.transform.localScale = new Vector3(noiseMap.mapWidth,noiseMap.mapHeight,noiseMap.mapHeight);
    }

    public void RenderNoiseMap(int i)
    {
        var nMap = i switch
        {
            0 => noiseMap,
            1 => noiseMapBiomes,
            2 => noiseMapBackGround,
            _ => null
        };
        
        if (nMap == null)
            return;
        
        nMap.GenerateNoiseMap();
        DrawNoiseMap(mapDraw, nMap, startColor, endColor);
    }

    public void RenderMapSprite()
    {
        noiseMapBackGround.GenerateNoiseMap();
        mapSpriteR.sprite = Sprite.Create(CreateTextureFromNoiseMap(noiseMapBackGround, Color.clear, (x, y) => endColor), 
            new Rect(0, 0, 100, 100), new Vector2(.5f, .5f));
    }

    #endregion

    #region BackGround

    public void SetBackGroundSprite(SpriteRenderer backGround, NoiseMap mainMap, float colorBrightness = .7f)
    {
        noiseMapBiomes.SetWidthHeight(256);
        noiseMapBiomes.originX = noiseMapBackGround.originX;
        noiseMapBiomes.GenerateNoiseMap();
        noiseMapBiomes.Crackle(new List<Pair<float, float>>{new Pair<float, float>(.32f, .34f), new Pair<float, float>(.65f, .67f)});
        
        //Debug.Log($"Biome Info -> Average Noise : {noiseMapBiomes.AverageNoise()} " + 
        //$"-> Percent Noise Bellow .33 : {noiseMapBiomes.PercentNoiseBellow(.33f)}");

        var backGroundTexture = CreateTextureFromNoiseMap(mainMap, Color.clear,
            (x, y) => GetBackGroundColor(noiseMapBiomes.mapNoise[x, y], colorBrightness));

        //Set BackGround
        backGround.sprite = Sprite.Create(backGroundTexture, new Rect(0, 0, 100, 100), new Vector2(.5f, .5f));
        
        //Clean
        noiseMapBiomes.SetWidthHeight(lvlGenerationMapSize);
    }
    
    public void SetBackGroundTexture(Renderer render)
    {
        //Debug.Log($"SetBack Ground Texture : {render.gameObject.name} -> " +
                  //$"OriginX : {noiseMapBackGround.originX} OriginY : {noiseMapBackGround.originY}");
        
        noiseMapBiomes.SetWidthHeight(256);
        noiseMapBiomes.GenerateNoiseMap();
        //noiseMapBiomes.Crackle(new List<Pair<float, float>>{new Pair<float, float>(.32f, .34f), new Pair<float, float>(.65f, .67f)});
        
        noiseMapBackGround.GenerateNoiseMap();
        
        render.material.mainTexture = CreateTextureFromNoiseMap(noiseMapBackGround, Color.clear, (x, y) =>
            GetBackGroundColor(noiseMapBiomes.mapNoise[x, y], .7f));

        noiseMapBiomes.SetWidthHeight(lvlGenerationMapSize);
    }
    
    public Color GetBackGroundColor(float noise, float colorBrightness) //TODO Absolute
    {
        var minNoise = .25f;
        var maxNoise = .75f;
        var third = (maxNoise - minNoise) / 3f;
                
        if (noise <= minNoise + third)
            return Color.Lerp(Color.black, Color.red, colorBrightness);

        if (noise <= minNoise + third * 2)
            return Color.Lerp(Color.black, Color.green, colorBrightness);
        
        return Color.Lerp(Color.black, Color.blue, colorBrightness);
    }

    public Renderer CreateBgPlane(int size = 8)
    {
        if (GameObject.CreatePrimitive(PrimitiveType.Plane).TryGetComponent(out Renderer r)) //GameObject.CreatePrimitive(PrimitiveType.Plane)
        {
            r.material = Gears.gears.backGroundMaterial;
            r.transform.localScale = new Vector3(size, 1, size);
            r.transform.rotation = Quaternion.Euler(90, 90, -90); //Quaternion.Euler(-90, 0, 0);
            r.transform.SetParent(Camera.main.transform);
            return r;
        }

        return null;
    }

    public void CreateNewBgParallax(string bgOriginX, string bgOriginY, string listName, float parallaxEffect = .5f, float zPos = 15)
    {
        noiseMapBackGround.GenerateRandomMap(seedRange);

        propertysBag.Add(bgOriginX, noiseMapBackGround.originX);
        propertysBag.Add(bgOriginY, noiseMapBackGround.originX);
        
        propertysBag.Add(listName, new Dictionary<Vector2Int, Parallax>());

        CreateBgParallax(Vector2Int.zero, bgOriginX, bgOriginY, listName, parallaxEffect, zPos);
    }

    public void CreateBgParallax(Vector2Int coord, string bgOriginX, string bgOriginY, string listName, float parallaxEffect = .5f, float zPos = 15)
    {
        //Debug.Log($"Create new BG -> Coord : {coord} -> OriginX : {coord.x * 6.65f} / OriginY : {coord.y * 6.65f}");
        var rParallax = Instantiate(Gears.gears.bgParallax, Camera.main.transform);

        var bgs = (Dictionary<Vector2Int, Parallax>) propertysBag[listName];

        if (!rParallax.TryGetComponent(out Renderer render))
            return;

        SetBg();
        
        rParallax.onQuarterPositiveX += b1 => //X
        {
            OnQuarter(new Vector2Int(1,0), b1, () =>
            {
                rParallax.onLeavingPositiveX += b2 =>
                {
                    if (b2)
                        CreateNewBackGround(new Vector2Int(1,0));

                    rParallax.onLeavingPositiveX = null;
                };
            });
        };
        
        rParallax.onQuarterNegativeX += b1 =>
        {
            OnQuarter(new Vector2Int(-1,0), b1, () =>
            {
                rParallax.onLeavingNegativeX += b2 =>
                {
                    if (b2)
                        CreateNewBackGround(new Vector2Int(-1,0));
                    
                    rParallax.onLeavingNegativeX = null;
                };
            });
        };
        
        rParallax.onQuarterPositiveY += b1 => //Y
        {
            OnQuarter(new Vector2Int(0, 1), b1, () =>
            {
                rParallax.onLeavingPositiveY += b2 =>
                {
                    if (b2)
                        CreateNewBackGround(new Vector2Int(0, 1));

                    rParallax.onLeavingPositiveY = null;
                };
            });
        };
        
        rParallax.onQuarterNegativeY += b1 =>
        {
            OnQuarter(new Vector2Int(0, -1), b1, () =>
            {
                rParallax.onLeavingNegativeY += b2 =>
                {
                    if (b2)
                        CreateNewBackGround(new Vector2Int(0, -1));

                    rParallax.onLeavingNegativeY = null;
                };
            });
        };

        void DestroyAllOtherBg()
        {
            foreach (var t in bgs.Where(e => e.Value != rParallax)) //&& e.Value != null))
            {
                if (t.Value != null) 
                    Destroy(t.Value.gameObject);
            }

            var d = new Dictionary<Vector2Int, Parallax> {{coord, rParallax}};
            propertysBag[listName] = d;
            bgs = d;
        }
        
        void OnQuarter(Vector2Int nextCoord, bool b, Action onLeavingQuarter)
        {
            if (b) //Player is entering bg
            {
                if (!rParallax.IsBetWeenEveryQuarter())
                    return;
                
                DestroyAllOtherBg();
                onLeavingQuarter?.Invoke();
            }
            else //Player is Leaving
                CreateNewBackGround(nextCoord);
        }

        void CreateNewBackGround(Vector2Int nextCoord)
        {
            //Debug.Log($"Create new BG : {nextCoord}");
            var c = coord + nextCoord;

            if (bgs.ContainsKey(c)) //Avoid creating existing BG
                return;

            CreateBgParallax(c, bgOriginX, bgOriginY, listName, parallaxEffect, zPos);
        }

        void SetBg()
        {
            noiseMapBackGround.originX = (float) propertysBag[bgOriginX] + coord.x * 6.65f;
            noiseMapBackGround.originY = (float) propertysBag[bgOriginY] + coord.y * 6.65f;
            
            noiseMapBiomes.originY = coord.x * .8f; //.2f
            noiseMapBiomes.originX = coord.y * .8f;

            SetBackGroundTexture(render);

            rParallax.transform.localPosition = new Vector3(coord.x * 80, coord.y * 80, zPos);
            rParallax.transform.localScale = new Vector3(8.02f, 1, 8.02f); //.02 -> Close Holes in BG

            rParallax.cam = rParallax.transform.parent.gameObject;
            rParallax.parallaxEffect = parallaxEffect;
            
            bgs.Add(coord, rParallax);
        }
    }

    #endregion

    #region TileMap

    #region Shapes

    public void GetLine(Vector2Int startPos, int sides, Action<Vector2Int> action)
    {
        var pos = new List<Vector2Int>{startPos};
        action(startPos);

        for (int i = 1; i < sides + 1; i++)
        {
            pos.Add(startPos + new Vector2Int(i , 0));
            pos.Add(startPos - new Vector2Int(i, 0));
        }
        
        foreach (var position in pos)
            action(position);
    }

    public void CreateLine(Vector2Int startPos, int sides, Tile tile)
    {
        GetLine(startPos, sides, cellPos => CreateTile(cellPos, tile));
    }

    public void GetCircle(Vector2Int startPos, int layers, Action<Vector2Int> action)
    {
        var pos = new List<Vector2Int>{startPos};
        var alreadyChecked = new List<Vector2Int>{startPos};
        
        action(startPos);

        for (var i = 0; i < layers; i++)
        {
            var pos2 = new List<Vector2Int>();

            for (int j = 0; j < pos.Count; j++)
            {
                for (int k = 0; k < 2; k++) //Check + -1;0 1;0 0;1 0;-1 -> diagonals = cube
                {
                    for (int l = 0; l < 2; l++)
                    {
                        var posToCheck = pos[j];

                        posToCheck += k == 0 ? new Vector2Int(0, Gears.Minimize(l, 0, -1)) :
                            new Vector2Int(Gears.Minimize(l, 0, -1), 0);

                        if (alreadyChecked.Contains(posToCheck))
                            continue;
                        pos2.Add(posToCheck);
                        alreadyChecked.Add(posToCheck);
                    }
                }
            }

            pos = pos2;

            foreach (var position in pos)
                action(position);
        }
    }

    public void CircleHole(Vector2Int startPos, int layers, bool creatBonus = true)
    {
        GetCircle(startPos, layers, cellPos => DestroyTile(cellPos, creatBonus));
    }
    
    public void CreateCircle(Vector2Int startPos, int layers, Tile tile)
    {
        GetCircle(startPos, layers, cellPos => CreateTile(cellPos, tile));
    }

    #endregion

    #region Chunks

    public Vector2Int GetChunk(Vector2Int cellPos)
    {
        return new Vector2Int(Mathf.RoundToInt(cellPos.x / (float) noiseMap.mapWidth), 
            Mathf.RoundToInt(cellPos.y / (float) noiseMap.mapHeight));
    }
    
    public Vector2Int GetChunkPosToWorld(Vector2Int chunk, Vector2Int cellPos)
    {
        return new Vector2Int(chunk.x * noiseMap.mapWidth + cellPos.x - halfWidth, 
            chunk.y * noiseMap.mapHeight + cellPos.y - halfHeight);
    }

    public Vector2Int GetPosInChunk(Vector2Int chunk, Vector2Int cellPos, bool negativeNbr = false)
    {
        return new Vector2Int(cellPos.x - chunk.x * noiseMap.mapWidth + (negativeNbr? 0 : halfWidth), 
            cellPos.y - chunk.y * noiseMap.mapHeight + (negativeNbr? 0 : halfHeight));
    }

    public void PopulateClosestChunk()
    {
        CleanGeneratedChunks();
        
        var c = currentChunk;
        var chunkX = c.x;
        var chunkY = c.y;

        var posInChunk = GetPosInChunk(c, Gears.gameManager.player.intPos2, true);

        var signX = Mathf.Sign(posInChunk.x);
        var signY = Mathf.Sign(posInChunk.y);

        var dX = Mathf.Abs(posInChunk.x);
        var dY = Mathf.Abs(posInChunk.y);
         
        //X
        if (dX > xMaxDistance)
            PopulateChunk(signX >= 1 ? new Vector2Int(chunkX + 1, chunkY) : new Vector2Int(chunkX - 1, chunkY), mapGenerationCondition);
         
        //Y
        if (dY > yMaxDistance)
            PopulateChunk(signY >= 1 ? new Vector2Int(chunkX, chunkY + 1) : new Vector2Int(chunkX, chunkY - 1), mapGenerationCondition);

        //XY
        if (dX > xMaxDistance && dY > yMaxDistance)
            PopulateChunk(signX >= 1 ? signY>= 1 ? new Vector2Int(chunkX + 1, chunkY + 1) : new Vector2Int(chunkX + 1, chunkY - 1) : 
                signY>= 1 ? new Vector2Int(chunkX - 1, chunkY + 1) : new Vector2Int(chunkX - 1, chunkY - 1), mapGenerationCondition);
         
        /*if (dX > xMaxDistance || dY > yMaxDistance)
            PopulateChunk(new Vector2Int(chunkX + dX > xMaxDistance? signX >= 1? 1 : -1 : 0,
            chunkY + dY > yMaxDistance? signY >= 1? 1 : -1 : 0), AdditionalCondition);*/
    }

    public void PopulateChunk(Vector2Int chunk, Func<Vector2Int, Vector2Int, float, bool> additionalCondition = null)
    {
        if (currentChunks.Contains(chunk) || gapChunks.ContainsKey(chunk))
            return;
        
        currentChunks.Add(chunk);

        if (!chunkInfos.ContainsKey(chunk))
        {
            chunkInfos.Add(chunk, new ChunkInfo());

            if (chunkInfos.Count >= 10000) //Limit max chunk saved
                for (int i = 0; i < 1000; i++)
                    chunkInfos.Remove(chunkInfos.Keys.ToList()[i]);
        }

        var ratio = .075f; //.3f / 4f;

        //Generate Chunk Noise
        noiseMap.originX = noiseMap.mapWidth * ratio * chunk.x + originXOffSet;
        noiseMap.originY = noiseMap.mapHeight * ratio * chunk.y + originYOffSet;
        noiseMap.GenerateNoiseMap();
         
        //Generate BiomeNoise
        noiseMapBiomes.originX = noiseMapBiomes.mapWidth * ratio * chunk.x + originXOffSet;
        noiseMapBiomes.originY = noiseMapBiomes.mapHeight * ratio * chunk.y + originYOffSet;
        noiseMapBiomes.GenerateNoiseMap();
        noiseMapBiomes.Crackle(new List<Pair<float, float>>{new Pair<float, float>(.32f, .34f), new Pair<float, float>(.65f, .67f)});

        //Debug.Log($"Biome Info -> Average Noise : {noiseMapBiomes.AverageNoise()} " + 
        //$"-> Percent Noise Bellow .33 : {noiseMapBiomes.PercentNoiseBellow(.33f)}");
        
        //Populate
        noiseMap.ForEachValue((x, y, noise) =>
        {
            var localPos = new Vector2Int(x, y);
            var worldPos = GetChunkPosToWorld(chunk, localPos);
            var biomeNoise = noiseMapBiomes.mapNoise[x, y];
            //Debug.Log($"Biome Noise {x} {y} : {biomeNoise}");

            Action populateAction = () => tilemap.SetTile(new Vector3Int(worldPos.x, worldPos.y), GetBiomeTile(biomeNoise));
            Func<bool> conditions = () => noise > .5f;

            //Modified Tiles
            if (chunkInfos[chunk].modifiedTile.ContainsKey(localPos))
            {
                //Destroyed
                conditions += () => !chunkInfos[chunk].modifiedTile[localPos].ContainsKey(ChunkInfo.destroyed);
                
                //Created
                if (chunkInfos[chunk].modifiedTile[localPos].ContainsKey(ChunkInfo.created))
                {
                    conditions = () => true;
                    populateAction = () => tilemap.SetTile(new Vector3Int(worldPos.x, worldPos.y),
                        (Tile) chunkInfos[chunk].modifiedTile[localPos][ChunkInfo.created]);
                }
                
                //Tile Crack
                if (chunkInfos[chunk].modifiedTile[localPos].ContainsKey(ChunkInfo.hp))
                    populateAction += () =>
                    {
                        //Debug.Log($"Tile Crack -> Chunk {chunk} Local Pos : {localPos} Hp : {(int) chunkInfos[chunk].modifiedTile[localPos][ChunkInfo.hp]}");
                        var dictionary = GetChunkDictionary(chunk);
                        UpdateCrackOnTile(chunk, localPos, worldPos, 1 - (int) chunkInfos[chunk].modifiedTile[localPos][ChunkInfo.hp] / 100, 
                            ref dictionary);
                    };
            }

            if (!conditions() || additionalCondition != null && !additionalCondition(localPos, worldPos, noise))
                return;

            populateAction.Invoke();
        });

        #region Shrine
        
        if (chunkInfos[chunk].shrinePos.z > 0)
            SpawnShrine(chunkInfos[chunk].shrinePos);
        else //if (Random.Range(0, 2) == 1) //50% to spawn
        {
            //Debug.Log($"{coordinate} -> Shrine");
            //Generate Shrine pos
            var randX = Random.Range(0, noiseMap.mapWidth);
            var randY = Random.Range(0, noiseMap.mapHeight);
            chunkInfos[chunk].shrinePos.z = Random.Range(1, 4);
            CheckPosForShrine(new Vector2Int(randX, randY));
        }

        void SpawnShrine(Vector3Int pos)
        {
            var shrine = Instantiate(Gears.gears.ShrinePf, new Vector3(pos.x, pos.y), Quaternion.identity, Gears.instantiatedFolder);
            shrine.transform.position += new Vector3(0, .8f);
            
            if (Gears.TryGetComponentInChilds(shrine, out Bonus bonus))
            {
                switch (pos.z)
                {
                    case 1 :
                        bonus.bonusType = Bonus.BonusType.SpeedShrine;
                        bonus.value = 2;
                        break;
                    case 2 :
                        bonus.bonusType = Bonus.BonusType.BombShrine;
                        bonus.value = 2;
                        break;
                    case 3 :
                        bonus.bonusType = Bonus.BonusType.JumpShrine;
                        bonus.value = 1;
                        break;
                }
            }
            
            bonus.DisplayBuff();
            chunkInfos[chunk].shrinePos = pos;
            chunkInfos[chunk].shrine = shrine;
            //Debug.Log($"Spawned Shrine : {pos} -> {bonus.bonusType}");
        }

        void CheckPosForShrine(Vector2Int cellPos)
        {
            List<Vector2Int> circle = new List<Vector2Int>();
            GetCircle(cellPos, 10, i => circle.Add(i));

            foreach (var cell in circle)
            {
                if (Check(cell))
                    break;
            }
            
            //Debug.Log($"Shrine Spawned : {shrineSpawned.ContainsKey(coordinate)}");

            bool Check(Vector2Int checkPos)
            {
                if (1 < checkPos.x && checkPos.x < noiseMap.mapWidth - 1 && 1 < checkPos.y && checkPos.y < noiseMap.mapHeight - 1 && 
                    noiseMap.mapNoise[checkPos.x, checkPos.y] < .5f && noiseMap.mapNoise[checkPos.x, checkPos.y + 1] < .5f && 
                    noiseMap.mapNoise[checkPos.x, checkPos.y - 1] >= .5f)
                {
                    //Debug.Log($"Spawn Shrine {checkPos} -> {noiseMap.mapNoise[checkPos.x, checkPos.y]} {noiseMap.mapNoise[checkPos.x, checkPos.y + 1]}  {noiseMap.mapNoise[checkPos.x, checkPos.y - 1]}");
                    var worldPos = GetChunkPosToWorld(chunk, new Vector2Int(checkPos.x, checkPos.y));
                    SpawnShrine(new Vector3Int(worldPos.x, worldPos.y, chunkInfos[chunk].shrinePos.z));
                    return true;
                }

                return false;
            }
        }
        
        #endregion
    }

    public void CleanGeneratedChunks()
     {
         //Clear chunks too far away
         int diff = 0;

         for (var i = 0; i < currentChunks.Count; i++)
         {
             if (Mathf.Abs(currentChunks[i - diff].x * noiseMap.mapWidth - Gears.gameManager.player.intPos2.x) <= noiseMap.mapWidth &&
                 Mathf.Abs(currentChunks[i - diff].y * noiseMap.mapHeight - Gears.gameManager.player.intPos2.y) <= noiseMap.mapHeight)
                 continue;
             
             UnPopulateChunk(new Vector2Int(currentChunks[i - diff].x, currentChunks[i - diff].y));
             diff++;
         }
     }

    public void UnPopulateChunk(Vector2Int chunk)
    {
        //Debug.Log($"UnPopulate Chunk -> X : {coordinateX} Y : {coordinateY}");

        noiseMap.ForEachValue((x, y, noise) =>
        {
            tilemap.SetTile(new Vector3Int(chunk.x * noiseMap.mapWidth + x - noiseMap.mapWidth / 2, 
                chunk.y * noiseMap.mapHeight + y - noiseMap.mapHeight / 2),null);
        });
        
        foreach (var tileCrack in chunkInfos[chunk].modifiedTile.Where( //Destroy tile cracks
            v => v.Value.ContainsKey(ChunkInfo.hp)))
        {
            if (!tileCrack.Value.ContainsKey(ChunkInfo.crack)) 
                continue;
            Destroy(((SpriteRenderer) tileCrack.Value[ChunkInfo.crack]).gameObject);
            tileCrack.Value.Remove(ChunkInfo.crack);
        }
        
        Destroy(chunkInfos[chunk].shrine);
        currentChunks.Remove(chunk);
    }
    
    public void PlayerSpawnArea()
    {
        PopulateChunk(new Vector2Int(0, 0), mapGenerationCondition);
        CircleHole(Gears.gameManager.player.intPos2, 3, false);
        CreateLine(Gears.gameManager.player.intPos2 + new Vector2Int(0, -2), 2, greyTile);
    }
    
    public void FrameChunk()
    {
        GetTileMapHalfSize();
        var x = chunkToFrame.x * noiseMap.mapWidth;
        var y = chunkToFrame.y * noiseMap.mapHeight;
        tilemap.SetTile(new Vector3Int(x + halfWidth, y + halfHeight), greyTile);
        tilemap.SetTile(new Vector3Int(x + -halfWidth, y + halfHeight), greyTile);
        tilemap.SetTile(new Vector3Int(x + -halfWidth, y + -halfHeight), greyTile);
        tilemap.SetTile(new Vector3Int(x + halfWidth, y + -halfHeight), greyTile);
    }

    public void SetDefaultBiomeSettings()
    {
        noiseMap.biomeSettings.minContrast = .5f;
        noiseMap.biomeSettings.maxContrast = 0;
        noiseMap.biomeSettings.noiseScale = .2f;
    }

    #endregion

    #region Tile

    public void CheckAddCellInfo(Vector2Int chunk, Vector2Int coordinate, out Dictionary<Vector2Int, ChunkInfo> dictionary, out Vector2Int localPos)
    {
        dictionary = GetChunkDictionary(chunk); //Check Gap Chunks
        
        if (!dictionary.ContainsKey(chunk))
            dictionary.Add(chunk, new ChunkInfo());

        localPos = GetPosInChunk(chunk, coordinate);

        if (!dictionary[chunk].modifiedTile.ContainsKey(localPos)) //modified Tiles
            dictionary[chunk].modifiedTile.Add(localPos, new Dictionary<string, object>());
    }
    
    public Tile GetBiomeTile(float biomeNoise)
    {
        for (int i = 0; i < biomes.Count; i++)
        {
            if (i == 0)
            {
                if (biomeNoise <= biomes[i].value1)
                    return biomes[i].value2;
            }
            else if (biomes[i - 1].value1 < biomeNoise && biomeNoise <= biomes[i].value1)
                return biomes[i].value2;
        }

        Debug.LogWarning($"/!\\ {biomeNoise} Noise was out of Biomes Values /!\\");
        return null;
    }

    public void CreateTile(Vector2Int woldPos, Tile tile)
    {
        tilemap.SetTile(new Vector3Int(woldPos.x, woldPos.y), tile);
            
        var chunk = GetChunk(woldPos);

        CheckAddCellInfo(chunk, woldPos, out var dictionary, out var localPos);
        
        CheckRemoveCrack(ref dictionary, chunk, localPos);

        dictionary[chunk].modifiedTile[localPos] = new Dictionary<string, object> {{ChunkInfo.created, tile}}; //Reset All Infos
    }

    public void DestroyTile(Vector2Int coordinate, bool effects = true)
    {
        if (!TileInteractionConditions(coordinate, out var v3, out var tile))
            return;
        
        tilemap.SetTile(v3, null);

        var chunk = GetChunk(coordinate);
        
        CheckAddCellInfo(chunk, coordinate, out var dictionary, out var localPos);
        
        //Manage Infos
        if (!dictionary[chunk].modifiedTile[localPos].ContainsKey(ChunkInfo.destroyed))
            dictionary[chunk].modifiedTile[localPos].Add(ChunkInfo.destroyed, null);

        CheckRemoveCrack(ref dictionary, chunk, localPos);

        if (!effects)
            return;
        
        if (Random.Range(0, 101) <= percentChanceToLootBonus) //Bonus
        {
            Bonus bonus = null;

            for (int i = 0; i < biomes.Count; i++) //Find Biome
            {
                if (tile == biomes[i].value2)
                {
                    bonus = i switch
                    {
                        0 => Gears.WeightRandom(biomeRedLootTable, pair => pair.value1, pair => pair.value2),
                        1 => Gears.WeightRandom(biomeBlueLootTable, pair => pair.value1, pair => pair.value2),
                        2 => Gears.WeightRandom(biomeYellowLootTable, pair => pair.value1, pair => pair.value2),
                        _ => bonus
                    };
                }
            }

            if (bonus != null)
            {
                //Debug.Log($"Bonus : {bonus.name}");
                
                if (Vector3.Distance(Gears.gameManager.player.transform.position, new Vector3(coordinate.x, coordinate.y)) > 1)
                    Destroy(Instantiate(bonus, new Vector3(coordinate.x, coordinate.y), Quaternion.identity), 10f);
                else
                    Gears.gameManager.player.AddBonus(bonus);
            }
        }

        //Destruction Effect
        ExplorationGameManager.RemainsParticle(v3, tile.color);
    }

    public void DamageTile(Vector2Int worldPos, int damage)
    {
        if (!TileInteractionConditions(worldPos, out var v3, out var tile))
            return;
        
        var chunk = GetChunk(worldPos);

        CheckAddCellInfo(chunk, worldPos, out var dictionary, out var localPos);
        
        //Debug.Log($"Damage Tile -> Chunk : {chunk} chunkCoord : {localPos}");

        damage = (int) (damage * ExplorationGameManager.blocksDmgMultiplier);

        //Tile Hp
        if (!dictionary[chunk].modifiedTile[localPos].ContainsKey(ChunkInfo.hp))
            dictionary[chunk].modifiedTile[localPos].Add(ChunkInfo.hp, 100);
        
        dictionary[chunk].modifiedTile[localPos][ChunkInfo.hp] = (int) dictionary[chunk].modifiedTile[localPos][ChunkInfo.hp] - damage;
        var hp = (int) dictionary[chunk].modifiedTile[localPos][ChunkInfo.hp];

        if (damage >= 100 || hp <= 0) //Tile Destroyed
        {
            dictionary[chunk].modifiedTile[localPos].Remove(ChunkInfo.hp);
            DestroyTile(worldPos);
            return;
        }
        
        var damageRatio = 1 - hp / 100f;

        UpdateCrackOnTile(chunk, localPos, worldPos, damageRatio, ref dictionary);

        //Damage Effect
        ExplorationGameManager.RemainsParticle(v3, tile.color, (int) (5 * damageRatio));
    }

    public void UpdateCrackOnTile(Vector2Int chunk, Vector2Int localPos, Vector2Int worldPos, float damageRatio, 
        ref Dictionary<Vector2Int, ChunkInfo> dictionary)
    {
        SpriteRenderer spriteRenderer;
        
        if (!dictionary[chunk].modifiedTile[localPos].ContainsKey(ChunkInfo.crack)) //If Crack Doesn't exist
        {
            var c = Gears.gears.cracks[Random.Range(0, Gears.gears.cracks.Count)];
            
            spriteRenderer = Instantiate(c, new Vector3(worldPos.x + .5f, worldPos.y + .5f, -2), 
                Quaternion.identity, Gears.instantiatedFolder);
            dictionary[chunk].modifiedTile[localPos].Add(ChunkInfo.crack, spriteRenderer);
        }
        else
            spriteRenderer = (SpriteRenderer) dictionary[chunk].modifiedTile[localPos][ChunkInfo.crack];

        spriteRenderer.color = new Color(1, 1, 1, damageRatio);
    }

    public bool TileInteractionConditions(Vector2Int coordinate, out Vector3Int coordV3, out Tile tile)
    {
        coordV3 = new Vector3Int(coordinate.x, coordinate.y);
        tile = null;

        if (!tilemap.GetTile(coordV3))
            return false;
        
        tile = (Tile) tilemap.GetTile(coordV3);
        
        return tile != greyTile;
    }

    public void CheckRemoveCrack(ref Dictionary<Vector2Int, ChunkInfo> dictionary, Vector2Int chunk, Vector2Int localPos)
    {
        if (!dictionary[chunk].modifiedTile[localPos].ContainsKey(ChunkInfo.crack))
            return;
        Destroy(((SpriteRenderer) dictionary[chunk].modifiedTile[localPos][ChunkInfo.crack]).gameObject);
        dictionary[chunk].modifiedTile[localPos].Remove(ChunkInfo.crack);
    }
    
    #endregion

    public void PopulateTileMapFlat(int width = 64, int height = 64, float originX = 0, float originY = 0, 
         float noiseScale = .2f, float minContrast = .5f, float maxContrast = 0, int coordinateX = 0, int coordinateY = 0)
    { 
        var nMap = new NoiseMap
        {
            mapWidth = width, mapHeight = height, originX = originX, originY = originY,
            biomeSettings = new BiomeSettings {noiseScale = noiseScale, minContrast = minContrast, maxContrast = maxContrast}
        };
        
        nMap.GenerateNoiseMap();
        
        nMap.ForEachValue((x,z, noise) =>
        {
            //tilemap.SetTile(new Vector3Int(coordinateX + x, coordinateY + z), null);
            tilemap.SetTile(new Vector3Int(coordinateX + x, coordinateY + z), blanckTile);
               
            ((Tile) tilemap.GetTile(new Vector3Int(coordinateX + x, coordinateY + z))).color = 
                Color.Lerp(startColor, endColor, noise);
        });
    }

    public void SetSeed(float x, float y)
    {
        originXOffSet = x;
        originYOffSet = y;
        //Debug.Log($"Seed : {originXOffSet} {originYOffSet}");
    }

    public void RandomSeed()
    {
        SetSeed(Random.Range(-seedRange, seedRange), Random.Range(-seedRange, seedRange));
    }

    public Dictionary<Vector2Int, ChunkInfo> GetChunkDictionary(Vector2Int chunk)
    {
        return gapChunks.ContainsKey(chunk) ? gapChunks : chunkInfos;
    }

    public void GetTileMapHalfSize()
    {
        halfWidth = noiseMap.mapWidth / 2;
        halfHeight = noiseMap.mapHeight / 2;
    }

    #endregion
}

public class ChunkInfo
{
    //ModifiedTile Keys
    public static string destroyed = "Destroyed"; //bool
    public static string hp = "Hp"; //Int
    public static string crack = "Crack"; //SpriteRenderer
    public static string created = "Created"; //Tile

    public Dictionary<Vector2Int, Dictionary<string, object>> modifiedTile = new Dictionary<Vector2Int, Dictionary<string, object>>();

    public Vector3Int shrinePos;
    public GameObject shrine;
}