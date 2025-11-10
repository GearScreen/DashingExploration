using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public class LevelsPortals : MonoBehaviour
{
    public enum PortalType
    {
        LevelPortal,
        HubPortal,
        InfinitePortal
    }

    public PortalType portalType;
    
    public int level;
    public bool getPos = true;
    public GameObject levelCompleted;
    [TextArea] public string destinationDisplay;
    public TextMeshProUGUI levelDisplay;
    [HideInInspector] public bool portalTaken;
    
    void Start()
    {
        if (!string.IsNullOrEmpty(destinationDisplay))
            levelDisplay.text = destinationDisplay;
        else
        {
            switch (portalType)
            {
                case PortalType.LevelPortal :
                    levelDisplay.text = $"Level {level}";
                    break;
                case PortalType.HubPortal :
                    levelDisplay.text = "Hub";
                    level = 0;
                    break;
                case PortalType.InfinitePortal :
                    levelDisplay.text = "Infinite Mode";
                    level = 1000;
                    break;
            }
        }

        DisplayCompletion();
    }
    
    void Update()
    {
        
    }

    public void DisplayCompletion()
    {
        levelCompleted?.SetActive(portalType == PortalType.LevelPortal && ExplorationGameManager.currentSave.levelCompleted.Contains(level));
    }
    
    public void OnTriggerEnter2D(Collider2D col)
    {
        TryEnterPortal(col);
    }
    
    public void OnTriggerStay2D(Collider2D col)
    {
        TryEnterPortal(col);
    }

    public void TryEnterPortal(Collider2D col)
    {
         if (!col.TryGetComponent(out PlayerUnit playerUnit) || Gears.gameManager.player.joystick.Vertical < .3f || portalTaken)
             return;

         portalTaken = true;

         //Debug.Log($"Level {level} Col Player");
         
         if (portalType == PortalType.LevelPortal) 
             Gears.level = level;

         if (getPos)
         {
             Gears.spawnPos = transform.position;
             Gears.gameManager.ChangeSaveData(d =>
             {
                 d.posX = transform.position.x;
                 d.posY = transform.position.y;
             });
         }
         
         //Portal Enter Effect
         playerUnit.SetMovement(false);
         playerUnit.rb.velocity = Vector2.zero;
        
         var camStart = playerUnit.cam.orthographicSize;
         var camEnd = camStart / 2;
        
         var startScale = playerUnit.transform.localScale;
         var endScale = startScale / 1.5f;
        
         var fadePanel = Instantiate(Gears.gears.fadePanelPrefab, Gears.gameManager.canvas.transform);

         StartCoroutine(Gears.ActionDuration(p =>
         {
             playerUnit.transform.position = Vector2.Lerp(playerUnit.transform.position, transform.position, p);
             playerUnit.cam.orthographicSize = Mathf.Lerp(camStart, camEnd, p);
             playerUnit.transform.localScale = Vector3.Lerp(startScale, endScale, p);
             fadePanel.color = Color.Lerp(new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 130), p);
         }, 1.3f, () => SceneManager.LoadScene(portalType == PortalType.HubPortal ? 0 : 1)));
                
         /*StartCoroutine(Gears.LoadAsyncScene("1", .2f, operation =>
         {
             var p = operation.progress;
             playerUnit.transform.position = Vector2.Lerp(playerUnit.transform.position, transform.position, p);
             playerUnit.cam.orthographicSize = Mathf.Lerp(camStart, camEnd, p);
             playerUnit.transform.localScale = Vector3.Lerp(startScale, endScale, p);
             fadePanel.color = Color.Lerp(new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 130), p);
         }));*/
    }
}
