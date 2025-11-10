using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using Quaternion = UnityEngine.Quaternion;
using Random = UnityEngine.Random;
using Vector2 = UnityEngine.Vector2;
using Vector3 = UnityEngine.Vector3;

public class PlayerUnit : MonoBehaviour
{
    //Main Camera have to be orthographic (2D)
    //Resolution : 720 1600 pixels
    public StateMachine stateMachine = new StateMachine();
    
    [Header("Main")]
    public Rigidbody2D rb;
    public PhysicsMaterial2D physicMaterial;
    public Collider2D coll, feetCollider, wallJumpCollider;

    private Vector3 startScale;
    
    public Vector2Int intPos2 => new Vector2Int(Mathf.RoundToInt(transform.position.x - .5f), 
        Mathf.RoundToInt(transform.position.y - .5f));
    
    public Vector3Int intPos3 => new Vector3Int(Mathf.RoundToInt(transform.position.x - .5f), 
        Mathf.RoundToInt(transform.position.y - .5f));

    public Dictionary<string, object> propertysBag = new Dictionary<string, object>();

    [Header("Camera")]
    public Camera cam;
    public float cameraStartSize = 8;
    public float cameraFollowSpeed = .15f;

    [Header("Skin")] 
    public Transform skinFolder;

    [Header("Movements")]
    public Joystick joystick;
    private int joystickHorizontal, joystickVertical;
    [NonSerialized] public UnityEvent onJoystickEnter = new UnityEvent();
    [NonSerialized] public UnityEvent onJoystickExit = new UnityEvent();
    
    public bool lookLeft;
    public float maxVelocity = float.PositiveInfinity;

    public ParticleSystem fastFall_Particle;
    public float fastFall_Speed = 1800;
    private bool fastFall;

    private float originalVelocity;

    [Header("Jump")]
    public Button jumpButton;
    public ButtonEvents jumpButtonEvents;
    public ParticleSystem airJumpVfx;
    public bool isOnGround;

    [Header("Ability - Mine")]
    public Button mineButton;
    public Image mineImage;
    public float mineCooldown = 1f;

    [Header("Bomb")]
    public Button bombButton;
    public Image bombImage;
    public float bombThrowForce = 10;
    public float bombCooldown = 1f;
    
    [Header("Dash")]
    public Button dashButton;
    public Image dashImage;
    public float dashCooldown = 1f;
    [Range(0, 1)] public float dash_Ms_Multiplier = .3f;
    
    [Header("Stats")]
    public PlayerStats pStats = new PlayerStats();

    void OnValidate()
    {
        if (TryGetComponent(out Rigidbody2D rigi))
            rb = rigi;

        if (dashButton && dashButton.TryGetComponent(out Image dImage))
            dashImage = dImage;
        
        if (bombButton && bombButton.TryGetComponent(out Image bImage))
            bombImage = bImage;
        
        if (mineButton && mineButton.TryGetComponent(out Image mImage))
            mineImage = mImage;
    }

    void Start()
    {
        startScale = transform.localScale;
        
        mineButton?.onClick.AddListener(Mine);
        bombButton?.onClick.AddListener(Bomb);
        dashButton?.onClick.AddListener(DashAbility);
        //Sprint Button
        
        SetSkin(ExplorationGameManager.currentSave.currentSkin);
        
        SetMovement();
        
        DisplayStats();

        //Test
        /*mineButton?.onClick.AddListener(() =>
        {
            var joystickVertical = Gears.MaximizeLowHigh(joystick.Vertical, .5f, 1f, -.5f, -1f);
        
            var minePos = intPos + (joystickVertical >= 1f ? new Vector2Int(0, 1) : joystickVertical <= -1f? new Vector2Int(0, -1)
                              : new Vector2Int(facingLeft ? -1 : 1, 0));

            if (!(Gears.gears.noiseMapDraw.tilemap.GetTile(new Vector3Int(minePos.x, minePos.y)) is Tile t)) 
                return;
            
            var c = t.color;
            Debug.Log(c);
        });*/
    }

