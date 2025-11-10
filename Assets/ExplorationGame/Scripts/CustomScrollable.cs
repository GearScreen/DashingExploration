using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class CustomScrollable : MonoBehaviour
{
    public Scrollbar scrollbar;
    public RectTransform scrollable;
    
    public float progress;
    
    public float sensibility = 1f;

    public bool setMaxPosOnStart = true;

    public bool inverteScrolling;
    
    [HideInInspector] 
    public Vector2 startPos;
    [HideInInspector] 
    public Vector2 maxPos;

    [SerializeField] private float _maxPosDiffY;
    public float maxPosDiffY{
        get { return _maxPosDiffY;}
        set
        {
            _maxPosDiffY = value;
            maxPos = startPos + new Vector2(0, maxPosDiffY);
        }
    }

    public enum scrollControl {MouseWheel, Keys, ScrollBar}

    public scrollControl[] scrollControls;
    
    public void Start()
    {
        if (scrollbar == null || scrollable == null || scrollControls == null)
            return;
        
        if (setMaxPosOnStart)
        {
            startPos = scrollable.localPosition;
            maxPos = startPos + new Vector2(0, maxPosDiffY);
        }

        if (scrollControls.Contains(scrollControl.ScrollBar))
            scrollbar.onValueChanged.AddListener(f => progress = f);
        else
            scrollbar.interactable = false;
    }
    
    void Update()
    {
        UpdateScrollPos();
    }

    public void UpdateScrollPos()
    {
        foreach (var scrollControl in scrollControls)
        {
            switch (scrollControl)
            {
                case scrollControl.Keys :
                    progress -= Input.GetAxis("Vertical") * 0.1f * sensibility;
                    break;
                case scrollControl.MouseWheel :
                    progress -= inverteScrolling ? -Input.mouseScrollDelta.y * 0.1f * sensibility : Input.mouseScrollDelta.y * 0.1f * sensibility;
                    break;
                case scrollControl.ScrollBar :
                    if (scrollbar != null)
                        scrollbar.value = progress;
                    break;
            }
        }
        
        progress = Mathf.Clamp(progress, 0f, 1f);

        if (scrollable != null)
            scrollable.localPosition = Vector2.Lerp(startPos, maxPos, progress);
    }
}
