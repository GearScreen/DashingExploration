using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Formatters.Binary;
using System.Text;
using TMPro;
//using Unity.Plastic.Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using Random = UnityEngine.Random;

public class Gears : MonoBehaviour
{
    public static Gears gears;
    
    [Header("Gears")]
    public bool hideCursorOnStart;
    
    public static Dictionary<Type, int> typeDict = new Dictionary<Type, int>
    {
        {typeof(GameObject), 0},
        {typeof(RaycastHit), 1},
        {typeof(Transform), 2},
    };
    
    public delegate void reDelegate<T>(ref T x);

    [Header("Gears Prefabs")]
    public Button button;
    public TextMeshProUGUI textPrefab;
    public AudioSource audioSourcePrefab;
    public SpriteRenderer spriteRenderer;
    public Image fadePanelPrefab;

    [Header("Exploration Game References")]
    public Material backGroundMaterial;
    public Material textureDisplayMat;
    public static Vector2 spawnPos;
    public static int level;
    public List<Pair<string, GameObject>> skins;

    public static Transform instantiatedFolder;
    public static ExplorationGameManager gameManager;

    [Header("Exploration Game Prefabs")]
    public GameObject bomb;
    public Bonus speedBonus;
    public Bonus jumpForceBonus;
    public Bonus bombLayerBonus;
    public GameObject ShrinePf;
    public GameObject pixelPortal;
    public Parallax bgParallax;
    public ParticleSystem tileDestructionPs;
    public ParticleSystem bombPs;
    public Image tempModImage;
    public RectTransform bombIcon;
    public RectTransform speedIcon;
    public RectTransform jumpIcon;
    public Tilemap tutoTileMap;
    public ReferenceHolder tutoObjects;
    public List<SpriteRenderer> cracks;

    void Awake()
    {
        if (gears == null)
        {
            gears = this;
            DontDestroyOnLoad(this);
        }
        else
        {
            if (!gears.button)
                gears.button = button;

            if (!gears.textPrefab)
                gears.textPrefab = textPrefab;

            Destroy(gameObject);
        }
    }
    
    void Start()
    {
        Cursor.visible = !hideCursorOnStart;
    }
    
    void Update()
    {
        
    }

    #region UseFullFunctions

    #region Childs

    public static List<GameObject> GetAllChilds(GameObject go, bool activeChildsOnly = false)
    {
        List<GameObject> allChilds = new List<GameObject>();

        for (int i = 0; i < go.transform.childCount; i++)
        {
            if (!activeChildsOnly || go.transform.GetChild(i).gameObject.activeSelf)
            {
                allChilds.Add(go.transform.GetChild(i).gameObject);

                if (go.transform.GetChild(i).childCount > 0)
                {
                    List<GameObject> g = GetAllChilds(go.transform.GetChild(i).gameObject);

                    foreach (var gj in g)
                    {
                        if (!allChilds.Contains(gj))
                        {
                            allChilds.Add(gj);
                        }
                    }
                }
            }
        }

        return allChilds;
    }

    public static List<T> GetAllComponentInChilds<T>(GameObject go, bool activeChildsOnly = false, bool useParent = false)
    {
        var componentList = new List<T>();
        var allChilds = GetAllChilds(go, activeChildsOnly);

        if (useParent && go.TryGetComponent(out T pComponent))
            componentList.Add(pComponent);

        foreach (var child in allChilds)
        {
            if (child.TryGetComponent(out T component))
                componentList.Add(component);
        }

        return componentList;
    }
    
    public static T TryGetComponentInChilds<T>(GameObject go, out T comp, bool activeChildsOnly = false, bool useParent = false) where T : class
    {
        var allChilds = GetAllChilds(go, activeChildsOnly);

        if (useParent && go.TryGetComponent(out T pComponent))
        {
            comp = pComponent;
            return pComponent;
        }

        foreach (var child in allChilds)
        {
            if (child.TryGetComponent(out T component))
            {
                comp = component;
                return component;
            }
        }

        comp = null;
        return null;
    }

    #endregion

    #region ScreenShot
    
    public void ScreenShot()
    {
        StartCoroutine(TakeSnapshot());
    }

    public IEnumerator TakeSnapshot()
    {
        yield return new WaitForEndOfFrame();

        // Take a screenshot.
        var texture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, true);
        texture.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
        texture.Apply();

        // Save the screenshot as a PNG file.
        WriteToBinaryFile(Application.persistentDataPath + "screenshot.jpg", texture.EncodeToJPG());