    void Update()
    {
        //Screen Touches
        /*for (int i = 0; i < Input.touchCount; i++)
        {
            var pos = GetWorldTouchPos(Input.touches[i]);
            Debug.DrawLine(Vector3.zero, pos, Color.red);
        }*/

        SetCameraPos(Vector2.Lerp(cam.transform.position, new Vector2(transform.position.x, transform.position.y), cameraFollowSpeed));

        stateMachine.currentState?.Tick();
    }

    void FixedUpdate()
    {
        if (feetCollider.IsTouching(Gears.gameManager.tileMapCollider) != isOnGround) //TileMap Collision //TODO : Optimize
        {
            if (isOnGround) //TileMap Collision Exit
            {
                if (!propertysBag.ContainsKey("JumpExtent")) //Jump after leaving ground
                    propertysBag.Add("JumpExtent", StartCoroutine(Gears.Wait(Gears.WaitFrames(4), 
                        () => propertysBag.Remove("JumpExtent"))));
            }
            else //TileMap Collision Enter
            {
                Gears.gameManager.audioManager.PlaySound("PlayerLanding", null, fastFall? 1 : .5f);
                
                if (propertysBag.ContainsKey("JumpCount"))
                    propertysBag.Remove("JumpCount");
        
                if (propertysBag.ContainsKey("WallJumpCount"))
                    propertysBag.Remove("WallJumpCount");
                
                if (rb.velocity.x < Mathf.Abs(lookLeft? -1 : 1 * pStats.moveSpeed * Time.fixedDeltaTime * 300) * 1.5f) //TODO : Normalize
                    rb.velocity = new Vector2(originalVelocity * .1f, rb.velocity.y);
            }
        }
        else if (isOnGround) //TileMap Collision Stay
        {
            if (propertysBag.ContainsKey("JumpExtent"))
            {
                StopCoroutine((Coroutine) propertysBag["JumpExtent"]);
                propertysBag.Remove("JumpExtent");
            }
        }
        
        isOnGround = feetCollider.IsTouching(Gears.gameManager.tileMapCollider);
        
        stateMachine.currentState?.FixedTick();
    }

    #region Movements

    public void MovementPlayerInput()
    {
        joystickHorizontal = (int) Gears.MaximizeLowHigh(joystick.Horizontal, 0.2f, 1f,
            -.2f, -1f, false);
        joystickVertical = (int) Gears.MaximizeLowHigh(joystick.Vertical, 0.5f, 1f, 
            -.5f, -1f, false);

        //Debug.Log($"H : {joystickHorizontal} V : {joystickVertical}");

        if (joystickHorizontal != 0 || joystickVertical != 0)
        {
            if (propertysBag.ContainsKey("OnJoyStickEnter")) 
                return;
            
            onJoystickEnter?.Invoke();
            propertysBag.Add("OnJoyStickEnter", null);
        }
        else if (propertysBag.ContainsKey("OnJoyStickEnter"))
        {
            propertysBag.Remove("OnJoyStickEnter");
            onJoystickExit?.Invoke();
        }
    }

    public void PlayerMovement()
    {
        if (joystickHorizontal != 1 && joystickHorizontal != -1 && -.1f >= joystick.Vertical && joystick.Vertical >= -.5f) //Be Able to target down but not moving
            return;
        
        TurnCharacter(joystickHorizontal);

        //Horizontal Movements MovePlayer
        var ms = GetMs();

        rb.velocity = new Vector2(lookLeft ? Mathf.Clamp(rb.velocity.x, -maxVelocity, ms) :
            Mathf.Clamp(rb.velocity.x, ms, maxVelocity), rb.velocity.y);

        originalVelocity = rb.velocity.x - ms; //Mathf.Clamp(rb.velocity.x, 0, ms * 1.5f);
    }
    
    public float GetMs()
    {
        return joystickHorizontal * pStats.moveSpeed * Time.fixedDeltaTime * 300;
    }

