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
                case "armor":
                    result.Add(new StatusInfo
                    {
                        type = StatusTypes.Armor,
                        value = item.Value
                    });
                    break;
                case "burn":
                    {
                        var newStatus = new StatusInfo
                        {
                            type = StatusTypes.Burn,
                            value = item.Value
                        };

                        result.Add(newStatus);
                    }
                    break;
                case "bleeding":
                    {
                        var newStatus = new StatusInfo
                        {
                            type = StatusTypes.Bleeding,
                            value = item.Value
                        };

                        result.Add(newStatus);
                    }
                    break;
                case "carrionarmor":
                    {
                        var newStatus = new StatusInfo
                        {
                            type = StatusTypes.CarrionArmor,
                            value = item.Value
                        };

                        result.Add(newStatus);
                    }
                    break;
                case "cooldown":
                    {
                        var newStatus = new StatusInfo
                        {
                            type = StatusTypes.Cooldown,
                            value = item.Value
                        };

                        result.Add(newStatus);
                    }
                    break;
                case "usage_cooldown":
                    {
                        var newStatus = new StatusInfo
                        {
                            type = StatusTypes.Usage_Cooldown,
                            value = item.Value
                        };

                        result.Add(newStatus);
                    }
                    break;
                case "freeze":
                    {
                        var newStatus = new StatusInfo
                        {
                            type = StatusTypes.Freeze,
                            value = item.Value
                        };

                        result.Add(newStatus);
                    }
                    break;
                case "poison":
                    {
                        var newStatus = new StatusInfo
                        {
                            type = StatusTypes.Poison,
                            value = item.Value
                        };

                        result.Add(newStatus);
                    }
                    break;
                case "stun":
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
        var statusList = FindAllStatusEffects(skillData);
        // for each var status in statusList
        foreach (var status in statusList)
        {
            int secondaryValue = 0;
            if (status.type == StatusTypes.Usage_Cooldown &&
                skillData.TryGetValue("usage_cooldown_duration", out int duration))
            {
                secondaryValue = duration;
            }

            StatusManager.Instance.ApplyStatusEffect(
                target,
                status.type,
                status.value,
                sourceSkill,
                secondaryValue);
        }
    }
}
