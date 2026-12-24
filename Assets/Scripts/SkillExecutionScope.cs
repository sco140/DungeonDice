using System;
using System.Collections.Generic;

internal sealed class SkillExecutionScope : IDisposable
{
    private static SkillExecutionScope s_current;
    private readonly SkillExecutionScope m_previous;
    private readonly HashSet<(UnitController caster, BaseSkill skill, StatusTypes type)> m_cooldowns = new();
    private readonly HashSet<(UnitController caster, BaseSkill skill)> m_invalidCooldowns = new();

    public SkillExecutionScope()
    {
        m_previous = s_current;
        s_current = this;
    }

    public static bool TryApplyCooldown(UnitController caster, BaseSkill skill, StatusTypes type)
    {
        return s_current == null || s_current.m_cooldowns.Add((caster, skill, type));
    }

    public static void MarkInvalidCooldown(UnitController caster, BaseSkill skill)
    {
        s_current?.m_invalidCooldowns.Add((caster, skill));
    }

    public bool HasInvalidCooldown(UnitController caster, BaseSkill skill)
    {
        return m_invalidCooldowns.Contains((caster, skill));
    }

    public void Dispose()
    {
        s_current = m_previous;
    }
}