    public void TurnCharacter(int direction)
    {
        if(direction == 0)
            return;

        var d = (int) Mathf.Sign(direction);
        
        transform.localScale = new Vector3(d * startScale.x * Mathf.Abs(transform.localScale.x),
            transform.localScale.y, transform.localScale.z);
        
        lookLeft = d != 1;
    }

    public void FastFall()
    {
        //if (!controlFall && joyStickVertical <= -1f && !isOnGround)
        
        if (isOnGround || fastFall || !(joystick.Vertical <= -.60f))
            return;
        Gears.gameManager.audioManager.PlaySound("PlayerFastFall");
        fastFall_Particle?.Play();
        rb.AddForce(Vector2.down * fastFall_Speed);
        fastFall = true;
        StartCoroutine(Gears.Wait(new WaitUntil(() => rb.velocity.y >= -1f), 
            () => StartCoroutine(Gears.WaitFrames(1, () => fastFall = false))));
    }

    public void SetMovement(bool yes = true)
    {
        //Debug.Log($"SetMovements : {b}");
        jumpButton?.onClick.RemoveAllListeners();

        if (yes)
        {
            jumpButtonEvents.onPointerDown.AddListener(TryJump);

            //jumpButtonEvents.onPointerDown.AddListener(() => Debug.Log("PointerDown"));
            //jumpButtonEvents.whilePointerPressed.AddListener(() => Debug.Log("PointerStay"));
            //jumpButtonEvents.onPointerUp.AddListener(() => Debug.Log("PointerUp"));

            /*t = () => onJoystickEnter.AddListener(() =>
            {
                //y = rb.velocity.x;
                //Debug.Log($"AddMS : {GetMs()} Y : {y}");
                //rb.velocity = new Vector2(y + GetMs(), rb.velocity.y);
            });*/

            stateMachine.SetState(new MultiState(new Dictionary<string, State>{{"MovementPlayerInput", new CustomState(MovementPlayerInput)}, 
                {"ControlFall", new CustomState(FastFall)}}, new Dictionary<string, State>
                {{"PlayerMovement", new CustomState(PlayerMovement, () =>
                    {
                        onJoystickEnter.AddListener(OnJoystickEnterAction);
                        onJoystickExit.AddListener(OnJoystickExitAction);
                    }, 
                    () =>
                    {
                        onJoystickEnter.RemoveListener(OnJoystickEnterAction);
                        onJoystickExit.RemoveListener(OnJoystickExitAction);
                    })}}));
        }
        else
            MultiState.GetMultiStateFrom(stateMachine).currentFixedStates.Clear();
        
        
        void OnJoystickEnterAction()
        {
            //onJoystickEnter.AddListener(() => Debug.Log("OnJoyStickEnter"));
            //physicMaterial.friction = 0;
        }
        
        void OnJoystickExitAction()
        {
            //onJoystickExit.AddListener(() => Debug.Log("OnJoyStickExit"));
            //physicMaterial.friction = .5f;
            
            if (isOnGround)
                rb.velocity = new Vector2(originalVelocity, rb.velocity.y);
            else
                StartCoroutine(Gears.Wait(Gears.WaitForCondition(() => isOnGround), 
                    () => rb.velocity = new Vector2(originalVelocity, rb.velocity.y)));
        }
    }
    