        //ES3.SaveImage(texture, Application.persistentDataPath + "screenshot.png");
    }

    #endregion

    #region BytesArray
    
    //Directory.Exists(filePath)
    //var folder = Directory.CreateDirectory("path/to/your/dir"); // returns a DirectoryInfo object
    //var file = File.Create("path/to/your/file"); // returns a FileInfo object
    
    public static byte[] ToByteArray(object source)
    {
        var formatter = new BinaryFormatter();
        using var stream = new MemoryStream();
        formatter.Serialize(stream, source);
        byte[] bytes = stream.ToArray();
        stream.Dispose();
        return bytes;
    }

    public static void WriteToBinaryFile(string filePath, object objectToWrite, FileMode fileMode = FileMode.Create)
    {
        //FileMode : https://learn.microsoft.com/fr-fr/dotnet/api/system.io.filemode?view=net-7.0
        using (Stream stream = File.Open(filePath, fileMode))
        {
            var binaryFormatter = new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter();
            binaryFormatter.Serialize(stream, objectToWrite);
        }
    }

    public static T ReadFromBinaryFile<T>(string filePath) where T : class
    {
        using Stream stream = File.Open(filePath, FileMode.Open);
        var binaryFormatter = new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter();
        return (T)binaryFormatter.Deserialize(stream);
    }

    public static DirectoryInfo CreateGetFolder(string path)
    {
        return !Directory.Exists(path) ? Directory.CreateDirectory(path) : new DirectoryInfo(path);
    }
    
    public static void DeleteFile(string path, Action onDelete = null, Action noSaveFound = null)
    {
        if (File.Exists(path))
        {
            onDelete?.Invoke();
            File.Delete(path);
        }
        else
            noSaveFound?.Invoke();
    }
    
    public static void LoadFile<T>(string path, Action<T> onFound, Action notFound) where T : class
    {
        if (File.Exists(path))
            onFound.Invoke(ReadFromBinaryFile<T>(path));
        else
            notFound?.Invoke();
    }
    
    public static void GetAllFile(Action<string> fileFound, Action<string> fileNotFound, Action onAllFileFound, params string[] paths)
    {
        var allFileFound = true;
        
        foreach (var path in paths)
        {
            if (File.Exists(path))
                fileFound?.Invoke(path);
            else
            {
                allFileFound = false;
                fileNotFound?.Invoke(path);
            }
        }
        
        if (allFileFound)
            onAllFileFound?.Invoke();
    }

    /*public static T DeserializeJson<T>(byte[] data) where T : class
    {
        using var stream = new MemoryStream(data);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        var cls = JsonSerializer.Create().Deserialize(reader, typeof(T)) as T;
        stream.Dispose();
        return cls;
    }

    public static byte[] SerializeJson<T>(T ob) where T : class
    {
        var json = JsonConvert.SerializeObject(ob);

        //var bytesAsString = Encoding.UTF8.GetString(bytes);
        //var person = JsonConvert.DeserializeObject<Person>(bytesAsString);

        return Encoding.ASCII.GetBytes(json);
    }*/

    #endregion

    #region Textures

    public static Texture2D LoadTexture(string filePath)
    {
        // Load a PNG or JPG file from disk to a Texture2D
        // Returns null if load fails

        Texture2D tex2D;
        byte[] fileData;

        if (File.Exists(filePath))
        {
            fileData = File.ReadAllBytes(filePath);
            //Debug.Log(fileData.Length);
            tex2D = new Texture2D(2, 2);

            // Load the imagedata into the texture (size is set automatically)
            // If data = readable -> return texture
            if (tex2D.LoadImage(fileData))
            {
                return tex2D;
            }
        }
        // Return null if load failed
        return null;
    }

    public static T CopyTexture<T>(T src) where T : Texture
    {
        switch (src)
        {
            case Texture2D texture2D:
                Texture2D copyTexture2D = new Texture2D(texture2D.width, texture2D.height);
                copyTexture2D.SetPixels(texture2D.GetPixels());
                copyTexture2D.Apply();
                return (T)(Texture)copyTexture2D;
            default:
                Debug.Log($"Type : {src.GetType()} Not Implemented");
                return null;
        }
    }
    
    //r.material.mainTextureScale = new Vector2(transform.lossyScale.x * 0.4f,transform.lossyScale.x * 0.4f);
    public static Texture2D zoomInTexture2D(Texture2D originalTexture, int zoomFactor) //Test
    {
        Debug.Log($"Zoom : {zoomFactor}");
        // Calculate the dimensions of the zoomed-in texture
        var width = originalTexture.width * zoomFactor;
        var height = originalTexture.height * zoomFactor;
        
        // Create a new texture to hold the zoomed-in image
        var zoomedTexture = new Texture2D(width, height);

        // Copy a portion of the original texture onto the zoomed texture
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                var origX = x / zoomFactor;
                var origY = y / zoomFactor;
                zoomedTexture.SetPixel(x, y, originalTexture.GetPixel(origX, origY));
            }
        }

        // Apply changes and return the zoomed texture
        zoomedTexture.Apply();
        return zoomedTexture;
    }

    public static Texture2D Texture2DLerp(Texture2D a, Texture2D b, float t)
    {
        if (a.width != b.width || a.height != b.height)
        {
            Debug.LogWarning($"/!\\ Texture2DLerp -> Textures must be the same size (a w : {a.width} h : {a.height} b w : {b.width} h : {b.height}) /!\\");
            return null;
        }

        var finalTex = new Texture2D(a.width, a.height);

        var colorA = a.GetPixels();
        var colorB = b.GetPixels();

        var finalColor = new Color[colorA.Count()];

        for (int i = 0; i < colorA.Count(); i++)
        {
            finalColor[i] = Color.Lerp(colorA[i], colorB[i], t);
        }
        
        finalTex.SetPixels(finalColor);
        finalTex.Apply();
        
        return finalTex;
    }

    public static Texture2D Texture2DMultiply(Texture2D a, Texture2D b)
    {
        if (a.width != b.width || a.height != b.height)
        {
            Debug.LogWarning($"/!\\ Texture2DMultiply -> Textures must be the same size (a w : {a.width} h : {a.height} b w : {b.width} h : {b.height}) /!\\");
            return null;
        }

        var finalTex = new Texture2D(a.width, a.height);

        var colorA = a.GetPixels();
        var colorB = b.GetPixels();

        var finalColor = new Color[colorA.Count()];

        for (int i = 0; i < colorA.Count(); i++)
        {
            finalColor[i] = colorA[i] * colorB[i];
        }
        
        finalTex.SetPixels(finalColor);
        finalTex.Apply();
        
        return finalTex;
    }

    public static void DisplayTexture2D(Texture2D texture2D, Material planeMat, Vector3 planePos, float planeSize)
    {
        if (!GameObject.CreatePrimitive(PrimitiveType.Plane).TryGetComponent(out Renderer renderer))
            return;

        renderer.material = planeMat;
        renderer.transform.rotation = Quaternion.Euler(90, 90, -90);
        renderer.transform.position = planePos;
        renderer.transform.localScale = new Vector3(planeSize, 0, planeSize);
        renderer.material.mainTexture = texture2D;
    }

    #endregion

    #region Indexs

    public static int GetIndex<T>(List<T> list, T value)
    {
        var index = 0;

        for (int i = 0; i < list.Count; i++)
            if (list[i].Equals(value))
                index = i;

        return index;
    }

    public static int[] FindAllIndex<T>(T[] array, Predicate<T> predicate)
    {
        var index = new List<int>();

        for (int i = 0; i < array.Length; i++)
            if (predicate(array[i]))
                index.Add(i);

        return index.ToArray();
    }

    #endregion

    #region Scenes

    public static void ReloadCurrentScene()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public static IEnumerator LoadAsyncScene(string sceneNameOrIndex, float secondsBeforeLoad, Action<AsyncOperation> loadingAction = null,
        Func<bool> conditionToActivateScene = null)
    {
        var asyncOperation = int.TryParse(sceneNameOrIndex, out var sceneIndex) ? SceneManager.LoadSceneAsync(sceneIndex) : 
            SceneManager.LoadSceneAsync(sceneNameOrIndex);

        if (asyncOperation == null)
            yield break;

        asyncOperation.allowSceneActivation = false;

        // Wait until the asynchronous scene fully loads
        while (!asyncOperation.isDone)
        {
            loadingAction?.Invoke(asyncOperation);

            // Check if the load has finished
            if (asyncOperation.progress > .8f)
            {
                if (conditionToActivateScene == null)
                    yield return LoadScene();
                else if (conditionToActivateScene())
                    yield return LoadScene();
            }

            yield return null;
        }

        IEnumerator LoadScene()
        {
            yield return new WaitForSeconds(secondsBeforeLoad);
            asyncOperation.allowSceneActivation = true;
        }
    }

    #endregion

    #region Circle

    public static void DrawCircle(Vector3 startPos, float radius, int nbrOfLine, Vector3 dir, float angle, Color color, bool zAxis)
    {
        var radSizePerLine = angle / nbrOfLine * Mathf.Deg2Rad;

        for (int i = 0; i < nbrOfLine; i++)
        {
            var startAngle = (360 - (Vector2.SignedAngle(new Vector2(dir.x, dir.z), new Vector2(-1, 0)) + 180) - angle / 2f) * Mathf.Deg2Rad;

            if (!zAxis)
            {
                startAngle = (360 - (Vector2.SignedAngle(new Vector2(dir.x, dir.y), new Vector2(1, 0)) + 180) - angle / 2f) * Mathf.Deg2Rad + Mathf.PI * 0.5f;
            }

            var radStart = startAngle + radSizePerLine * i;

            var circlePosStart = CirclePos(radius, radStart);

            var radEnd = radStart + radSizePerLine; //startAngle + radSizePerLine * (i + 1);

            var circlePosEnd = CirclePos(radius, radEnd);

            if (zAxis)
            {
                Debug.DrawLine(startPos + new Vector3(circlePosStart.x, 0, circlePosStart.y),
                    startPos + new Vector3(circlePosEnd.x, 0, circlePosEnd.y), color);
                //Debug.DrawLine(startPos + new Vector3(xEnd, 0, zEnd), startPos + new Vector3(xStart, 0, zStart), color);
            }
            else
            {
                Debug.DrawLine(startPos + new Vector3(0, circlePosStart.x, circlePosStart.y),
                    startPos + new Vector3(0, circlePosEnd.x, circlePosEnd.y), color);
            }
        }
    }

    public static void DrawCircle(Vector3 startPos, float radius, int nbrOfLine, Vector3 dir, float angle, Color color)
    {
        var radSizePerLine = angle / nbrOfLine * Mathf.Deg2Rad;

        var startAngle = (360 - (Vector2.SignedAngle(new Vector2(dir.x, dir.z), new Vector2(-1, 0)) + 180) - angle / 2f) * Mathf.Deg2Rad;

        for (int i = 0; i < nbrOfLine; i++)
        {
            var radStart = startAngle + radSizePerLine * i;

            var circlePosStart = CirclePos(radius, radStart);

            var radEnd = radStart + radSizePerLine; //startAngle + radSizePerLine * (i + 1);

            var circlePosEnd = CirclePos(radius, radEnd);

            Debug.DrawLine(startPos + new Vector3(circlePosStart.x, 0, circlePosStart.y),
                startPos + new Vector3(circlePosEnd.x, 0, circlePosEnd.y), color);
        }
    }

    public static Vector2 CirclePos(float radius, float radiant)
    {
        var x = Mathf.Cos(radiant) * radius;
        var z = Mathf.Sin(radiant) * radius;

        return new Vector2(x, z);
    }

    public static Vector2 CirclePos(float radius, float radiant, float radiantSin)
    {
        var x = Mathf.Cos(radiant) * radius;
        var z = Mathf.Sin(radiantSin) * radius;

        return new Vector2(x, z);
    }

    #endregion

    #region Mesh

    public static void UpdateMesh(Mesh mesh, Vector3[] vertices, int[] triangles)
    {
        mesh.Clear();
    
        mesh.vertices = vertices;
        mesh.triangles = triangles;
            
        mesh.RecalculateNormals();
    }
    
    public static Mesh CreatePlane(Mesh mesh, int meshX, int meshZ)
    {
        var vertices = new Vector3[(meshX + 1) * (meshZ + 1)];

        for (int i = 0, x = 0; x < meshZ + 1; x++)
        {
            for (int z = 0; z < meshX + 1; z++)
            {
                vertices[i] = new Vector3(x, 0, z);
                i++;
            }
        }
        
        var triangles = new int[meshX * meshZ * 6];

        int vert = 0;
        int tris = 0;

        for (int i = 0; i < meshZ; i++)
        {
            for (int j = 0; j < meshX; j++)
            {
                triangles[tris + 1] = vert + 0;
                triangles[tris + 0] = vert + meshX + 1;
                triangles[tris + 2] = vert + 1;
            
                triangles[tris + 4] = vert + 1;
                triangles[tris + 3] = vert + meshX + 1;
                triangles[tris + 5] = vert + meshX + 2;
            
                vert++;
                tris += 6;
            }

            vert++;
        }
        
        UpdateMesh(mesh, vertices, triangles);

        return mesh;
    }

    public static void SetUvs(Mesh mesh)
    {
        Vector2[] uvs = new Vector2[mesh.vertices.Length];

        for (int i = 0; i < uvs.Length; i++)
        {
            uvs[i] = new Vector2(mesh.vertices[i].x, mesh.vertices[i].z);
        }
        
        mesh.uv = uvs;
        //r.material.mainTextureScale = new Vector2(.1f, .1f);
    }

    #endregion

    public static GameObject FindClosest<T>(GameObject reference, T[] array, out GameObject clo, Func<GameObject, bool> additionalCondition = null)
    {
        GameObject retObject = null;
        var minDistance = Mathf.Infinity;

        GameObject[] gameObjects = null;

        switch (array)
        {
            case GameObject[] gos:
                gameObjects = gos;
                break;
            case RaycastHit[] hits:
                gameObjects = hits.Select(hit => hit.collider.gameObject).ToArray();
                break;
            case Transform[] transforms:
                gameObjects = ConvertListElements<Transform, GameObject>(transforms.ToList()).ToArray();
                break;
            default:
                Debug.Log($"FindClosest : Type {array[0].GetType()} Not Implemented");
                break;
        }

        for (int i = 0; i < gameObjects?.Length; i++)
        {
            if (additionalCondition == null || additionalCondition(gameObjects[i]))
            {
                var distance = Vector3.Distance(reference.transform.position, gameObjects[i].transform.position);

                if (distance < minDistance)
                {
                    minDistance = distance;
                    retObject = gameObjects[i];
                }
            }
        }

        //Debug.Log($"Find Closest : {retObject?.name}");
        clo = retObject;
        return retObject;
    }

    public static void SetMatOnObjectAndChild(GameObject gameObject, Material mat)
    {
        if (gameObject != null)
        {
            foreach (var mesh in GetAllComponentInChilds<MeshRenderer>(gameObject, useParent: true))
            {
                mesh.material = mat;
            }
        }
        else
        {
            Debug.LogWarning("SetMatOnObjectAndChild : gameObject was null /!\\");
        }
    }

    public static Action<T> SetInvocationList<T>(IEnumerable<Action<T>> listDelegate)
    {
        Action<T> action = t => { };

        foreach (var dDelegate in listDelegate)
        {
            action += dDelegate;
        }

        return action;
    }

    public static bool IsNullOrDefault<T>(T item)
    {
        return Equals(item, default(T));
    }

    #region Conversions

    public static T ConvertVector2To<T>(Vector2 v)
    {
        switch (typeof(T))
        {
            case { } g when g == typeof(Vector3):
                var vector3 = new Vector3(v.x, 0, v.y);
                return (T)(object)vector3;
        }

        throw new NotImplementedException($"{typeof(T)} -> Not Implemented in ConvertVector2To");
    }

    public static T ConvertVector3To<T>(Vector3 v, bool z = true)
    {
        switch (typeof(T))
        {
            case { } g when g == typeof(Vector2):
                var vector2 = new Vector2(v.x, z? v.z : v.y);
                return (T)(object)vector2;
        }

        throw new NotImplementedException($"{typeof(T)} -> Not Implemented in ConvertVector3To");
    }
    
    public static int ConvertBoolToInt(bool b)
    {
        return b ? 1 : 0;
    }

    public static bool CanSee(GameObject go, GameObject targetGo, Vector3 origin, Vector3 direction, float maxDistance = 5f)
    {
        var output = GetElementCondition(RemoveAllCondition(Physics.RaycastAll(origin, direction, maxDistance).ToList(),
                    hit => hit.transform.IsChildOf(go.transform) || hit.collider.gameObject == go),
                p => p.value1 == 0 && (p.value2.collider.gameObject == targetGo ||
                                       p.value2.collider.transform.IsChildOf(targetGo.transform)))?.value2.collider.gameObject;

        return output != null && (output == targetGo || output.transform.IsChildOf(targetGo.transform));
    }

    public static bool InFront(GameObject go, GameObject target)
    {
        var dir = target.transform.position - go.transform.position;
        return Vector3.Angle(new Vector3(go.transform.forward.x, 0, go.transform.forward.z), new Vector3(dir.normalized.x, 0, dir.normalized.z)) < 90;
    }

    public static bool OnRightSide(GameObject go, GameObject target)
    {
        return Vector3.Angle(go.transform.right, target.transform.position - go.transform.position) < 90f;
    }

    public static Vector3 Parabola(Vector3 start, Vector3 end, float height, float t)
    {
        Func<float, float> f = x => -4 * height * x * x + 4 * height * x;

        var mid = Vector3.Lerp(start, end, t);

        return new Vector3(mid.x, f(t) + Mathf.Lerp(start.y, end.y, t), mid.z);
    }

    public static Vector2 Parabola(Vector2 start, Vector2 end, float height, float t)
    {
        Func<float, float> f = x => -4 * height * x * x + 4 * height * x;

        var mid = Vector2.Lerp(start, end, t);

        return new Vector2(mid.x, f(t) + Mathf.Lerp(start.y, end.y, t));
    }

    public static List<T1> GetListPairValue1<T1, T2>(List<Pair<T1, T2>> list)
    {
        return list.Select(element => element.value1).ToList();
    }

    public static List<T2> GetListPairValue2<T1, T2>(List<Pair<T1, T2>> list)
    {
        return list.Select(element => element.value2).ToList();
    }

    #endregion

    #region Dictionary

    public static Dictionary<T1, T2> DictionaryAddCheck<T1, T2>(Dictionary<T1, T2> dictionary, T1 key, T2 value, bool checkValue = false,
        Func<T1, T2, bool> additionalCondition = null, Action<T1, T2> onSuccess = null)
    {
        if (dictionary == null)
            dictionary = new Dictionary<T1, T2>();

        Func<bool> f = () => dictionary.ContainsKey(key);

        if (checkValue)
            f += () => dictionary.ContainsValue(value);

        if (!f() && additionalCondition(key, value))
        {
            //Debug.Log($"Add -> Key {key}, Value : {value} | {additionalCondition(key, value)}");
            onSuccess?.Invoke(key, value);
            dictionary.Add(key, value);
        }

        return dictionary;
    }

    public static void CheckAdd<T1, T2>(ref Dictionary<T1, T2> dictionary, T1 key, T2 value)
    {
        if (dictionary.ContainsKey(key))
            dictionary[key] = value;
        else
            dictionary.Add(key, value);
    }

    public static Dictionary<T1, T2> DictionaryCompareRemoveKey<T1, T2>(Dictionary<T1, T2> dictionary, IEnumerable<T1> compare, 
        Func<T1, bool> exception = null, Action<T1, T2> onRemove = null) where T2 : class
    {
        if (dictionary == null)
        {
            Debug.LogWarning("Dictionary is null");
            return null;
        }

        for (int i = 0; i < dictionary.Count; i++)
        {
            var key = dictionary.Keys.ToList()[i];

            if (!compare.Contains(key) && !exception(key))
            {
                onRemove?.Invoke(key, dictionary[key]);
                dictionary.Remove(key);
            }
        }

        return dictionary;
    }

    public static void AddUpdateValue<T1, T2>(Dictionary<T1, T2> dictionary, T1 key, Func<bool, T2> getValue)
    {
        if (dictionary.ContainsKey(key))
            dictionary[key] = getValue(true);
        else
            dictionary.Add(key, getValue(false));
    }
    
    #endregion

    #region List

    public static List<T> GetAllComponentsInList<T>(IEnumerable<GameObject> list)
    {
        var cList = new List<T>();

        foreach (var gameObject in list)
            if (gameObject.TryGetComponent(out T c))
                cList.Add(c);

        return cList;
    }

    public static List<GameObject> GetAllGoWithComponentInList<T>(IEnumerable<GameObject> gameObjects)
    {
        var rGo = new List<GameObject>();

        foreach (var gameObject in gameObjects)
        {
            if (gameObject.TryGetComponent(out T c))
            {
                rGo.Add(gameObject);
            }
        }

        return rGo;
    }

    public static List<T1> CastListElements<T1, T2>(IEnumerable<T2> startList)
    {
        var list = new List<T1>();

        if (typeof(T2).IsAssignableFrom(typeof(T1)))
        {
            foreach (var element in startList)
            {
                if (element is T1 ele)
                    list.Add(ele);
            }
        }
        else
        {
            Debug.LogWarning($"{typeof(T2)} Can't be casted to type : {typeof(T1)}");
            return null;
        }

        return list;
    }

    public static List<T2> ConvertListElements<T1, T2>(List<T1> startList) where T2 : class //Supports RayCastHits -> GameObjects, Transform -> GameObject
    {
        var list = new List<T2>();

        Func<T1, T2> convertOperation = null;

        switch (startList, typeDict[typeof(T2)])
         {
             case (List<RaycastHit> rayCastHits, 0) :
                 convertOperation = arg =>
                 {
                     if (arg is RaycastHit r && r.collider.gameObject is T2 t)
                         return t;

                     return null;
                 };
            break;
             case (List<Transform> transforms, 0) :
                 convertOperation = arg =>
                 {
                     if (arg is Transform trans && trans.gameObject is T2 t)
                         return t;

                     return null;
                 };
            break;
            default:
                 Debug.LogWarning($"Type : {typeof(T1)} to Type : {typeof(T2)} is not supported /!\\");
            break;
        }

        if (convertOperation != null)
            list.AddRange(startList.Select(element => convertOperation(element)));

        return list;
    }

    public static bool ListContainCondition<T>(List<T> list, Func<T, bool> f)
    {
        return list.Any(f);
    }

    public static List<T1> RemoveAllCondition<T1>(List<T1> list, Func<T1, bool> condition, Action<T1> onRemove = null)
    {
        Remove(0);

        void Remove(int start)
        {
            for (var i = start; i < list.Count; i++)
            {
                if (condition == null || !condition(list[i])) 
                    continue;
                onRemove?.Invoke(list[i]);
                list.RemoveAt(i);
                Remove(i);
            }
        }

        return list;
    }
    
    public static Pair<int, T1> GetElementCondition<T1>(List<T1> list, Func<Pair<int, T1>, bool> condition)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (condition(new Pair<int, T1>(i, list[i])))
            {
                return new Pair<int, T1>(i, list[i]);
            }
        }

        return null;
    }
    
    public static IEnumerable<T1> RemoveAllConditionT<T1>(IEnumerable<T1> list, Func<T1, bool> condition)
    {
        return list.Where(t => !condition(t));
    }

    public static List<T1> SortByClosestTo<T1>(GameObject goRef, List<T1> list) where T1 : struct //Support : RaycastHit
    {
        var distanceList = new List<float>();

        var finalList = new List<T1>();

        Action<T1> getDistanceMethod = null;

        switch (list) //define method to get distance between object and reference GameObject based on type
        {
            case List<RaycastHit> t:
                getDistanceMethod = obj =>
                {
                    if (obj is RaycastHit raycastHit)
                    {
                        distanceList.Add(Vector3.Distance(raycastHit.point, goRef.transform.position));
                    }
                };
                break;
        }

        foreach (var element in list) //Get distances between object and reference GameObject
        {
            getDistanceMethod?.Invoke(element);
        }

        for (int i = 0; i < distanceList.Count; i++)
        {
            var pair = GetSmallestValue(distanceList);
            if (pair != null)
            {
                var index = pair.value1;
                finalList.Add(list[index]);
                distanceList.RemoveAt(index);
            }
        }

        return finalList;
    }

    public static Pair<int, T1> GetSmallestValue<T1>(List<T1> list) where T1 : struct
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (list.AsQueryable().Min().Equals(list[i]))
            {
                return new Pair<int, T1>(i, list[i]);
            }
        }

        return null;
    }

    public static Vector3 FindLowest(IEnumerable<Vector3> enumerable)
    {
        var lowest = new Vector3(0, Mathf.Infinity);
        
        foreach (var v in enumerable)
        {
            if (v.y < lowest.y)
                lowest = v;
        }

        return lowest;
    }
    
    public static Vector2 FindLowest(IEnumerable<Vector2> enumerable)
    {
        var lowest = new Vector2(0, Mathf.Infinity);
        
        foreach (var v in enumerable)
        {
            if (v.y < lowest.y)
                lowest = v;
        }

        return lowest;
    }
    
    public static Vector3 FindHighest(IEnumerable<Vector3> enumerable)
    {
        var highest = new Vector3(0, -Mathf.Infinity);
        
        foreach (var v in enumerable)
        {
            if (v.y > highest.y)
                highest = v;
        }

        return highest;
    }

    public static List<T2> GetPropertyList<T1, T2>(IEnumerable<T1> enumerable, Func<T1, T2> getPropertyOperation)
    {
        return enumerable.Select(getPropertyOperation).ToList();
    }

    #endregion

    #region Math

    public static float Map(float value, float low1, float high1, float low2, float high2)
    {
        return low2 + (high2 - low2) * ((value - low1) / (high1 - low1)); //low2 + (value - low1) * (high2 - low2) / (high1 - low1)
    }
    
    public static float Maximize(float value, float maxRange, float maxValue, bool keepValue = true)
    {
        return value >= maxRange ? maxValue : keepValue? value : 0;
    }
    
    public static int Maximize(int value, int maxRange, int maxValue, bool keepValue = true)
    {
        return value >= maxRange ? maxValue : keepValue? value : 0;
    }
    
    public static float Minimize(float value, float minRange, float minValue, bool keepValue = true)
    {
        return value <= minRange ? minValue : keepValue? value : 0;
    }
    
    public static int Minimize(int value, int minRange, int minValue, bool keepValue = true)
    {
        return value <= minRange ? minValue : keepValue? value : 0;
    }

    public static float MaximizeLowHigh(float value, float maxRange, float maxValue, float minRange, float minValue, bool keepValue = true)
    {
        if (value >= maxRange)
            return maxValue;
        
        return value <= minRange ? minValue : keepValue? value : 0;
    }

    public static float GapClamp(float value, float minValue, float minClamp, float maxClamp, float maxValue)
    {
        if (minClamp < value && value < maxClamp) //Value in Gap
        {
            if (value >= Mathf.Lerp(minClamp, maxClamp, .5f))
                return maxClamp;
            
            return minClamp;
        }

        return value > maxValue? maxValue : value < minValue? minValue : value;
    }

    public static float Average(List<float> values)
    {
        return values.Sum() / values.Count;
    }

    public static float RoundToClosest(float value, List<float> checkValues)
    {
        var result = 0f;
        var maxDiff = float.PositiveInfinity;

        foreach (var checkValue in checkValues)
        {
            var diff = Mathf.Abs(checkValue - value);
            
            if (diff < maxDiff)
            {
                result = checkValue;
                maxDiff = diff;
            }
        }

        return result;
    }

    public static T1 WeightRandom<T1, T2>(List<T2> list, Func<T2, int> getWeightMethod, Func<T2, T1> getElementMethod) where T1 : class
    {
        List<Pair<int, T1>> weights = new List<Pair<int, T1>>();
        int weightSum = 0;
        T1 elementPiked = null;

        foreach (var element in list)
        {
            weights.Add(new Pair<int, T1>(getWeightMethod(element), getElementMethod(element)));
            weightSum += getWeightMethod(element);
        }

        int randomWeight = Random.Range(1, weightSum + 1);
        int lastValue = 0;

        foreach (var weight in weights)
        {
            if (lastValue < randomWeight && randomWeight <= weight.value1 + lastValue)
            {
                elementPiked = weight.value2;
                break;
            }
            
            lastValue += weight.value1;
        }

        return elementPiked;
    }
    
    #endregion

    public static void IsClass<T>(object o, Action<T> onComplete)
    {
        if (o is T cast)
            onComplete?.Invoke(cast);
    }

    public static RectTransform GetRectTransform(GameObject obj)
    {
        return obj.TryGetComponent(out RectTransform rectTransform) ? rectTransform : null;
    }
    
    public static Quaternion LookRotation(GameObject go, Vector2 vector2)
    {
        var targetDir = new Vector3(vector2.x - go.transform.position.x, go.transform.position.y, vector2.y - go.transform.position.z);

        return new Quaternion(go.transform.rotation.x, Quaternion.LookRotation(targetDir).y, go.transform.rotation.z, Quaternion.LookRotation(targetDir).w);
    }

    #endregion

    #region IEnumerator

    public static IEnumerator FadeDuration(object obj, Color start, Color end, float duration, bool setActiveFalse = true,
        bool useDefaultColorAsEnd = false, bool fadeChild = false, Action onComplete = null, Action additionalAction = null)
    {
        var go = obj switch
        {
            Component compo => compo.gameObject,
            GameObject g => g,
            _ => null
        };

        if (fadeChild && go != null)
            foreach (var child in GetAllChilds(go))
            {
                gears.StartCoroutine(FadeDuration(child, start, end, duration, setActiveFalse, useDefaultColorAsEnd)); 
            }
        
        go?.SetActive(true);

        switch (obj) //Find what to Fade
        {
            case GameObject gameObject:
                gameObject.SetActive(true);
                
                if (gameObject.TryGetComponent(out TextMeshProUGUI textMeshPro))
                {
                    yield return ManageColor(textMeshPro, textMeshPro.color, color => textMeshPro.color = color);
                }
                else if (gameObject.TryGetComponent(out Image image))
                {
                    yield return ManageColor(image, image.color, color => image.color = color);
                }
                else if (gameObject.TryGetComponent(out RawImage rawImage))
                {
                    yield return ManageColor(rawImage, rawImage.color, color => rawImage.color = color);
                }
                else if (gameObject.TryGetComponent(out SpriteRenderer spriteRenderer))
                {
                    yield return ManageColor(spriteRenderer, spriteRenderer.color, color => spriteRenderer.color = color);
                }
                else
                    Debug.LogWarning(new StringBuilder("no implemented component found").ToString());
                
                if (setActiveFalse) 
                    gameObject.SetActive(false);
                break;
            case TextMeshProUGUI text:
                yield return ManageColor(text, text.color, color => text.color = color);
                break;
            case Image image:
                yield return ManageColor(image, image.color, color => image.color = color);
                break;
            default:
                Debug.LogWarning(new StringBuilder(obj.GetType() + " not implemented").ToString());
                break;
        }

        if (setActiveFalse)
            go?.SetActive(false);
        
        onComplete?.Invoke();
        
        IEnumerator ManageColor(object o, Color getColor, Action<Color> setColor)
        {
            if (useDefaultColorAsEnd)
                end = getColor;
            
            setColor(start);

            yield return ActionDuration(progress =>
            {
                if (o != null) 
                    setColor(Color.Lerp(start, end, progress));
                additionalAction?.Invoke();
            }, duration);
            
            if (o != null) 
                setColor(end);
        }
    }

    public void ChangeObjectsColorDuration(GameObject[] objects, Color[] startColor, Color[] endColor, float[] duration, bool setActiveFalse = false, 
        bool useSameStartColor = false, bool useSameEndColor = false, bool useSameDuration = false, bool useDefaultColorAsEnd = false)
    {
        for (int i = 0; i < objects.Length; i++)
        {
            StartCoroutine(FadeDuration(objects[i], startColor[useSameStartColor? 0 : i], endColor[useSameEndColor? 0 : i], 
                duration[useSameDuration? 0 : i], setActiveFalse, useDefaultColorAsEnd));
        }
    }

    public void FadeObjectsOneByOne(object[] objs, Color start, Color end, float duration, bool setActiveFalse = true)
    {
        var index = 0;

        FadeLoop(index, out index);

        void FadeLoop(int index1, out int index2)
        {
            if (index1 < objs.Length)
            {
                switch (objs[index1])
                {
                    case Image image:
                        StartCoroutine(FadeDuration(image, start, end, duration, setActiveFalse, onComplete: () => FadeLoop(index1, out index1)));
                        break;
                    default:
                        Debug.LogWarning(new StringBuilder(objs[0].GetType() + " not implemented").ToString());
                        break;
                }
            }

            index1++;
            index2 = index1;
        }
    }

    public void FadeObjectsDiff(object[] objs, Color start, Color end, float duration, float multiplier, bool setActiveFalse = true)
    {
        for (int i = 0; i < objs.Length; i++)
        {
            //Debug.Log(duration + (duration * multiplier - duration) * i + " index : " + i);
            StartCoroutine(FadeDuration(objs[i], start, end, duration + (duration * multiplier - duration) * i, setActiveFalse));
        }
    }
    
    public static IEnumerator MoveToDuration(Transform transform, Vector3 startPos, Vector3 endPos, float duration, bool localPosition = false, 
        Action onComplete = null)
    {
        //Debug.Log($"{transform.name} MoveTo -> StartPos : {startPos} endPos : {endPos} Duration : {duration}");

        transform.gameObject.SetActive(true);

        Action<Vector3> setPos;

        if (localPosition)
            setPos = v => transform.localPosition = v;
        else
            setPos = v => transform.position = v;

        setPos.Invoke(startPos);

        yield return ActionDuration(p =>
        {
            if (transform)
                setPos(Vector3.Lerp(startPos, endPos, p));
        }, duration);

        if (transform)
            setPos.Invoke(endPos);

        onComplete?.Invoke();
    }

    public static IEnumerator ScaleToDuration(Transform transform, Vector3 startScale, Vector3 endScale, float duration, Action onComplete = null)
    {
        //Debug.Log($"{transform.name} ScaleTo -> StartPos : {startScale} endPos : {endScale} Duration : {duration}");

        transform.gameObject.SetActive(true);
        transform.localScale = startScale;
        
        yield return StopOnCondition(ActionDuration(
            p => transform.localScale = Vector3.Lerp(startScale, endScale, p), duration), () => !transform);

        if (transform)
            transform.localScale = endScale;

        onComplete?.Invoke();
    }

    public static IEnumerator RotateToDuration(Transform transform, Quaternion startRotation, Quaternion endRotation, float duration, Action onComplete = null)
    {
        //Debug.Log($"{transform.name} Rotate to -> startRotation : {startRotation} endRotation : {endRotation} Duration : {duration}");

        transform.gameObject.SetActive(true);
        transform.rotation = startRotation;

        yield return StopOnCondition(ActionDuration(
            p => transform.rotation = Quaternion.Lerp(startRotation, endRotation, p), duration), () => !transform);

        if (transform)
            transform.rotation = endRotation;

        onComplete?.Invoke();
    }

    public static IEnumerator Rotate(GameObject go, Quaternion targetRot, float rotationSpeed, Action onComplete = null)
    {
        var q = go.transform.rotation;
        var progress = 0f;
        var inc = 0.01f;
        var speedInc = inc * rotationSpeed;

        for (int i = 0; i < 1 / (inc * rotationSpeed); i++)
        {
            progress += speedInc;
            go.transform.rotation = Quaternion.Slerp(q, targetRot, progress);
            yield return null;
        }

        go.transform.rotation = targetRot;
        onComplete?.Invoke();
    }

    public static IEnumerator RotateUntil(GameObject go, Func<Quaternion> getQuaternion, float rotationSpeed, Action onComplete = null)
    {
        while (go.transform)
        {
            yield return null;
        }
    }

    public static IEnumerator Wait(IEnumerator instruction, Action onComplete, bool waitEndOfFrame = false)
    {
        if (waitEndOfFrame)
            yield return new WaitForEndOfFrame();

        yield return instruction;

        onComplete.Invoke();
    }
    
    public static IEnumerator StopOnCondition(IEnumerator instruction, Func<bool> condition, Action onStop = null)
    {
        while (!condition())
            yield return instruction;

        onStop?.Invoke();
    }
    
    public static IEnumerator WaitForFixedUpdate(Action onComplete)
    {
        yield return new WaitForFixedUpdate();
        
        onComplete?.Invoke();
    }

    public static IEnumerator WaitFor(float duration)
    {
        yield return new WaitForSeconds(duration);
    }

    public static IEnumerator WaitForCondition(Func<bool> condition)
    {
        while (!condition())
            yield return null;
    }

    public static IEnumerator WaitFrames(int frames, Action onComplete = null)
    {
        for (int i = 0; i < frames; i++)
        {
            yield return null;
        }

        onComplete?.Invoke();
    }

    public static IEnumerator ActionFrames(int frames, Action<int> action, Action onComplete = null)
    {
        for (int i = 0; i < frames; i++)
        {
            action?.Invoke(i);
            yield return null;
        }

        onComplete?.Invoke();
    }

    public static IEnumerator ActionDuration(Action<float> action, float duration, Action onComplete = null)
    {
        for (float t = 0f; t <= duration; t += Time.unscaledDeltaTime)
        {
            var progress = t / duration;

            action?.Invoke(progress);

            yield return null;
        }

        onComplete?.Invoke();
    }

    public static IEnumerator ActionRepeatUntilCondition(Action action, Func<bool> condition, Action onComplete = null)
    {
        while (!condition())
        {
            action?.Invoke();

            yield return null;
        }

        onComplete?.Invoke();
    }

    public static IEnumerator ActionOnCondition(Action action, Func<bool> condition, Action onConditionFalse = null)
    {
        while (true)
        {
            if (condition())
                action?.Invoke();
            else
                onConditionFalse?.Invoke();
            
            yield return null;
        }
    }
    
    public static IEnumerator ActionOnConditionSwitch(Action action, Func<bool> condition, Action onConditionFalse = null)
    {
        var b = true;
        
        while (true)
        {
            if (condition() && b)
            {
                b = false;
                action?.Invoke();
            }
            else if (!condition() && !b)
            {
                b = true;
                onConditionFalse?.Invoke();
            }

            yield return null;
        }
    }

    public static IEnumerator ActionRepeat(Action action, float duration, bool frame = false, Action onComplete = null) //TODO : Finish
    {
        var time = 0f;

        Action method = () =>
        {
            time += Time.unscaledDeltaTime;

            if (!(time >= duration))
                return;
            action?.Invoke();
            time = 0;
        };

        if (duration <= 0)
            method = () => action?.Invoke();

        while (true)
        {
            method.Invoke();

            yield return null;
        }

        //onComplete?.Invoke();
    }

    public static void MultipleCoroutine(MonoBehaviour holder, Action onComplete, params IEnumerator[] instructions)
    {
        var coroutines = new List<Coroutine>();

        for (int i = 0; i < instructions.Count(); i++)
        {
            //var i1 = i;
            
            coroutines.Add(holder.StartCoroutine(Wait(instructions[i], () =>
            {
                foreach (var coroutine in coroutines)
                    holder.StopCoroutine(coroutine);
                
                //Debug.Log($"Multiple Coroutine Completed : {i1}");
                onComplete();
            })));
        }
    }

    #endregion

    #region MouseFunctions
    public static bool IsMouseOver_UiIgnore()
    {
        PointerEventData pointerEventData = new PointerEventData(EventSystem.current);
        pointerEventData.position = Input.mousePosition;

        List<RaycastResult> raycastResults = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointerEventData, raycastResults);

        for (int i = 0; i < raycastResults.Count; i++)
        {
            if (raycastResults[i].gameObject.TryGetComponent(out IgnoreMouseOver t))
            {
                raycastResults.RemoveAt(i);
                i--;
            }
        }

        return raycastResults.Count > 0;
    }

    public static bool IsMouseOver() //if the mouse is over any object
    {
        PointerEventData pointerEventData = new PointerEventData(EventSystem.current);
        pointerEventData.position = Input.mousePosition;

        List<RaycastResult> raycastResults = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointerEventData, raycastResults);

        return raycastResults.Count > 0;
    }

    public static bool MouseOverGameObject(GameObject go) //Is the mouse over a specific object
    {
        PointerEventData pointerEventData = new PointerEventData(EventSystem.current);
        pointerEventData.position = Input.mousePosition;

        List<RaycastResult> raycastResults = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointerEventData, raycastResults);

        return Array.Find(raycastResults.ToArray(), result => result.gameObject == go).gameObject != null;
    }

    public static GameObject ObjectUnderCursor() //Return the object under the mouse
    {
        PointerEventData pointerEventData = new PointerEventData(EventSystem.current);
        pointerEventData.position = Input.mousePosition;

        List<RaycastResult> raycastResults = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointerEventData, raycastResults);

        if (raycastResults.Capacity == 0)
        {
            return null;
        }
        //Debug.Log(raycastResults[0].gameObject);
        return raycastResults[0].gameObject;
    }

    #endregion
}

