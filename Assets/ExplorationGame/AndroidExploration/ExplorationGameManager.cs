using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Advertisements;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UIElements;
using UnityEngine.Video;
using Button = UnityEngine.UI.Button;
using Random = UnityEngine.Random;
using Slider = UnityEngine.UI.Slider;
using Toggle = UnityEngine.UI.Toggle;

public class ExplorationGameManager : MonoBehaviour
{
    [Header("References")] 
    public ShopMenu iapManager;
    public PlayerUnit player;
    public AudioManager audioManager;
    public NoiseMapDraw noiseMapDraw;
    public Canvas canvas;
    public Grid grid;
    public Collider2D tileMapCollider;
    public LayerMask terrainLayer;
    public RectTransform buffFolder;
    public Transform localInstantiatedFolder;

    public static SaveData currentSave;
    public static ProductSave productSave;
    private static Func<string> mainSavePath = () => $"{Application.persistentDataPath}/DashingExplorationSave.bin";
    private static Func<string> productSavePath = () =>  $"{Application.persistentDataPath}/ProductSave.bin";
    
    public Dictionary<string, object> propertyBag = new Dictionary<string, object>();

    [Header("Level-Infos")]
    public GameObject objectiveInfo;
    public TextMeshProUGUI objectiveInfoText;
    public Coroutine currentObjective;
    public Action<int> levelFinished;
    public ParticleSystem objectiveVfx;

    public static float blocksDmgMultiplier = 1;
    public static float infiniteModeDifficulty;
    public static bool autoLoadTuto;

    [Header("Level Generation")]
    public TextMeshProUGUI seedText;

    [Header("Menus")]
    public MenuManager menuManager = new MenuManager();
    
    public Button parametersMenuButton;

    [Header("Parameters - Menu")]
    public RectTransform parameterMenu;
    public Button resumeButton, restartButton, hubButton, deleteSaveButton, shopMenuButton;
    public Slider volumeSlider;
    public TextMeshProUGUI infiniteModeLevelDisplay;
    
    [Header("Stats - Menu")]
    public Toggle showStatsToggle;
    public GameObject statsPanel;
    public TextMeshProUGUI statsText;

    [Header("EndScreen - Menu")]
    public RectTransform endScreenMenu;
    public Button continueButton, endScreen_HubButton;

    [Header("Shop - Menu")]
    public RectTransform shopMenu;
    public Button leftButton, rightButton;
    public List<ShopProduct> shopProducts;
    public static bool shopInit;

    public UnityEvent startEvent;

    void Awake()
    {
        Gears.gameManager = this;
        
        Gears.instantiatedFolder = localInstantiatedFolder;

        ManageSave();
        
        if (!autoLoadTuto && !currentSave.levelCompleted.Contains(0))
        {
            autoLoadTuto = true;
            LoadTuto();
        }
    }

    void Start()
    {
        #region Menus
        
        menuManager.Setup();
        menuManager.menus = new List<Menu>{new Menu(parameterMenu, () =>
        {
            player.DisplayStats();
            infiniteModeLevelDisplay.text = $"Infinite Mode Level : {infiniteModeDifficulty}";
        }, () => menuManager.CloseAllMenu(), new Vector2(400, 222))};
        
        menuManager.anyMenuOpened += b =>
        {
            player.joystick.enabled = !b;
            Time.timeScale = b ? 0f : 1f;
        };
        
        parametersMenuButton.onClick.AddListener(() =>
        {
            if (menuManager.menuing)
                menuManager.CloseAllMenu();
            else
                menuManager.OpenMenu(0);
        });

        #region ParametersMenu

        //Buttons
        resumeButton.onClick.AddListener(() => menuManager.CloseAllMenu());
        restartButton.onClick.AddListener(() => menuManager.CloseAllMenu(() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex)));

        //Other
        volumeSlider.onValueChanged.AddListener(v => audioManager.SetGlobalVolume(v));
        showStatsToggle.onValueChanged.AddListener(b => statsPanel.SetActive(b));

        #endregion

        #endregion

        SetDefaultLevelSettings();
        