    public void TryJump()
    {
        if (propertysBag.ContainsKey("JumpCooldown"))
            return;

        if (!isOnGround && !propertysBag.ContainsKey("JumpExtent"))
        {
            if (Mathf.Abs(joystickHorizontal) == 1 && wallJumpCollider.IsTouching(Gears.gameManager.tileMapCollider)) //Wall Jump
            {
                CountedAction("WallJumpCount", pStats.maxWallJump, WallJump);
                return;
            }
            
            CountedAction("JumpCount", pStats.maxAirJumps, AirJump); //Air Jump
            
            return;
        }

        Jump();

        if (propertysBag.ContainsKey("HighJumpCoroutine"))
        {
            if (propertysBag["HighJumpCoroutine"] is Coroutine c)
                StopCoroutine(c);
            
            propertysBag.Remove("HighJumpCoroutine");
        }

        propertysBag.Add("HighJumpCoroutine", StartCoroutine(Gears.WaitFrames(6, () =>
        {
            //Debug.Log("Small Jump");
            if (!jumpButtonEvents.pressed)
                rb.AddForce(Vector2.down * pStats.jumpForce * .7f);
        })));

        void Jump(float jumpForceMultiplier = 1)
        {
            Gears.gameManager.audioManager.PlaySound("PlayerJump");
            
            rb.AddForce(Vector2.up * pStats.jumpForce * jumpForceMultiplier);
            SetCooldown();
        }

        void AirJump()
        {
            Gears.gameManager.audioManager.PlaySound("PlayerJump", null, .5f);
            
            if (Mathf.Sign(rb.velocity.y) <= -.5f)
                rb.velocity = Vector2.zero;
            
            airJumpVfx?.Play();
            rb.AddForce(Vector2.up * pStats.jumpForce * .75f); //.66f
            SetCooldown();
        }

        void WallJump()
        {
            Gears.gameManager.audioManager.PlaySound("PlayerWallJump");
            
            SetMovement(false);
            TurnCharacter((int) -transform.localScale.x);
            rb.AddForce(new Vector2(lookLeft? -1 : 1, 1.3f) * pStats.baJumpF);
            StartCoroutine(Gears.WaitFrames(15, () => SetMovement()));
        }

        void CountedAction(string actionName, int maxAction, Action action)
        {
            if (!propertysBag.ContainsKey(actionName))
                propertysBag.Add(actionName, maxAction);

            if ((int) propertysBag[actionName] <= 0) 
                return;
            
            action?.Invoke();
            propertysBag[actionName] = (int) propertysBag[actionName] - 1;

        }

        void SetCooldown()
        {
            if (!propertysBag.ContainsKey("JumpCooldown"))
                propertysBag.Add("JumpCooldown", null);

            StartCoroutine(Gears.Wait(Gears.WaitFor(pStats.jumpCooldown), () => propertysBag.Remove("JumpCooldown")));
        }
    }

    #endregion

    #region Abilitys

    public void Mine()
    {
        if (propertysBag.ContainsKey("MineOnCooldown"))
            return;

        var minePos = intPos2 + (joystickVertical >= 1f ? new Vector2Int(0, 1) : joystickVertical <= -1f? new Vector2Int(0, -1)
                          : new Vector2Int(joystickHorizontal, 0));

        if (Gears.gameManager.noiseMapDraw.tilemap.GetTile(new Vector3Int(minePos.x, minePos.y)) == null) 
            return;

        Gears.gameManager.audioManager.PlaySound("Mine");
        //Gears.gears.noiseMapDraw.tilemap.SetTile(new Vector3Int(minePos.x, minePos.y), null);
        Gears.gameManager.noiseMapDraw.DestroyTile(new Vector2Int(minePos.x, minePos.y));
        
        ImageCooldown(mineCooldown, mineImage, "MineOnCooldown");
    }

    public void Bomb()
    {
        if (propertysBag.ContainsKey("BombOnCooldown"))
            return;

        var d = lookLeft ? -1 : 1;

        if (!Instantiate(Gears.gears.bomb, new Vector3(transform.position.x, transform.position.y) + new Vector3(d, .2f), 
                Quaternion.identity, Gears.instantiatedFolder).TryGetComponent(out Rigidbody2D bomb) || !bomb.TryGetComponent(out Collider2D col))
            return;
        
        bomb.AddForce(new Vector2(2 * d, 1) * bombThrowForce);

        Gears.MultipleCoroutine(this, Explosion, Gears.WaitFor(2f), new WaitUntil(
            () => !bomb || col.IsTouching(Gears.gameManager.tileMapCollider)));

        void Explosion()
        {
            if (!bomb)
                return;
            
            //Bomb SFX
            AudioManager.InstantiateAudioSource(bomb.transform.position, Gears.gameManager.audioManager.bombSound);
            
            //Bomb VFX
            var p = Instantiate(Gears.gears.bombPs, bomb.transform.position, Quaternion.identity);
            Destroy(p.gameObject, p.main.duration + p.main.startLifetime.constantMax + .1f);

            ExplorationGameManager.RemainsParticle(bomb.transform.position, Color.black, 5);

            //Explosion Effect
            var bombIntPos = new Vector2Int((int) (bomb.transform.position.x - bomb.transform.localScale.x * .5f),
                (int) (bomb.transform.position.y - bomb.transform.localScale.y * .5f));

            Gears.gameManager.noiseMapDraw.GetCircle(bombIntPos, pStats.bombLayers, cellPos =>
                Gears.gameManager.noiseMapDraw.DamageTile(cellPos, 100));
            
            Destroy(bomb.gameObject);
        }
        
        ImageCooldown(bombCooldown, bombImage, "BombOnCooldown");
    }
    