public class TabSelection
{
    public List<TMP_InputField> inputFieldsMap = new List<TMP_InputField>();
    public int currentInputFieldIndex;
    public void Tick()
    {
        if (!Input.GetButtonDown("Tab") || inputFieldsMap.Count <= 0)
            return;

        if (currentInputFieldIndex + 1 >= inputFieldsMap.Count)
        {
            inputFieldsMap[0].Select();
            currentInputFieldIndex = 0;
        }
        else
        {
            inputFieldsMap[currentInputFieldIndex + 1].Select();
            currentInputFieldIndex++;
        }
    }

    public void SetCurrentInputsFields(List<TMP_InputField> inputFields)
    {
        if (inputFieldsMap.Count > 0)
            foreach (var inputField in inputFields)
                inputField.onSelect.RemoveListener(s => SetIndexOnSelect(inputField));

        if (inputFields != null && inputFields.Count > 0)
        {
            inputFieldsMap = inputFields;
            currentInputFieldIndex = 0;

            foreach (var inputField in inputFieldsMap)
                inputField.onSelect.AddListener(s => SetIndexOnSelect(inputField));

            Gears.gears.StartCoroutine(Gears.WaitFrames(1, inputFieldsMap[0].Select)); //Have to wait 1 frame

            //Debug.Log($"{inputFieldsMap[0].name} Selected");
            //Debug.Log($"Nbr of Input Fields : {inputFields.Count}, menu -> {inputFieldsMap[0].transform.parent.name}");
        }
        else
            inputFieldsMap = new List<TMP_InputField>();

        void SetIndexOnSelect(TMP_InputField inputField)
        {
            currentInputFieldIndex = Gears.GetIndex(inputFieldsMap, inputField);
        }
    }
}

