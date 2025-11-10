using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Parallax : MonoBehaviour
{
    [NonSerialized] public Vector2 length, startPos;
    public GameObject cam;
    public float parallaxEffect;

    public Action<Vector2> onLimit;
    public Action onPositiveX, onNegativeX, onPositiveY, onNegativeY;

    public Action<bool> onQuarterPositiveX, onQuarterNegativeX, onQuarterPositiveY, onQuarterNegativeY, 
        onLeavingPositiveX, onLeavingNegativeX, onLeavingPositiveY, onLeavingNegativeY;
    
    [HideInInspector] public bool qPx, qNx, qPy, qNy;

    public int quarterLimit = 2;

    private float quarterLengthX, quarterLengthY;

    [HideInInspector] public float diffX, diffY;
    
    void Start()
    {
        startPos = transform.localPosition; //position

        if (TryGetComponent(out Renderer render))
            length = render.bounds.size; // / transform.localScale.x;
        
        quarterLengthX = length.x / 4;
        quarterLengthY = length.y / 4;

        //AddLog();
        
        transform.position = new Vector3(startPos.x + cam.transform.position.x * parallaxEffect, 
            startPos.y + cam.transform.position.y * parallaxEffect, transform.position.z);
    }
    
    void Update()
    {
        SetPos();

        //Resets();
    }
    
    public void SetPos()
    {
        var distX = cam.transform.position.x * parallaxEffect;
        var distY = cam.transform.position.y * parallaxEffect;
        
        transform.position = new Vector3(startPos.x + distX, startPos.y + distY, transform.position.z);
        
        CustomParallax();
    }

    public void Resets()
    {
        var tempX = cam.transform.position.x * (1 - parallaxEffect);
        var tempY = cam.transform.position.y * (1 - parallaxEffect);
        
        if (tempX > startPos.x + length.x) //Limits X
        {
            startPos.x += length.x;
            onLimit?.Invoke(Vector2.right);
            onPositiveX?.Invoke();
        }
        else if (tempX < startPos.x - length.x)
        {
            startPos.x -= length.x;
            onLimit?.Invoke(Vector2.left);
            onNegativeX?.Invoke();
        }

        if (tempY > startPos.y + length.y) //Limits Y
        {
            startPos.y += length.y;
            onLimit?.Invoke(Vector2.up);
            onPositiveY?.Invoke();
        }
        else if (tempY < startPos.y - length.y)
        {
            startPos.y -= length.y;
            onLimit?.Invoke(Vector2.down);
            onNegativeY?.Invoke();
        }
    }

    public void CustomParallax()
    {
        diffX = Gears.gameManager.player.transform.position.x - transform.position.x;
        diffY = Gears.gameManager.player.transform.position.y - transform.position.y;
        
        QuarterDetection(quarterLengthX, diffX, ref qPx, ref qNx, onQuarterPositiveX, onQuarterNegativeX
        , onLeavingPositiveX, onLeavingNegativeX); //X
        
        QuarterDetection(quarterLengthY, diffY, ref qPy, ref qNy, onQuarterPositiveY, onQuarterNegativeY
        , onLeavingPositiveY, onLeavingNegativeY); //false Y
    }

    public void QuarterDetection(float quarterLength, float diff, ref bool qP, ref bool qN, Action<bool> onQuarterPos,
         Action<bool> onQuarterNeg, Action<bool> onLeavingQuarterPos, Action<bool> onLeavingQuarterNeg, bool x = true)
    {
        if (quarterLength - quarterLimit < diff && diff < quarterLength + quarterLimit) //P
        {
            if (qP) 
                return;

            //Debug.Log(x ? $"QuarterX : Positive {diff < quarterLength}" : $"QuarterY : Positive {diff < quarterLength}");

            qP = true;
            onQuarterPos?.Invoke(quarterLength < diff); //Enter = true, Leaving = false
        }else
        {
            if (qP)
            {
                qP = false;
                //Debug.Log(x ? $"Leaving QuarterX : Positive {diff < quarterLength}" : $"Leaving QuarterY : Positive {diff < quarterLength}");
                onLeavingQuarterPos?.Invoke(quarterLength < diff); //Leaving = true, Enter = false
            }

            if (-quarterLength - quarterLimit < diff && diff < -quarterLength + quarterLimit) //N
            {
                if (qN)
                    return;
                
                //Debug.Log(x ? $"QuarterX : Negative {diff < -quarterLength}" : $"QuarterY : Negative {diff < -quarterLength}");
                
                qN = true;
                onQuarterNeg?.Invoke(diff < -quarterLengthY);
            }
            else if (qN)
            {
                qN = false;
                //Debug.Log(x ? $"Leaving QuarterX : Negative {diff < -quarterLength}" : $"Leaving QuarterY : Negative {diff < -quarterLength}");
                onLeavingQuarterNeg?.Invoke(diff < -quarterLength);
            }
        }
    }

    public bool IsBetWeenEveryQuarter()
    {
        return -quarterLengthX - quarterLimit < diffX && diffX < quarterLengthX + quarterLimit 
                                                      && -quarterLengthY - quarterLimit < diffY && diffY < quarterLengthY + quarterLimit;
    }

    public void AddLog(bool allLimit = false)
    {
        if (allLimit)
            onLimit += limit => 
            {
                switch (limit)
                {
                    case { } v when v.Equals(Vector2.right) :
                        Debug.Log("Positive X");
                        break;
                    case { } v when v.Equals(Vector2.right) :
                        Debug.Log("Positive X");
                        break;
                    case { } v when v.Equals(Vector2.right) :
                        Debug.Log("Positive X");
                        break;
                    case { } v when v.Equals(Vector2.right) :
                        Debug.Log("Positive X");
                        break;
                }
            };
        else
        {
            onPositiveX += () => Debug.Log("Positive X");
            onNegativeX += () => Debug.Log("Negative X");
            onPositiveY += () => Debug.Log("Positive Y");
            onNegativeY += () => Debug.Log("Negative Y");
        }
    }
}