    public void DashAbility()
    {
        if (propertysBag.ContainsKey("DashOnCooldown"))
            return;
        
        var zoomValue = cam.orthographicSize - 1.8f;
        var ms = pStats.moveSpeed;
        
        pStats.moveSpeed *= dash_Ms_Multiplier;
        maxVelocity = pStats.moveSpeed;
        
        jumpButtonEvents?.onPointerDown.RemoveAllListeners();
        MultiState.GetMultiStateFrom(stateMachine).RemoveState("ControlFall");

        StartCoroutine(Gears.ActionDuration(p => //Zoom
            {
                cam.orthographicSize = Mathf.Lerp(cameraStartSize, zoomValue, p);
                rb.velocity = new Vector2(rb.velocity.x, Mathf.Clamp(rb.velocity.y, -maxVelocity, maxVelocity));
            }, .25f, 
            () => //Dash
            {
                Gears.gameManager.audioManager.PlaySound("PlayerDash");
                
                SetMovement(false);
                
                rb.AddForce(new Vector2(lookLeft? -1 : 1, .7f) * pStats.dashForce * 5);

                StartCoroutine(Gears.Wait(Gears.WaitFor(.125f), () => rb.velocity = Vector2.zero));
                
                StartCoroutine(Gears.ActionDuration(p => 
                    cam.orthographicSize = Mathf.Lerp(zoomValue, cameraStartSize, p * 1.1f), .125f, //UnZoom
                    () => //end Dash
                    {
                        cam.orthographicSize = cameraStartSize;
                        transform.position += new Vector3(lookLeft? .1f : -.1f, 0); //Get Out Of Walls
                        pStats.moveSpeed = ms;
                        maxVelocity = float.PositiveInfinity;
                        //rb.velocity = Vector2.zero;
                        StartCoroutine(Gears.ActionFrames(4, f => //4 frames
                            rb.velocity = Vector2.zero, () => SetMovement())); 
                    }));
            }));

        ImageCooldown(dashCooldown, dashImage, "DashOnCooldown");
    }

    public void ImageCooldown(float cd, Image image, string propertyName)
    {
        propertysBag.Add(propertyName, null);
        StartCoroutine(Gears.ActionDuration(p => image.fillAmount = p, cd,() =>
        {
            image.fillAmount = 1f;
            propertysBag.Remove(propertyName);
        }));
    }

