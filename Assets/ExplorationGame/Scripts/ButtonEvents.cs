using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ButtonEvents : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
{
    public Button button;
    
    public bool pressed;
    
    public UnityEvent onPointerDown, onPointerUp, whilePointerPressed;

    void OnValidate()
    {
        if (TryGetComponent(out Button b))
            button = b;
    }

    private IEnumerator WhilePressed()
    {
        while (true)
        {
            whilePointerPressed?.Invoke();
            yield return null;
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if(!button.interactable)
            return;
        
        pressed = true;

        onPointerDown?.Invoke();
        
        StopAllCoroutines();
        StartCoroutine(WhilePressed());
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        pressed = false;
        StopAllCoroutines();
        onPointerUp?.Invoke();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        StopAllCoroutines();
        onPointerUp?.Invoke();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        
    }
}
