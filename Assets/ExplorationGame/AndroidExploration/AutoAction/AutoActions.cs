using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AutoActions : MonoBehaviour
{
    public enum AutoAction
    {
        PosMovement,
        ChangeColor,
    }
    
    public enum Condition
    {
        Distance,
    }
    
    public List<AutoBehaviour> behaviours = new List<AutoBehaviour>();

    private List<Coroutine> currentBehaviours = new List<Coroutine>();
    
    [Header("Settings")]
    [Tooltip("Returns to the starting state")] public bool chainReverseBehaviour = true;
    [Tooltip("Trigger Behaviour On Start")] public bool exe = true;
    [Tooltip("Repeat Behaviour once started")] public bool loop = true;

    private Action behaviourAction;
    private Action onBehaviourEnd;
    public Action onBehaviourStart;
    
    //Reverse Action
    private bool reverseBehaviour;
    private Dictionary<string, Action> behaviourActionReverse = new Dictionary<string, Action>(); //TODO : support multiple behaviour of the same type
    private string mKey = "MovementAction";
    private string ccKey = "ChangeColorKey";

    [Header("Condition")]
    [Tooltip("Condition can be set in scripts")] public bool useCondition;
    [Tooltip("Trigger Behaviours if condition is met")] public bool waitCondition;
    [Tooltip("Trigger Behaviours if condition is met, if condition is not met Trigger Reverse behaviour")] public bool behaviourAdaptCondition;
    
    public Func<bool> condition;

    void Start()
    {
        SetUpBehaviours();
    }
    
    void Update()
    {
        
    }

    public void SetUpBehaviours()
    {
        ManageCondition();

        foreach (var behaviour in behaviours)
        {
            switch (behaviour.behaviour)
            {
                case AutoAction.PosMovement :
                    SetPositionMovement(GetSetting<PosMovement_AutoAction>(behaviour));
                    break;
                case AutoAction.ChangeColor :
                    SetChangeColor(GetSetting<ChangeColor_AutoAction>(behaviour));
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        behaviourAction += () => reverseBehaviour = false;

        if (loop)
            onBehaviourEnd += ExecuteBehaviour;
        
        if (exe)
            ExecuteBehaviour();

        T GetSetting<T>(AutoBehaviour behaviour) where T : class
        {
            if (behaviour.settings is T t)
                return t;
            
            Debug.Log("/!\\ Wrong Settings /!\\");

            return null;
        }
    }

    public void ExecuteBehaviour()
    {
        if (useCondition && condition != null)
        {
            if (!condition())
                return;
            behaviourAction?.Invoke();
            onBehaviourStart?.Invoke();
        }
        else
        {
            behaviourAction?.Invoke();
            onBehaviourStart?.Invoke();
        }
    }

    public void StopAllBehaviours()
    {
        //Debug.Log("Stop all Behaviour");
        foreach (var behaviour in currentBehaviours)
        {
            StopCoroutine(behaviour);
        }
        
        currentBehaviours.Clear();
        
        onBehaviourEnd = null;
        
        if (loop)
            onBehaviourEnd += () => behaviourAction?.Invoke();
    }

    public void StartBehaviourCoroutine(IEnumerator coroutine)
    {
        Action a = null;
        var c = StartCoroutine(Gears.Wait(coroutine, () => a?.Invoke()));
        currentBehaviours.Add(c);
        a = () => currentBehaviours.Remove(c);
    }

    public void CheckAddReverseBehaviour(string key, Action action)
    {
        action += () => reverseBehaviour = true;
        
        if (behaviourActionReverse.ContainsKey(key))
            behaviourActionReverse[key] = action;
        else
            behaviourActionReverse.Add(key, action);
    }

    public void ManageCondition()
    {
        if (!useCondition || condition == null)
            return;
        
        if (!waitCondition) 
            return;
            
        if (behaviourAdaptCondition)
        {
            chainReverseBehaviour = false;
                
            StartCoroutine(Gears.ActionRepeat(() =>
            {
                if (condition())
                {
                    if (!reverseBehaviour) 
                        return;
                    //Debug.Log("Adapt Condition : True");
                    StopAllBehaviours();
                    behaviourAction?.Invoke();
                }
                else
                {
                    if (reverseBehaviour) 
                        return;
                    //Debug.Log("Adapt Condition : False");
                    StopAllBehaviours();
                    foreach (var element in behaviourActionReverse)
                        element.Value?.Invoke();
                }
            }, 0));
        }
        else //Wait Condition
        {
            StartCoroutine(Gears.Wait(new WaitUntil(condition), ExecuteBehaviour));
            onBehaviourEnd += () => StartCoroutine(Gears.Wait(new WaitUntil(condition), ExecuteBehaviour));
        }
    }

    #region Behaviours

    public void SetPositionMovement(PosMovement_AutoAction posMovement)
    {
        var startPos = transform.position;
        var endPos = startPos + posMovement.posDirection;
        
        if (posMovement.tpStartPos)
        {
            CheckAddReverseBehaviour(mKey, () =>
            {
                //Debug.Log("Tp StartPos");
                transform.position = startPos;
                onBehaviourEnd?.Invoke();
            });
        }else
            CheckAddReverseBehaviour(mKey, () => Movement(endPos, startPos, onBehaviourEnd));

        //behaviourAction += () => Debug.Log("Movement");
        behaviourAction += () => Movement(startPos, endPos, chainReverseBehaviour? behaviourActionReverse[mKey] : onBehaviourEnd);

        void Movement(Vector3 pos1, Vector3 pos2, Action onComplete)
        {
            var t = 0f;
            
            StartCoroutine(Gears.StopOnCondition(null, () =>
            {
                t += Time.deltaTime;
                var p = Mathf.Abs(Mathf.Sin(t * posMovement.speed));
                
                transform.position = Vector3.Lerp(pos1, pos2, p);

                if (p < .98f)
                    return false;
                
                transform.position = endPos;
                return true;
            }, onComplete));
        }
    }
    
    public void SetChangeColor(ChangeColor_AutoAction changeColor)
    {
        var changeColors = new List<ChangeColorInfo>();
        
        AddChangeColor(gameObject);
        //changeColor.startColor = changeColors[0].getColor;
        
        if (changeColor.affectChild)
            foreach (var go in Gears.GetAllChilds(gameObject))
            {
                if (changeColor.stopChildBehaviour && go.TryGetComponent(out AutoActions aa))
                {
                    aa.StopAllCoroutines();
                   
                    behaviourAction += () =>
                    {
                        currentBehaviours.Clear();
                        onBehaviourEnd = null;
                        
                        aa.ManageCondition();

                        if (loop)
                            onBehaviourEnd += () => behaviourAction?.Invoke();
                        
                        if (exe)
                            behaviourAction?.Invoke();
                    };
                }
                
                AddChangeColor(go);
            }
        
        //Debug.Log($"{gameObject.name} -> {changeColors.Count}");
        
        if (changeColor.fade) //Add TimeBetweenAction
        {
            CheckAddReverseBehaviour(ccKey, () =>
            {
                for (int i = 0; i < changeColors.Count; i++)
                {
                    var colorInfo = changeColors[i];
                    StartBehaviourCoroutine(Gears.FadeDuration(colorInfo.go, changeColor.endColor, colorInfo.getColor, changeColor.duration, 
                        false, onComplete: i == 0? chainReverseBehaviour? behaviourActionReverse[ccKey] : onBehaviourEnd : null));
                }
            });
            
            behaviourAction += () => {
                for (int i = 0; i < changeColors.Count; i++)
                {
                    var colorInfo = changeColors[i];
                    StartBehaviourCoroutine(Gears.FadeDuration(colorInfo.go, colorInfo.getColor, changeColor.endColor, changeColor.duration, 
                        false, onComplete: i == 0? chainReverseBehaviour? behaviourActionReverse[ccKey] : onBehaviourEnd : null));
                }
            };
        }
        else
            ChangeColor();
        
        void ChangeColor()
        {
            if (changeColor.useSourceAlpha)
                changeColor.endColor.a = changeColors[0].getColor.a;

            CheckAddReverseBehaviour(ccKey, () =>
            {
                foreach (var colorInfo in changeColors)
                {
                    colorInfo.setColor(colorInfo.getColor);
                }
                
                StartBehaviourCoroutine(Gears.Wait(Gears.WaitFor(
                        changeColor.overlap? changeColor.timeBetweenAction - changeColor.duration : changeColor.timeBetweenAction), 
                    () => onBehaviourEnd?.Invoke()));
            });
            
            behaviourAction += () =>
            {
                foreach (var colorInfo in changeColors)
                {
                    colorInfo.setColor(changeColor.endColor);
                }
                
                StartBehaviourCoroutine(Gears.Wait(Gears.WaitFor(changeColor.duration), 
                    chainReverseBehaviour? behaviourActionReverse[ccKey] : onBehaviourEnd));
            };
        }

        void AddChangeColor(GameObject go)
        {
            var getColor = changeColor.startColor;
            Action<Color> setColor = null;

            if (go.TryGetComponent(out Image image))
            {
                if (changeColor.getStartColor)
                    getColor = image.color;
                
                setColor = color => image.color = color;
            }
            else if (go.TryGetComponent(out SpriteRenderer spriteRenderer))
            {
                if (changeColor.getStartColor)
                    getColor = spriteRenderer.color;
                
                setColor = color => spriteRenderer.color = color;
            }
            else if (go.TryGetComponent(out TextMeshProUGUI text))
            {
                if (changeColor.getStartColor)
                    getColor = text.color;
                
                setColor = color => text.color = color;
            }
            else
                Debug.LogWarning("AutoAction -> ChangeColor : No Component implemented Found");
            
            changeColors.Add(new ChangeColorInfo(go, getColor, setColor));
        }
    }

    #endregion

    #region Conditions

    public void SetDistanceCondition(float distance, GameObject go)
    {
        condition += () => Vector2.Distance(Gears.ConvertVector3To<Vector2>(transform.position),
                               Gears.ConvertVector3To<Vector2>(go.transform.position)) > distance;
    }

    #endregion
}

[Serializable]
public class AutoBehaviour
{
    public AutoActions.AutoAction behaviour;

    public ScriptableObject settings;
}

public class ChangeColorInfo
{
    public GameObject go;
    public Color getColor;
    public Action<Color> setColor;

    public ChangeColorInfo(GameObject go, Color getColor, Action<Color> setColor)
    {
        this.go = go;
        this.getColor = getColor;
        this.setColor = setColor;
    }
}
