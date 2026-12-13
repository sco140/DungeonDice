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
    public void Awake()
    {
        if (m_Instance != null && m_Instance != this)
        {
            Debug.LogWarning("Multiple instances of SkillMenuHandler detected. Destroying the new instance.");
            Destroy(gameObject);
            return;
        }

        m_Instance = this;

        m_Canvas = GetComponent<Canvas>();
        if (m_Canvas == null)
        {
            Debug.LogError("SkillMenuHandler: Canvas component is missing.");
            gameObject.SetActive(false);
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

        foreach (var button in m_SkillButton)
        {
            if (button == null)
            {
                continue;
            }

            var skills = unitController.LstSkills;
            var unitSkill = skills[Array.IndexOf(m_SkillButton, button)];
            if (unitSkill == null)
            {
                Debug.LogWarning($"No skill assigned to button at index {Array.IndexOf(m_SkillButton, button)}.");
                button.gameObject.SetActive(false);
                continue;
            }

            string skillName = unitSkill.name;
            string buttonText = button.GetComponentInChildren<TextMeshProUGUI>().text;

            Debug.Log($"Setting button text to skill name: {skillName}");
            button.GetComponentInChildren<TextMeshProUGUI>().text = skillName ?? buttonText;
            button.gameObject.SetActive(true);

            var targetRequestData = new TargetRequestEventData(
                maxTargetNumber: unitSkill.m_maxTargetNumber,
                isMaxRequired: unitSkill.m_isMaxRequired,
                targetScope: unitSkill.m_targetScope,
                targetType: unitSkill.m_targetType,
                callback: targets => ExecuteSkill(
                    unitSkill,
                    unitController,
                    targets));

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() =>
                EventManager.TriggerEvent(
                    EventNames.RequestTarget,
                    targetRequestData));
        }

        m_Canvas.enabled = true;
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

        if (StatusManager.Instance != null &&
            !StatusManager.Instance.CanActivateSkill(caster, skill))
        {
            return;
        }

        TeamManager team = caster is EnemyUnitController
            ? EnemyTeamManager.Instance
            : PlayerTeamManager.Instance;
        if (team == null || !team.TrySpend(skill.ManaCost))
        {
            return;
        }

        var activation = new SkillActivationEventMessage(caster, skill, targets);
        EventManager.TriggerEventImmediate(EventNames.BeforeSkillActivate, activation);
        if (activation.Cancelled)
        {
            return;
        }

        foreach (var target in targets)
        {
            if (target != null)
            {
                skill.Execute(caster, target, skill);
            }
        }

        EventManager.TriggerEventImmediate(EventNames.AfterSkillActivate, activation);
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
