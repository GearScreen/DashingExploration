using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UIElements;
using Button = UnityEngine.UI.Button;
using UnityEngine.Purchasing;
using Image = UnityEngine.UI.Image;

public class ShopProduct : MonoBehaviour
{
    [SerializeField] private bool owned;
    [SerializeField] private string productId;

    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private Image icon;
    
    [Header("Buttons")]
    [SerializeField] private Button purchaseButton;
    [SerializeField] private TextMeshProUGUI purchaseButtonText;
    
    [SerializeField] private Button selectButton;
    [SerializeField] private TextMeshProUGUI selectButtonText;

    public delegate void PurchaseEvent(Product model, Action onComplete);
    public event PurchaseEvent OnPurchase;
    
    private Product model;

    void Start()
    {
        CheckOwned();
        
        ButtonDisplay();
    }
    
    void Update()
    {
        
    }

    public void Setup(Product product)
    {
        model = product;
        
        productId = product.definition.id;
        nameText.SetText(product.metadata.localizedTitle);
        purchaseButtonText.SetText($"{product.metadata.localizedPriceString} {product.metadata.isoCurrencyCode}");

        var tex = StoreIconProvider.GetIcon(productId);

        if (tex)
        {
            var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.one / 2f);
            icon.sprite = sprite;
        }
        else
        {
            Debug.LogError($"No Sprite found for {product.definition.id}");
        }
    }

    public void Purchase()
    {
        purchaseButton.enabled = false;
        OnPurchase?.Invoke(model, HandlePurchaseComplete);
    }

    private void HandlePurchaseComplete() //Add bool success
    {
        Debug.Log($"{gameObject.name} Purchase Complete");
        purchaseButton.enabled = true;
        CheckOwned();
        ButtonDisplay();
    }

    public void ButtonDisplay()
    {
        selectButton.gameObject.SetActive(owned);

        if (!owned)
            return;
        
        selectButton.onClick.RemoveAllListeners();
        
        if (ExplorationGameManager.currentSave.currentSkin == productId)
            selectButtonText.text = "Selected";
        else
        {
            selectButtonText.text = "Select";
            selectButton.onClick.AddListener(() =>
            {
                Gears.gameManager.player.SetSkin(productId);

                foreach (var prod in Gears.gameManager.shopProducts)
                    prod.ButtonDisplay();
            });
        }
    }

    public void CheckOwned()
    {
        owned = ExplorationGameManager.productSave.productOwned.Contains(productId);
    }
}
