using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class Bonus : MonoBehaviour
{
    public enum BonusType
    {
        Speed,
        BombLayer,
        JumpForce,
        SpeedShrine,
        BombShrine,
        JumpShrine,
    }

    public BonusType bonusType;
    public float value;
    //public GameObject bonusObject;
    public TextMeshProUGUI display;
    private bool colPlayer;
    
    
    void Start()
    {
        //bonusObject.GetComponent<Collider2D>().IsTouching(Gears.gears.gameManager.player.GetComponent<Collider2D>());
        DisplayBuff();
    }
    
    void Update()
    {
        
    }
    
    public void OnTriggerEnter2D(Collider2D col)
    {
        if (colPlayer || !col.TryGetComponent(out PlayerUnit playerUnit))
            return;
        
        colPlayer = true;
        //Debug.Log("Col Player");
        Gears.gameManager.audioManager.PlaySound("Bonus");
        playerUnit.AddBonus(this);
        Destroy(gameObject);
    }

    public void DisplayBuff()
    {
        if (!display) 
            return;

        display.text = bonusType switch
        {
            BonusType.SpeedShrine => "Speed+",
            BonusType.BombShrine => "Bomb+",
            BonusType.JumpShrine => "Jump+",
            _ => display.text
        };
    }
}