[Serializable]
public class MenuManager
{
    public TabSelection tabSelection;
    
    [Header("Menus")]
    public List<Menu> menus = new List<Menu>();
    [HideInInspector] public Menu currentMenu;
    [HideInInspector] public bool menuing;

    public Button backButton;
    public TextMeshProUGUI backText;

    public Action<bool> anyMenuOpened;

    [Header("ErrorManager")]
    public TextMeshProUGUI errorFeedBack;
    
    [Header("Loading")]
    public RectTransform loadingIcon;
    [HideInInspector] public bool loaded;

    [Header("Confirm Menu")] 
    public RectTransform confirmMenu;
    public TextMeshProUGUI confirmText;
    public Button yesButton, noButton, okButton;

    public void Setup()
    {
        okButton?.onClick.AddListener(() => confirmMenu.gameObject.SetActive(false));
    }

    public void Tick()
    {
        tabSelection?.Tick();

        if (Input.GetButtonDown("Enter")) //Submit
            currentMenu.enterAction?.Invoke();
    }

    public void OpenMenu(int index, bool checkForInputField = false, Action onComplete = null)
    {
        var menu = menus[index];
        
        if (menu == null)
            return;
        
        if (currentMenu?.menuPanel != null)
        {
            currentMenu.menuPanel.gameObject?.SetActive(false);
            errorFeedBack?.gameObject.SetActive(false);
            currentMenu.onMenuClose?.Invoke();
        }

        currentMenu = menu;
        menuing = true;

        if (menu.backButtonAction != null) //Manage Back Button
        {
            backButton.transform.SetParent(menu.menuPanel);
            
            if (menu.backButtonPos != Vector2.zero) 
                backButton.transform.localPosition = new Vector3(menu.backButtonPos.x, menu.backButtonPos.y);
            
            backButton.gameObject.SetActive(true);
            backButton.onClick.RemoveAllListeners();
            backButton.onClick.AddListener(() => menu.backButtonAction?.Invoke());

            if (backText)
                backText.text = !string.IsNullOrEmpty(menu.backButtonText) ? menu.backButtonText : "<- Back";
        }
        else
            backButton?.gameObject.SetActive(false);

        if (checkForInputField)
            tabSelection?.SetCurrentInputsFields(Gears.GetAllComponentInChilds<TMP_InputField>(menu.menuPanel.gameObject, useParent: true));
        
        menu.onMenuOpen?.Invoke();
        
        anyMenuOpened?.Invoke(true);
        menu.menuPanel.gameObject.SetActive(true);
        onComplete?.Invoke(); //Wait 1 frame?
    }

