using System.Collections.Generic;
using GameUtility;
using UnityEngine;
using UnityEngine.UI;

public enum SideButton
{
    Left,
    Right
}

/// <summary>
/// Use a distinct token per lock owner. Acquire and Release dispatch the corresponding
/// events after ensuring their CombatManager-owned listener exists. Acquisition is idempotent.
/// </summary>
public sealed class SideButtonInputLock
{
    public SideButtonInputLock()
    {
        CombatManager.EnsureSideButtonEvents();
    }

    public void Acquire()
    {
        CombatManager.EnsureSideButtonEvents();
        EventManager.TriggerEventImmediate(EventNames.AcquireSideButtonLock, this);
    }

    public void Release()
    {
        CombatManager.EnsureSideButtonEvents();
        EventManager.TriggerEventImmediate(EventNames.ReleaseSideButtonLock, this);
    }
}

public sealed class SideButtonInteractability
{
    private readonly HashSet<SideButtonInputLock> m_locks = new();
    private Button m_leftButton;
    private Button m_rightButton;
    private bool m_leftDesired;
    private bool m_rightDesired;
    private bool m_leftVisible;
    private bool? m_rightVisible;

    public void Attach(SideButton side, Button button)
    {
        if (button == null)
        {
            Debug.LogError("Cannot attach a missing side button.");
            return;
        }

        if (side == SideButton.Left)
        {
            if (m_leftButton != button)
            {
                m_leftButton = button;
                m_leftDesired = button.interactable;
            }
        }
        else if (side == SideButton.Right)
        {
            if (m_rightButton != button)
            {
                m_rightButton = button;
                m_rightDesired = button.interactable;
                if (!m_rightVisible.HasValue)
                {
                    m_rightVisible = button.gameObject.activeSelf;
                }
            }
        }
        else
        {
            Debug.LogError($"Invalid side button: {side}");
            return;
        }
        Apply();
        ApplyVisibility(side);
    }

    public void Detach(SideButton side, Button button)
    {
        if (side == SideButton.Left && m_leftButton == button)
        {
            m_leftButton = null;
        }
        else if (side == SideButton.Right && m_rightButton == button)
        {
            m_rightButton = null;
        }
    }

    public void SetDesired(SideButton side, bool interactable)
    {
        if (side == SideButton.Left)
        {
            m_leftDesired = interactable;
        }
        else if (side == SideButton.Right)
        {
            m_rightDesired = interactable;
        }
        else
        {
            Debug.LogError($"Invalid side button: {side}");
            return;
        }
        Apply();
    }

    public void SetVisibility(SideButton side, bool visible)
    {
        if (side == SideButton.Left)
        {
            m_leftVisible = visible;
        }
        else if (side == SideButton.Right)
        {
            m_rightVisible = visible;
        }
        else
        {
            Debug.LogError($"Invalid side button: {side}");
            return;
        }
        ApplyVisibility(side);
    }

    private void ApplyVisibility(SideButton side)
    {
        if (side == SideButton.Left && m_leftButton != null)
        {
            m_leftButton.gameObject.SetActive(m_leftVisible);
        }
        else if (side == SideButton.Right && m_rightButton != null)
        {
            m_rightButton.gameObject.SetActive(m_rightVisible.GetValueOrDefault());
        }
    }

    public void Acquire(SideButtonInputLock token)
    {
        if (token == null)
        {
            Debug.LogError("Cannot acquire a side button lock without a token.");
            return;
        }
        if (m_locks.Add(token))
        {
            Apply();
        }
    }

    public void Release(SideButtonInputLock token)
    {
        if (token == null)
        {
            Debug.LogError("Cannot release a side button lock without a token.");
            return;
        }
        if (m_locks.Remove(token))
        {
            Apply();
        }
    }

    private void Apply()
    {
        bool unlocked = m_locks.Count == 0;
        if (m_leftButton != null)
        {
            m_leftButton.interactable = m_leftDesired && unlocked;
        }
        if (m_rightButton != null)
        {
            m_rightButton.interactable = m_rightDesired && unlocked;
        }
    }
}
