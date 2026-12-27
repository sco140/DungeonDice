using GameUtility;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Canvas))]
public class SkillMenuHandler : MonoBehaviour
{
    public Button[] m_SkillButton = new Button[4];
    static SkillMenuHandler m_Instance;
    Canvas m_Canvas;
    UnitController m_displayedUnit;
    public void Awake()
    {
        if (m_Instance != null && m_Instance != this)
        {
            Debug.LogWarning("Multiple instances of SkillMenuHandler detected. Destroying the new instance.");
            Destroy(gameObject);
            return;
        }

        m_Instance = this;
        EventManager.Register(EventNames.AfterTurnStart, new GameUtility.EventHandler<TurnEventMessage>(OnTurnStarted));

        m_Canvas = GetComponent<Canvas>();
        if (m_Canvas == null)
        {
            Debug.LogError("SkillMenuHandler: Canvas component is missing.");
            gameObject.SetActive(false);
        }
    }
    private void OnDestroy()
    {
        if (m_Instance == this)
        {
            EventManager.Unregister<TurnEventMessage>(EventNames.AfterTurnStart, OnTurnStarted);
            m_Instance = null;
        }
    }

    private void OnTurnStarted(TurnEventMessage message)
    {
        if (message != null && message.Unit == m_displayedUnit)
        {
            RefreshVisibleCooldownButtons();
        }
    }

    public static SkillMenuHandler GetInstance()
    {
        return m_Instance;
    }
    public void SetPosition(Vector3 position)
    {
        transform.position = position;
    }
    public void DisplaySkillMenu(UnitController unitController)
    {
        if (unitController.LstSkills == null)
        {
            HideSkillMenu();
            return;
        }

        m_displayedUnit = unitController;
        var skills = unitController.LstSkills;
        for (int i = 0; i < m_SkillButton.Length; i++)
        {
            var button = m_SkillButton[i];
            if (button == null)
            {
                continue;
            }

            button.onClick.RemoveAllListeners();
            var unitSkill = i < skills.Length ? skills[i] : null;
            if (unitSkill == null)
            {
                Debug.LogWarning($"No skill assigned to button at index {i}.");
                button.gameObject.SetActive(false);
                continue;
            }

            string skillName = unitSkill.name;
            var buttonLabel = button.GetComponentInChildren<TextMeshProUGUI>();
            string buttonText = buttonLabel.text;

            Debug.Log($"Setting button text to skill name: {skillName}");
            button.gameObject.SetActive(true);
            UpdateCooldownButton(button, unitSkill, unitController);

            if (!CanPlayerControlSkill(unitController))
            {
                continue;
            }

            var targetRequestData = new TargetRequestEventData(
                maxTargetNumber: unitSkill.m_maxTargetNumber,
                isMaxRequired: unitSkill.m_isMaxRequired,
                targetScope: unitSkill.m_targetScope,
                targetType: unitSkill.m_targetType,
                callback: targets => ExecuteSkill(
                    unitSkill,
                    unitController,
                    targets));

            button.onClick.AddListener(() =>
            {
                if (!CanPlayerControlSkill(unitController) || m_displayedUnit != unitController || !m_Canvas.enabled)
                {
                    return;
                }
                if (StatusManager.Instance != null &&
                    StatusManager.Instance.GetSkillStackCount(unitController, StatusTypes.Cooldown, unitSkill) > 0)
                {
                    UpdateCooldownButton(button, unitSkill, unitController);
                    return;
                }

                TeamManager team = GetCasterTeam(unitController);
                if (team == null)
                {
                    Debug.LogError("Cannot select a skill without the caster's team.");
                    return;
                }
                if (!team.CanAfford(unitSkill.ManaCost))
                {
                    buttonLabel.text = "Not enough mana";
                    Debug.LogWarning($"Not enough mana to use {unitSkill.name}.");
                    return;
                }
                buttonLabel.text = skillName ?? buttonText;
                EventManager.TriggerEvent(EventNames.RequestTarget, targetRequestData);
            });
        }

        m_Canvas.enabled = true;
    }

    private static bool CanPlayerControlSkill(UnitController unit) => unit is not EnemyUnitController;

    private static void UpdateCooldownButton(Button button, BaseSkill skill, UnitController unit)
    {
        int turns = StatusManager.Instance != null
            ? StatusManager.Instance.GetSkillStackCount(unit, StatusTypes.Cooldown, skill)
            : 0;
        button.interactable = CanPlayerControlSkill(unit) && turns == 0;
        button.GetComponentInChildren<TextMeshProUGUI>().text = turns > 0
            ? $"{skill.name} (Cooldown: {turns})"
            : skill.name;
    }

    private void RefreshVisibleCooldownButtons()
    {
        if (!m_Canvas.enabled || m_displayedUnit == null || m_displayedUnit.LstSkills == null)
        {
            return;
        }

        var skills = m_displayedUnit.LstSkills;
        for (int i = 0; i < m_SkillButton.Length && i < skills.Length; i++)
        {
            if (m_SkillButton[i] != null && skills[i] != null)
            {
                UpdateCooldownButton(m_SkillButton[i], skills[i], m_displayedUnit);
            }
        }
    }

    private static TeamManager GetCasterTeam(UnitController caster)
    {
        return caster is EnemyUnitController ? EnemyTeamManager.Instance : PlayerTeamManager.Instance;
    }

    private void ExecuteSkill(
        BaseSkill skill,
        UnitController caster,
        List<UnitController> targets)
    {
        if (skill == null || caster == null || targets == null)
        {
            return;
        }
        if (!CanPlayerControlSkill(caster))
        {
            Debug.LogWarning("The player cannot execute an enemy's skill.");
            return;
        }

        if (StatusManager.Instance != null &&
            !StatusManager.Instance.CanActivateSkill(caster, skill))
        {
            RefreshVisibleCooldownButtons();
            return;
        }

        TeamManager team = GetCasterTeam(caster);
        if (team == null)
        {
            Debug.LogError("Cannot execute a skill without the caster's team.");
            return;
        }
        if (!team.TrySpend(skill.ManaCost))
        {
            Debug.LogWarning($"Not enough mana to use {skill.name}.");
            return;
        }

        var activation = new SkillActivationEventMessage(caster, skill, targets);
        EventManager.TriggerEventImmediate(EventNames.BeforeSkillActivate, activation);
        if (activation.Cancelled)
        {
            return;
        }

        using (var scope = new SkillExecutionScope())
        {
            foreach (var target in targets)
            {
                if (target != null)
                {
                    skill.Execute(caster, target, skill);
                }
            }
            activation.InvalidCooldownConfiguration = scope.HasInvalidCooldown(caster, skill);
        }

        EventManager.TriggerEventImmediate(EventNames.AfterSkillActivate, activation);
        RefreshVisibleCooldownButtons();
    }

    public void HideSkillMenu()
    {
        m_Canvas.enabled = false;
    }
    public void MoveToUnit(UnitController unit)
    {
        SetPosition(unit.m_objSkillMenuPosition.transform.position);
        DisplaySkillMenu(unit);
    }
}