    public void AddBonus(Bonus bonus)
    {
        switch (bonus.bonusType)
        {
            case Bonus.BonusType.Speed :
                ApplyBonus(() => pStats.bonusMs >= pStats.maxBonusMs, ref pStats.bonusMs, pStats.CalculateMs, "Speed+");
                break;
            case Bonus.BonusType.BombLayer :
                ApplyBonus(() => pStats.bonusLayers >= pStats.maxBonusLayer, ref pStats.bonusLayers, pStats.CalculateBomb, "Bomb+");
                break;
            case Bonus.BonusType.JumpForce :
                ApplyBonus(() => pStats.bonusJumpF >= pStats.maxBonusJumpF, ref  pStats.bonusJumpF, pStats.CalculateJump, "Jump+");
                break;
            case Bonus.BonusType.SpeedShrine :
                pStats.AddStatModifier(PlayerStats.msModKey, 0, stats => stats.moveSpeed *= bonus.value, 8f);
                DisplayBuff(Gears.gears.speedIcon, 8f);
                break;
            case Bonus.BonusType.BombShrine :
                pStats.AddStatModifier(PlayerStats.bombModKey, 0, stats => stats.bombLayers *= (int)bonus.value, 8f);
                DisplayBuff(Gears.gears.bombIcon, 8f);
                break;
            case Bonus.BonusType.JumpShrine :
                pStats.AddStatModifier(PlayerStats.jumpModKey, 0, stats => stats.maxAirJumps += (int)bonus.value, 10f);
                DisplayBuff(Gears.gears.jumpIcon, 10f);
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }

        //DisplayStats();
        
        if (bonus.gameObject.scene == SceneManager.GetActiveScene())
            Destroy(bonus.gameObject);

        void ApplyBonus(Func<bool> cond, ref float statToIncrease, Action onComplete, string feedBack)
        {
            if (cond())
            {
                DisplayFeedBack("max");
                return;
            }
            statToIncrease += bonus.value;
            onComplete?.Invoke();
            DisplayFeedBack(feedBack);
        }
        
        void DisplayFeedBack(string s)
        {
            var feedbackText = Instantiate(Gears.gears.textPrefab, Gears.gameManager.canvas.transform);
            feedbackText.text = s;
            var pos = transform.position + new Vector3(2, 2);
            
            StartCoroutine(Gears.FadeDuration(feedbackText, feedbackText.color, Color.clear, 2f,
                onComplete: () => Destroy(feedbackText.gameObject), 
                additionalAction: () => feedbackText.transform.position = Camera.main.WorldToScreenPoint(pos)));
        }
    }

    public void DisplayStats()
    {
        Gears.gameManager.statsText.text = $"-Stats: <size=70%>(Base + Bonus) \n<size=100%>Jump: {pStats.jumpForce}<size=70%>({pStats.baJumpF} + {pStats.bonusJumpF:0}) \n <size=100%>Bomb: {pStats.bombLayers}<size=70%>({pStats.baLayers} + {pStats.bonusLayers:0.0}) \n <size=100%>Speed: {pStats.moveSpeed}<size=70%>({pStats.baMs} + {pStats.bonusMs:0.0}) \n <size=100%>Max Air Jump: {pStats.maxAirJumps}";
    }

    public void DisplayBuff(RectTransform icon, float duration)
    {
        //Debug.Log($"Display Buff : {icon.name}");
        var image = Instantiate(Gears.gears.tempModImage, Gears.gameManager.buffFolder);
        Instantiate(icon, image.transform);

        StartCoroutine(Gears.ActionDuration(p => image.fillAmount = 1 - p, duration, () => Destroy(image.gameObject)));
    }

    #endregion

    #region Skin

    public void SetSkin(string id)
    {
        if (id == "skin1")
            ExplorationGameManager.currentSave.currentSkin = id;
        else
            Gears.gameManager.ChangeSaveData(data => data.currentSkin = id);

        for (int i = 0; i < skinFolder.childCount; i++) //Clear skin
        {
            Destroy(skinFolder.GetChild(i).gameObject);
        }

        Instantiate(Gears.gears.skins.Find(skin => skin.value1 == id).value2, skinFolder);
    }

    #endregion

    #region Utility
    
    public Vector3 GetWorldTouchPos(Touch touch)
    {
        var touchPos = Camera.main.ScreenToWorldPoint(touch.position);
        touchPos.z = 0f;
        //Debug.Log(touchPos);
        return touchPos;
    }
    
    public Vector3 GetLowestPoint()
    {
        return coll.bounds.ClosestPoint(transform.position + new Vector3(0, -2));
    }

    public void SetCameraPos(Vector2 pos)
    {
        cam.transform.position = new Vector3(pos.x, pos.y, cam.transform.position.z);
    }
    
