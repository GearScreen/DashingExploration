using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.UI;

public class ShopMenu : MonoBehaviour, IStoreListener
{
    private IStoreController storeController;
    private IExtensionProvider extensionProvider;

    [SerializeField] private ShopProduct shopProductPrefab;
    [SerializeField] private HorizontalLayoutGroup contentPanel;

    [SerializeField] private GameObject loadingOverlay;

    private Action onPurchaseCompleted;
    
    private async void Awake()
    { 
        //Init();
    }

    public async void Init()
    {
        var options = new InitializationOptions()
#if UNITY_EDITOR
            .SetEnvironmentName("test");
#else
            .SetEnvironmentName("production");
#endif

        await UnityServices.InitializeAsync(options);
        var operation = Resources.LoadAsync<TextAsset>("IAPProductCatalog");
        operation.completed += HandleIAPCatalogLoaded;
    }

    private void HandleIAPCatalogLoaded(AsyncOperation operation)
    {
        var request = operation as ResourceRequest;
        
        Debug.Log($"Loaded Asset : {request.asset}");
        var catalog = JsonUtility.FromJson<ProductCatalog>((request.asset as TextAsset).text);
        Debug.Log($"Loaded catalog with {catalog.allProducts.Count} items");
        
        StandardPurchasingModule.Instance().useFakeStoreUIMode = FakeStoreUIMode.StandardUser;
        StandardPurchasingModule.Instance().useFakeStoreAlways = true;
        
#if UNITY_ANDROID
        ConfigurationBuilder builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance(AppStore.GooglePlay));
#elif UNITY_IOS
        ConfigurationBuilder builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance(AppStore.AppleAppStore));
#endif

        foreach (var item in catalog.allProducts)
        {
            builder.AddProduct(item.id, item.type);
        }
        
        UnityPurchasing.Initialize(this, builder);
    }
    
    public void OnInitialized(IStoreController controller, IExtensionProvider extensions)
    {
        storeController = controller;
        extensionProvider = extensions;
        StoreIconProvider.Initialize(storeController.products);
        StoreIconProvider.onLoadComplete += HandleAllIconsLoaded;
    }

    private void HandleAllIconsLoaded()
    {
        StartCoroutine(CreateUi());
    }

    private IEnumerator CreateUi()
    {
        //Debug.Log("Create Ui");
        var sortedProducts = storeController.products.all.OrderBy(item => item.metadata.localizedPrice).ToList();

        foreach (var product in sortedProducts)
        {
            var shopProduct = Instantiate(shopProductPrefab);
            shopProduct.OnPurchase += HandlePurchase;
            shopProduct.Setup(product);
            shopProduct.transform.SetParent(contentPanel.transform, false);
            Gears.gameManager.shopProducts.Add(shopProduct);
            yield return null;
        }
    }

    private void HandlePurchase(Product product, Action onPurchaseComplete)
    {
        Debug.Log("Handle Purchase");
        loadingOverlay.SetActive(true);
        onPurchaseCompleted = onPurchaseComplete;
        storeController.InitiatePurchase(product);
    }

    public void OnInitializeFailed(InitializationFailureReason error)
    {
        //Show a message to the player depending on the error
        Debug.LogError($"Error Initializing IAP because of {error}.");
    }

    public void OnInitializeFailed(InitializationFailureReason error, string message)
    {
        throw new System.NotImplementedException();
    }
    
    public void OnPurchaseFailed(Product product, PurchaseFailureReason failureReason)
    {
        Debug.Log($"Failed to purchase {product.definition.id} because {failureReason}");
        CompletePurchase();
    }

    public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs purchaseEvent)
    {
        var id = purchaseEvent.purchasedProduct.definition.id;

        if (id.Contains("skin"))
        {
            //Get Skin
            Gears.gameManager.ChangeProductSave(d =>
            {
                var l = d.productOwned.ToList();
                l.Add(id);
                d.productOwned = l.ToArray();
            });
        }

        Debug.Log($"Successfully purchased {id}");
        CompletePurchase();
        
        return PurchaseProcessingResult.Complete;
    }
    
    private void CompletePurchase()
    {
        onPurchaseCompleted?.Invoke();
        onPurchaseCompleted = null;
        loadingOverlay.SetActive(false);
    }
}

public class StoreIconProvider
{
    public static Dictionary<string, Texture2D> icons
    {
        get;
        private set;
    } = new Dictionary<string, Texture2D>();
    
    private static int targetIconCount;
    public delegate void LoadCompleteAction();
    public static event LoadCompleteAction onLoadComplete;

    public static void Initialize(ProductCollection products)
    {
        if (icons.Count == 0)
        {
            Debug.Log($"Loading store icons for {products.all.Length} products");
            targetIconCount = products.all.Length;

            foreach (var product in products.all)
            {
                //Debug.Log($"Loading store icon at path StoreIcons/{product.definition.id}");
                var operation = Resources.LoadAsync<Texture2D>($"StoreIcons/{product.definition.id}");
                operation.completed += handleLoadIcon;
            }
        }
        else
        {
            Debug.LogError("/!\\ StoreIconProvider has already been initialized /!\\");
        }
    }

    public static Texture2D GetIcon(string id)
    {
        if (icons.Count == 0)
        {
            Debug.LogError("Called storeIconProvider.GetIcon before Initializing, this is not a supported operation");
            throw new InvalidOperationException();
        }

        icons.TryGetValue(id, out Texture2D icon);
        return icon;
    }

    private static void handleLoadIcon(AsyncOperation operation)
    {
        ResourceRequest request = operation as ResourceRequest;

        if (request.asset != null)
        {
            //Debug.Log($"Successfully loaded {request.asset.name}");
            icons.Add(request.asset.name, request.asset as Texture2D);

            if (icons.Count == targetIconCount)
            {
                onLoadComplete?.Invoke();
            }
        }
        else
        {
            //Subtract from total because something failed to load
            targetIconCount--;
        }
    }
}
