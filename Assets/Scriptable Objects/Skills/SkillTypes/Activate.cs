using GameUtility;
using UnityEngine;

[CreateAssetMenu(fileName = "Activate", menuName = "Scriptable Objects/Skills/Activate")]
public class Activate : BaseSkill
{
    public Mana m_manaCost = new()
    {
        m_generic = 0,
        m_red = 0,
        m_blue = 0,
        m_yellow = 0
    };

    public override Mana ManaCost => m_manaCost;
}
