using GameUtility;
using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class UnitClickedEventData
{
    public UnitType unitType;
    public int unitId;
}

public interface IHighlightObject
{
    void Highlight();
    void Unhighlight();
}

[RequireComponent(typeof(BoxCollider))]
public class UnitController : MonoBehaviour, IPointerClickHandler, IHighlightObject
{
    [SerializeField]
    protected BaseCharacters m_baseCharacter;
    public GameObject m_objSkillMenuPosition;
    [SerializeField]
    private GameObject m_visualRoot;
    [SerializeField]
    protected Outline m_outline;
    protected BaseSkill[] m_lstSkills;
    protected int m_health;

    // Getters
    public BaseCharacters Character => m_baseCharacter;
    public int Health => m_health;
    public bool IsHighlighted { get => m_outline != null && m_outline.enabled; }
    public bool IsDefeated => m_health <= 0;

    public BaseSkill[] LstSkills { get => m_lstSkills; private set => m_lstSkills = value; }

    private void Awake()
    {
        if (m_outline == null)
        {
            Debug.LogError($"Unit {name} has no Outline component assigned.");
        }

        if (m_baseCharacter == null)
        {
            Debug.LogError($"Unit {name} has no BaseCharacters asset assigned.");
            m_health = 1;
            return;
        }

        m_health = (int)m_baseCharacter.m_nHealth;
        m_lstSkills = m_baseCharacter.m_lstSkills;
    }
    void Start()
    {
        Unhighlight();
    }
    public void TakeDamage(int damage)
    {
        TakeDamage(damage, DamageType.Normal, null);
    }

    public void TakeDamage(int damage, DamageType damageType, UnitController owner)
    {
        if (damage <= 0 || IsDefeated)
        {
            return;
        }

        var damageEvent = new DamageEventMessage(this, owner, damage, damageType);
        EventManager.TriggerEventImmediate(EventNames.BeforeDamageTaken, damageEvent);

        damage = Mathf.Max(0, damageEvent.GetDamageValue());
        m_health = Mathf.Max(0, m_health - damage);

        Debug.Log(
            $"<color=purple>Unit {name} took {damage} damage.</color>");


        EventManager.TriggerEventImmediate(EventNames.AfterDamageTaken, damageEvent);

        if (IsDefeated)
        {
            HandleDefeated();
        }
    }

    protected virtual void HandleDefeated()
    {
        if (m_visualRoot != null)
        {
            m_visualRoot.SetActive(false);
        }
    }

    virtual public void OnPointerClick(PointerEventData eventData)
    {
        throw new System.NotImplementedException();
    }

    public virtual void Highlight()
    {
        if (m_outline != null)
        {
            m_outline.enabled = true;
        }
    }

    public virtual void Unhighlight()
    {
        if (m_outline != null)
        {
            m_outline.enabled = false;
        }
    }
}