    public void CloseMenu(RectTransform menu, Action onComplete = null)
    {
        menuing = false;
        menu.gameObject.SetActive(false);
        onComplete?.Invoke();
    }

    public void ErrorFeedBack(string text, Vector2 pos, Action additionalAction = null)
    {
        additionalAction?.Invoke();
        Gears.gears.StopAllCoroutines();

        errorFeedBack.color = Color.red;

        if (currentMenu != null) 
            errorFeedBack.transform.SetParent(currentMenu.menuPanel);
        
        errorFeedBack.text = text;
        errorFeedBack.transform.localPosition = pos;

        errorFeedBack.gameObject.SetActive(true);

        Gears.gears.StartCoroutine(Gears.FadeDuration(errorFeedBack, errorFeedBack.color,  //Fade
            new Color(errorFeedBack.color.r, errorFeedBack.color.g, errorFeedBack.color.b, 0), 3f));

        //Debug.Log($"Error feedback : {text}");
    }

    public void StartLoadingIcon()
    {
        loadingIcon.SetParent(currentMenu.menuPanel);
        loaded = false;
        loadingIcon.gameObject.SetActive(true);
        Gears.gears.StartCoroutine(Gears.ActionRepeatUntilCondition(() => loadingIcon.Rotate(new Vector3(0, 0, 2), Space.Self),
            () => loaded, () => Gears.gears.StartCoroutine(Gears.FadeDuration(loadingIcon.gameObject, Color.white,
                Color.clear, 1f, additionalAction: () => loadingIcon.Rotate(new Vector3(0, 0, 2), Space.Self)))));
    }