    #endregion

    #region Collision
    
    public void OnTriggerEnter2D(Collider2D col)
    {
        
    }
    
    public void OnCollisionEnter2D(Collision2D col)
    {
        
    }

    public void OnCollisionStay2D(Collision2D col)
    {
       
    }

    public void OnCollisionExit2D(Collision2D col)
    {
        
    }

    #endregion
}

[Serializable]
public class PlayerStats
{
    public Dictionary<string, Dictionary<int, Action<PlayerStats>>> statsModifiers = new Dictionary<string, Dictionary<int, Action<PlayerStats>>>
        {{msModKey, new  Dictionary<int, Action<PlayerStats>>()}, {bombModKey, new  Dictionary<int, Action<PlayerStats>>()}, 
            {jumpModKey, new  Dictionary<int, Action<PlayerStats>>()}};

    public static string msModKey = "MsMod";
    public static string jumpModKey = "JumpMod";
    public static string bombModKey = "BombMod";

    [Header("MoveSpeed")]
    public float baMs = 1;
    public float bonusMs;
    public float maxBonusMs = 2;
    public float moveSpeed = 1;

    [Header("Jump")]
    public int maxAirJumps = 1;
    public int maxWallJump = 1;

    public float baJumpF = 800f;
    public float bonusJumpF;
    public float maxBonusJumpF = 1300f;
    public float jumpForce = 800f;
    public float jumpCooldown = .3f;

    [Header("Bomb")]
    public int baLayers = 3;
    public float bonusLayers;
    public int maxBonusLayer = 2;
    public int bombLayers = 3;

    [Header("Dash")]
    public float dashForce = 500;

    public void AddStatModifier(string modList, int modId, Action<PlayerStats> modEffect, float duration = 0)
    {
        //Debug.Log($"Add Mod in {modList} id : {modId}");
        if (!statsModifiers.ContainsKey(modList))
            Debug.LogWarning("/!\\ Mod List doesn't exist /!\\");

        while (statsModifiers[modList].ContainsKey(modId))
            modId++;
        
        statsModifiers[modList].Add(modId, modEffect);

        if (duration > 0)
            Gears.gears.StartCoroutine(Gears.Wait(Gears.WaitFor(duration), () => RemoveModifier(modList, modId)));
        
        CalculateStats(modList);
    }

    public void RemoveModifier(string modList, int id)
    {
        //Debug.Log($"Remove in {modList} id : {id}");
        statsModifiers[modList].Remove(id);
        CalculateStats(modList);
    }

    public void CalculateMs()
    {
        moveSpeed = baMs + Mathf.Clamp(bonusMs, 0, maxBonusMs);
        
        foreach (var t in statsModifiers["MsMod"])
            t.Value?.Invoke(this);
        
        //Debug.Log($"Calculated MS : {moveSpeed}");
    }

    public void CalculateBomb()
    {
        bombLayers = baLayers + (int) Mathf.Clamp(bonusLayers, 0, maxBonusLayer);
        
        foreach (var t in statsModifiers["BombMod"])
            t.Value.Invoke(this);
        
        //Debug.Log($"Calculated Layer : {bombLayers}");
    }
    
    public void CalculateJump()
    {
        maxAirJumps = 1;
        jumpForce = baJumpF + Mathf.Clamp(bonusJumpF, 0, maxBonusJumpF);
        
        foreach (var t in statsModifiers["JumpMod"])
            t.Value?.Invoke(this);
        
        //Debug.Log($"Calculated Jump Force : {jumpForce}, MaxAirJump : {maxAirJumps}");
    }

    public void CalculateAllStats()
    {
        CalculateMs();
        CalculateBomb();
        CalculateJump();
    }
    
    void CalculateStats(string type)
    {
        switch (type)
        {
            case "MsMod" :
                CalculateMs();
                break;
            case "BombMod" :
                CalculateBomb();
                break;
            case "JumpMod" :
                CalculateJump();
                break;
        }
    }
}
