using System.Collections.Generic;
using UnityEngine;
using GameUtility;

[CreateAssetMenu(fileName = "ApplyStatus", menuName = "Scriptable Objects/Effect/ApplyStatus")]
public class ApplyStatus : BaseSkillEffect
{
    struct StatusInfo
    {
        public StatusTypes type;
        public int value;
    }
    List<StatusInfo> FindAllStatusEffects(Dictionary<string, int> skillData)
    {
        List<StatusInfo> result = new();
        foreach (var item in skillData)
        {
            switch (item.Key.ToLowerInvariant())
            {
                case SkillDataNameList.Armor:
                    result.Add(new StatusInfo
                    {
                        type = StatusTypes.Armor,
                        value = item.Value
                    });
                    break;
                case SkillDataNameList.Burn:
                    {
                        var newStatus = new StatusInfo
                        {
                            type = StatusTypes.Burn,
                            value = item.Value
                        };

                        result.Add(newStatus);
                    }
                    break;
                case SkillDataNameList.Bleeding:
                    {
                        var newStatus = new StatusInfo
                        {
                            type = StatusTypes.Bleeding,
                            value = item.Value
                        };

                        result.Add(newStatus);
                    }
                    break;
                case SkillDataNameList.CarrionArmor:
                    {
                        var newStatus = new StatusInfo
                        {
                            type = StatusTypes.CarrionArmor,
                            value = item.Value
                        };

                        result.Add(newStatus);
                    }
                    break;
                case SkillDataNameList.Freeze:
                    {
                        var newStatus = new StatusInfo
                        {
                            type = StatusTypes.Freeze,
                            value = item.Value
                        };

                        result.Add(newStatus);
                    }
                    break;
                case SkillDataNameList.Poison:
                    {
                        var newStatus = new StatusInfo
                        {
                            type = StatusTypes.Poison,
                            value = item.Value
                        };

                        result.Add(newStatus);
                    }
                    break;
                case SkillDataNameList.Stun:
                    {
                        var newStatus = new StatusInfo
                        {
                            type = StatusTypes.Stun,
                            value = item.Value
                        };

                        result.Add(newStatus);
                    }
                    break;
            }
        }

        return result;
    }
    public override void Execute(
        UnitController caster,
        UnitController target,
        Dictionary<string, int> skillData)
    {
        Execute(caster, target, skillData, null);
    }

    public override void Execute(
        UnitController caster,
        UnitController target,
        Dictionary<string, int> skillData,
        BaseSkill sourceSkill)
    {
        foreach (var status in FindAllStatusEffects(skillData))
        {
            StatusManager.Instance.ApplyStatusEffect(target, status.type, status.value, sourceSkill);
        }

        ApplyCooldown(caster, sourceSkill, skillData);
    }

    private static void ApplyCooldown(UnitController caster, BaseSkill skill, Dictionary<string, int> skillData)
    {
        bool hasDuration = false;
        bool hasUsage = false;
        bool hasLegacyDuration = false;
        bool duplicateKey = false;
        int duration = 0;
        int uses = 0;
        foreach (var entry in skillData)
        {
            if (string.Equals(entry.Key, SkillDataNameList.Cooldown, System.StringComparison.OrdinalIgnoreCase))
            {
                duplicateKey |= hasDuration;
                hasDuration = true;
                duration = entry.Value;
            }
            else if (string.Equals(entry.Key, SkillDataNameList.UsageCooldown, System.StringComparison.OrdinalIgnoreCase))
            {
                duplicateKey |= hasUsage;
                hasUsage = true;
                uses = entry.Value;
            }
            else if (string.Equals(entry.Key, "usagecooldownduration", System.StringComparison.OrdinalIgnoreCase))
            {
                hasLegacyDuration = true;
            }
        }

        if (!hasDuration && !hasUsage && !hasLegacyDuration)
        {
            return;
        }
        if (caster == null || skill == null)
        {
            Debug.LogError("Cannot apply a skill cooldown without its caster and source skill.");
            return;
        }
        if (!SkillExecutionScope.TryApplyCooldown(caster, skill, StatusTypes.Cooldown))
        {
            return;
        }
        if (hasLegacyDuration)
        {
            SkillExecutionScope.MarkInvalidCooldown(caster, skill);
            Debug.LogError($"Skill {skill.name} has obsolete usagecooldownduration data; migrate it to cooldown before use.");
            return;
        }
        if (duplicateKey || (hasDuration && duration <= 0) || (hasUsage && uses <= 0) ||
            (hasUsage && !hasDuration))
        {
            SkillExecutionScope.MarkInvalidCooldown(caster, skill);
            Debug.LogError($"Skill {skill.name} has an invalid or ambiguous cooldown configuration.");
            return;
        }

        if (hasUsage)
        {
            if (StatusManager.Instance.GetSkillStackCount(caster, StatusTypes.Usage_Cooldown, skill) == 0)
            {
                StatusManager.Instance.ApplyStatusEffect(caster, StatusTypes.Usage_Cooldown, uses, skill, duration);
            }
        }
        else
        {
            StatusManager.Instance.ApplyStatusEffect(caster, StatusTypes.Cooldown, duration, skill);
        }
    }
}
