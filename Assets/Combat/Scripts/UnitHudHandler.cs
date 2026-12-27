using UnityEngine;
/// <summary>
/// Handles the unit HUD and represents the health bar for the associated unit.
/// </summary>
public class UnitHudHandler : MonoBehaviour
{
    [SerializeField]
    Transform m_healthBar;

    public void UpdateHealthBar(int currentHealth, int maxHealth)
    {
        if (!m_healthBar)
        {
            Debug.LogError($"Unit HUD {name} has no health bar assigned.");
            return;
        }

        if (maxHealth <= 0)
        {
            Debug.LogError($"Unit HUD {name} requires a positive maximum health; received {maxHealth}.");
            m_healthBar.localScale = new Vector3(0f, 1f, 1f);
            return;
        }

        float healthPercentage = Mathf.Clamp01((float)currentHealth / maxHealth);
        m_healthBar.localScale = new Vector3(healthPercentage, 1f, 1f);
    }
}