    public void InfoMenu(string text, bool confirm = false)
    {
        okButton.gameObject.SetActive(!confirm);
        
        yesButton.gameObject.SetActive(confirm);
        noButton.gameObject.SetActive(confirm);
        
        confirmMenu.gameObject.SetActive(true);
        
        confirmText.text = text;
    }

    public void ConfirmMenu(string text, Action yesAction, Action noAction)
    { 
        InfoMenu(text, true);

        yesButton.onClick.RemoveAllListeners();
        noButton.onClick.RemoveAllListeners();
        
        yesButton.onClick.AddListener(() =>
        {
            confirmMenu.gameObject.SetActive(false);
            yesAction?.Invoke();
        });
        noButton.onClick.AddListener(() =>
        {
            confirmMenu.gameObject.SetActive(false);
            noAction?.Invoke();
        });
    }

    public void CloseAllMenu(Action onComplete = null)
    {
        foreach (var menu in menus)
        {
            menu?.menuPanel.gameObject.SetActive(false);
        }

        menuing = false;
        
        onComplete?.Invoke();
        anyMenuOpened?.Invoke(false);
    }

    public MenuManager(Action<bool> anyMenuOpened = null)
    {
        this.anyMenuOpened = anyMenuOpened;
        tabSelection = new TabSelection();
        okButton?.onClick.AddListener(() => confirmMenu.gameObject.SetActive(false));
    }
}

[Serializable]
public class Menu
{
    public RectTransform menuPanel;
    
    public TextMeshProUGUI menuTitle;
    
    public string backButtonText;
    public Vector2 backButtonPos = Vector2.zero;
    
    public Action onMenuOpen;
    public Action onMenuClose;
    public Action enterAction;
    public Action backButtonAction;

    public int lastMenuId;

    public Menu(RectTransform menuPanel, Action onMenuOpen, Action backButtonAction, Vector2? backButtonPos = null, Action onMenuClose = null, 
        Action enterAction = null, string backButtonText = "", TextMeshProUGUI menuTitle = null)
    {
        this.menuPanel = menuPanel;
        
        this.onMenuOpen = onMenuOpen;
        this.backButtonAction = backButtonAction;
        
        if (backButtonPos != null) 
            this.backButtonPos = (Vector2) backButtonPos;
        this.onMenuClose = onMenuClose;
        this.enterAction = enterAction;
        this.backButtonText = backButtonText;
        this.menuTitle = menuTitle;
    }
}

[Serializable]
public class Pair<T1, T2>
{
    public T1 value1;
    public T2 value2;

    public Pair(T1 value1, T2 value2)
    {
        this.value1 = value1;
        this.value2 = value2;
    }
}
