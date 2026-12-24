using GameUtility;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "DamageEffect", menuName = "Scriptable Objects/Effect/DamageEffect")]
public class DamageEffect : BaseSkillEffect
{
    public override void Execute(
        UnitController caster,
        UnitController target,
        Dictionary<string, int> skillData)
    {
        DamageType damageTypeValue = DamageType.Normal;

        if (skillData.TryGetValue(SkillDataNameList.DamageType, out int damageTypeIntValue))
        {
            damageTypeValue = (DamageType)damageTypeIntValue;
        }
        else
        {
            Debug.LogWarning("DamageEffect: 'DamageType' key not found in skillData. Defaulting to Normal damage type.\n" +
                $"caster: {caster.name}");
        }

        target.TakeDamage(skillData[SkillDataNameList.Damage], damageTypeValue, caster);
    }
}