        startEvent?.Invoke();
        
        //seedText.text = "Seed : " +  noiseMapDraw.originXOffSet + " " +  noiseMapDraw.originYOffSet;
    }
    
    void Update()
    {
        
    }

    #region SetupStartEvent

    public void SetHub()
    {
        if (!shopInit)
        {
            iapManager.Init();
            shopInit = true;
        }

        #region Menu

        //Delete Save
        deleteSaveButton.onClick.AddListener(() => menuManager.ConfirmMenu("Confirm Delete", DeleteMainSave, //DeleteAllSave
            () => menuManager.confirmMenu.gameObject.SetActive(false)));
        
        //Shop
        menuManager.menus.Add(new Menu(shopMenu, () =>
        {
            foreach (var product in shopProducts)
            {
                product.ButtonDisplay();
            }
        }, () => menuManager.OpenMenu(0), new Vector2(500, 222)));
        
        shopMenuButton.onClick.AddListener(() => menuManager.OpenMenu(1));

        #endregion

        //Spawn Player on portal level entered (Hub)
        Gears.gameManager.player.transform.position = Gears.spawnPos;
        Gears.gameManager.player.SetCameraPos(Gears.spawnPos);

        //HUB
        noiseMapDraw.gapChunks.Add(Vector2Int.zero, new ChunkInfo());
        noiseMapDraw.gapChunks.Add(new Vector2Int(1, 0), new ChunkInfo());

        noiseMapDraw.SetSeed(-15703, 27035); //Hub Seed
    }

    public void SetLevel()
    {
        #region Menu
        
        Advertisement.Banner.Hide();

        hubButton.onClick.AddListener(LoadHub);

        #endregion

        Action lvlSettings = () =>
        {
            noiseMapDraw.RandomSeed(); //Random Level
            noiseMapDraw.PlayerSpawnArea();
        };

        /*#region EndScreenMenu

        continueButton.onClick.AddListener(() => menuManager.CloseAllMenu());
        endScreen_HubButton.onClick.AddListener(LoadHub);

        #endregion*/ //End Screen replaced by Hub portal

        #region Levels

        switch (Gears.level)
        {
            case 0 : 
                SetTuto();
                break;
            case 1 : 
                SetDistanceObjective(100);
                break;
            case 2 : 
                SetHeightObjective(100);
                break;
            case 3 :
                SetChunkListObjective(2, 2);
                break;
            case 4 :
                SetDistanceObjective(150);
                break;
            case 5 :
                SetHeightObjective(150);
                break;
            case 6 :
                SetChunkListObjective(3, 2);
                break;
            case 7 :
                SetDistanceObjective(200);
                break;
            case 8 :
                SetHeightObjective(200);
                break;
            case 9 :
                SetHeightObjective(400);
                break;
            case 10 :
                SetChunkListObjective(4, 3);
                Gears.gameManager.noiseMapDraw.noiseMap.biomeSettings.noiseScale = .6f;
                blocksDmgMultiplier = .25f;
                break;
            case 1000 :
                InfiniteMode();
                break;
        }
        
        if (Gears.level <= 3)
            blocksDmgMultiplier = 1;
        else  if (Gears.level <= 6)
            blocksDmgMultiplier = .5f;
        else if (Gears.level <= 9)
        {
            Gears.gameManager.noiseMapDraw.noiseMap.biomeSettings.noiseScale = .4f;
            blocksDmgMultiplier = .5f;
        }
        
        if (Gears.level <= 6)
            Gears.gameManager.noiseMapDraw.SetDefaultBiomeSettings();

        lvlSettings?.Invoke();
        //Debug.Log("Seed : " + noiseMapDraw.originXOffSet + " " + noiseMapDraw.originYOffSet);

        void SetTuto()
        {
            //Debug.Log("Tuto");
            noiseMapDraw.gapChunks.Add(Vector2Int.zero, new ChunkInfo());
            noiseMapDraw.gapChunks.Add(new Vector2Int(1, 0), new ChunkInfo());

            lvlSettings = () => noiseMapDraw.SetSeed(-92319,-34355); //Tuto Seed

            //Setup Tuto Objects
            var r = Instantiate(Gears.gears.tutoObjects);
            var tutoVideos = new []
            {
                r.GetRef<VideoPlayer>("Video1"), r.GetRef<VideoPlayer>("Video2"), r.GetRef<VideoPlayer>("Video3"), r.GetRef<VideoPlayer>("Video4"), 
                r.GetRef<VideoPlayer>("Video5")
            };
            
            var autoActions = new []
            {
                r.GetRef<AutoActions>("Jump1"), r.GetRef<AutoActions>("Jump2"), r.GetRef<AutoActions>("Mine1"), r.GetRef<AutoActions>("Mine2"), 
                r.GetRef<AutoActions>("Bomb1")
            };

            for (int i = 0; i < tutoVideos.Length; i++)
            {
                var i1 = i;
                StartCoroutine(Gears.ActionOnConditionSwitch(() => autoActions[i1].onBehaviourStart += () => tutoVideos[i1].Play(), 
                    () => Vector2.Distance(tutoVideos[i1].transform.position, player.transform.position) < 25f, 
                    () => autoActions[i1].onBehaviourStart = null));
            }

            //Condition
            foreach (var aa in r.GetGroup<AutoActions>("DistanceCondition"))
                aa.SetDistanceCondition(4.5f, player.gameObject);
            
            //Setup Tuto Tilemap
            Destroy(tileMapCollider.gameObject);
            var tMap = Instantiate(Gears.gears.tutoTileMap, grid.transform);
            noiseMapDraw.tilemap = tMap;

            if (tMap.TryGetComponent(out TilemapCollider2D col2D))
                tileMapCollider = col2D;

            SetCurrentObjective(() => r.GetRef<LevelsPortals>("Portal1").portalTaken, spawnHubPortal: false);
            objectiveInfoText.text = "Objective : Reach the portal";
        }

        #endregion
    }

    #endregion

    public void LoadHub()
    {
        Gears.level = 0;
        menuManager.CloseAllMenu();
        //Gears.gears.StartCoroutine(Gears.Wait(Gears.LoadAsyncScene("0", 1)));
        SceneManager.LoadScene(0);
    }

    public void LoadTuto()
    {
        Gears.level = 0;
        SceneManager.LoadScene(1);
    }

    #region Objective/Levels

    public void InfiniteMode()
    {
        switch (Random.Range(1, 4))
        {
            case 1 :
                SetHeightObjective(100 * infiniteModeDifficulty);
                break;
            case 2 :
                SetDistanceObjective(100 * infiniteModeDifficulty);
                break;
            case 3 :
                SetChunkListObjective((int) (2 * infiniteModeDifficulty), (int) 
                    Mathf.Clamp(2 * infiniteModeDifficulty * .5f, 2, Mathf.Infinity));
                break;
        }
        
        Gears.gameManager.noiseMapDraw.noiseMap.biomeSettings.noiseScale = Mathf.Clamp(.2f * infiniteModeDifficulty, .2f, .8f);
        blocksDmgMultiplier = 1 / infiniteModeDifficulty;
        
        levelFinished += i =>
        {
            infiniteModeDifficulty += .5f;
            levelFinished = null;
            ChangeSaveData(d => d.infiniteModeDifficulty = infiniteModeDifficulty);
        };
    }

    public void SetHeightObjective(float height)
    {
        SetCurrentObjective(() => player.transform.position.y >= height, 
            t => t.text = $"Go above {height} -> Height : {player.intPos2.y}");
        noiseMapDraw.mapGenerationCondition = (coord, worldCoord, noise) => worldCoord.y <= height;
    }
    
    public void SetDistanceObjective(float distance)
    {
        SetCurrentObjective(
            () => Vector2.Distance(Vector2.zero, new Vector2(player.intPos2.x, player.intPos2.y <= 0? 0 : player.intPos2.y)) >= distance, 
            t => t.text = $"<size=80%>reach {distance} distance -> distance : {Vector2.Distance(Vector2.zero, new Vector2(player.intPos2.x, player.intPos2.y <= 0? 0 : player.intPos2.y)):0}");
    }

    public void SetChunkListObjective(int range, int nbr)
    {
        if (nbr > range * 8) //each layer adds 8 possible chunks
        {
            Debug.LogWarning("/!\\ SetChunkListObjective : nbr too high /!\\");
            return;
        }
        
        var chunks = new List<Vector2Int>();

        for (int i = 0; i < nbr; i++)
        {
            var t = new Vector2Int(Random.Range(-range - 1, range + 1), Random.Range(-range - 1, range + 1));
            
            while (chunks.Contains(t))
                t = new Vector2Int(Random.Range(-range - 1, range + 1), Random.Range(-range - 1, range + 1));
            
            chunks.Add(t);
        }
        
        SetNext(0);
        
        void SetNext(int i)
        {
            //Debug.Log($"Set Next : {i} -> Chunk : {chunks[i]}");
            SetCurrentObjective(() => noiseMapDraw.currentChunk == chunks[i], 
                t => t.text = $"<size=70%>Go to chunk {chunks[i]} -> Chunk : {noiseMapDraw.currentChunk}", false, true, () =>
            {
                if (i + 2 >= chunks.Count)
                {
                    SetCurrentObjective(() => noiseMapDraw.currentChunk == chunks[i + 1], 
                        t => t.text = $"<size=70%>Go to chunk {chunks[i + 1]} -> Chunk : {noiseMapDraw.currentChunk}");
                }
                else
                    SetNext(i + 1);
            });
        }
    }
    
    public void SetCurrentObjective(Func<bool> condition, Action<TextMeshProUGUI> display = null, bool finalObjective = true, bool spawnHubPortal = true, Action onComplete = null)
    {
        StartCoroutine(Gears.ActionRepeatUntilCondition(() => display?.Invoke(objectiveInfoText), 
            condition, () =>
            {
                //Debug.Log("Objective Finished");
                Gears.gameManager.audioManager.PlaySound("Success");
           
                if (finalObjective) //Level Completed
                {
                    Destroy(Instantiate(objectiveVfx, player.transform.position + new Vector3(0, 5), 
                        Quaternion.Euler(0, 180, 0)), 10f);

                    if (spawnHubPortal)
                        SpawnHubPortal(player.intPos2 + new Vector2Int(player.lookLeft? -4 : 4, -1));
                    
                    objectiveInfoText.text = "<size=100%>Objective completed";

                    if (!currentSave.levelCompleted.Contains(Gears.level)) //Save Completion
                    {
                        var l = currentSave.levelCompleted.ToList();
                        l.Add(Gears.level);
                        ChangeSaveData(d => d.levelCompleted = l.ToArray());
                    }
                
                    levelFinished?.Invoke(Gears.level);
                }
            
                onComplete?.Invoke();
            }));
        
        /*currentObjective = StartCoroutine(Gears.Wait(new WaitUntil(condition), () =>
        {
            //Debug.Log("Objective Finished");
            Gears.gameManager.audioManager.PlaySound("Success");
           
            if (finalObjective) //Level Completed
            {
                Destroy(Instantiate(objectiveVfx, player.transform.position + new Vector3(0, 5), 
                    Quaternion.Euler(0, 180, 0)), 10f);

                SpawnHubPortal(player.intPos2 + new Vector2Int(0, 2));
                
                displayObjectiveInfo = null;
                objectiveInfoText.text = "<size=100%>Objective completed";

                //StartCoroutine(Gears.WaitFrames(60, () => menuManager.OpenMenu(endScreenMenu)));

                if (!currentSave.levelCompleted.Contains(Gears.gears.level)) //Save Completion
                {
                    var l = currentSave.levelCompleted.ToList();
                    l.Add(Gears.gears.level);
                    ChangeSaveData(d => d.levelCompleted = l.ToArray());
                }
                
                levelFinished?.Invoke(Gears.gears.level);
            }
            
            onComplete?.Invoke();
        }));*/
    }

    public void SpawnHubPortal(Vector2Int pos)
    {
        noiseMapDraw.CircleHole(pos, 5);
        var g = Instantiate(Gears.gears.pixelPortal, (Vector2) pos, quaternion.Euler(-90,0,0, 0), 
            Gears.instantiatedFolder);
        g.transform.eulerAngles = new Vector3(-90, 0);
        
        noiseMapDraw.CreateLine(new Vector2Int((int) g.transform.position.x, (int) g.transform.position.y) + new Vector2Int(0, -4), 
            2, noiseMapDraw.greyTile);

        var p = Gears.GetAllComponentInChilds<LevelsPortals>(g)[0];
        p.portalType = LevelsPortals.PortalType.HubPortal;
        p.getPos = false;
    }

    public void SetDefaultLevelSettings()
    {
        blocksDmgMultiplier = 1;
        Gears.gameManager.noiseMapDraw.SetDefaultBiomeSettings();
        noiseMapDraw.mapGenerationCondition = null;
    }

    #endregion

    #region Utility

    public static void RemainsParticle(Vector3 pos, Color color, int burstCount = 10)
    {
        var p2 = Instantiate(Gears.gears.tileDestructionPs, pos, Quaternion.identity, Gears.instantiatedFolder);

        if (burstCount != 10)
        {
            var burst = p2.emission.GetBurst(0);
            burst.count = burstCount;
            p2.emission.SetBurst(0, burst);
        }

        var mainModule = p2.main;
        mainModule.startColor = color;
        Destroy(p2.gameObject, mainModule.startLifetime.constantMax);
    }

    #region Save

    public void ManageSave()
    {
        if (currentSave != null)
            return;
        
        Gears.CreateGetFolder(Application.persistentDataPath);
        
        //Load Main Data
        Gears.LoadFile<SaveData>(mainSavePath(), data =>
        {
            Debug.Log("Save Found");
            LoadSave(data);
        }, () =>
        {
            Debug.Log("No Save Found");
            currentSave = new SaveData();
        });

        //Load Product Data
        Gears.LoadFile<ProductSave>(productSavePath(), data => productSave = data, () => productSave = new ProductSave());
    }

    public void LoadSave(SaveData saveData)
    {
        //Debug.Log($"Load Save : {saveData} -> LevelCompleted : {saveData.levelCompleted.Length}, infiniteModeDifficulty : {saveData.infiniteModeDifficulty}, Volume : {saveData.volume}, PosX : {saveData.posX}, PosY : {saveData.posY}");
        
        currentSave = saveData;
        
        infiniteModeDifficulty = saveData.infiniteModeDifficulty;
        audioManager.SetGlobalVolume(saveData.volume, false);
        volumeSlider.value = saveData.volume;
        Gears.spawnPos = new Vector2(saveData.posX, saveData.posY);

        if (string.IsNullOrEmpty(currentSave.currentSkin))
            currentSave.currentSkin = "skin1";
    }
    
    public void ChangeSaveData(Action<SaveData> action) //Save
    {
        action(currentSave);
        Gears.WriteToBinaryFile(mainSavePath(), currentSave);
    }
    
    public void ChangeProductSave(Action<ProductSave> action) //Save
    {
        action(productSave);
        Gears.WriteToBinaryFile(productSavePath(), productSave);
    }

    public void DeleteAllSave()
    {
        Gears.GetAllFile(f => Gears.DeleteFile(f), f => Debug.Log($"No Save Found : {f}"), 
            () => Debug.Log("All Saves Deleted"), mainSavePath(), productSavePath());
    }

    public void DeleteMainSave()
    {
        Gears.DeleteFile(mainSavePath(), () => menuManager.InfoMenu("Save Deleted"), () => menuManager.InfoMenu("No Save Found"));
    }

    #endregion

    #endregion
}

[Serializable]
public class SaveData
{
    public int[] levelCompleted = new int[0];
    public float infiniteModeDifficulty;
    public float volume = 1;

    public float posX;
    public float posY;

    public string currentSkin = "skin1";
}

[Serializable]
public class ProductSave
{
    public string[] productOwned = {"skin1"};
}
