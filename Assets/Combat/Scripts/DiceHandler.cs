using System.Collections;
using UnityEngine;
using GameUtility;

[System.Serializable]
public struct DieFace
{
    public int value;
    public Vector3 localNormal; // normal in local space
}

[RequireComponent(typeof(Rigidbody))]
public class DiceHandler : MonoBehaviour
{
    private DieFace[] faces = new DieFace[] {
        new() {
            value = 1,
            localNormal = Vector3.forward },
        new() {
            value = 2,
            localNormal = Vector3.up },
        new() {
            value = 3,
            localNormal = Vector3.left },
        new() {
            value = 4,
            localNormal = Vector3.right },
        new() {
            value = 5,
            localNormal = Vector3.down },
        new() {
            value = 6,
            localNormal = Vector3.back }
    };
    private Rigidbody m_cmpRigidBody;

    private BaseDice m_diceFaceInfo;
    private UnitController m_owner;
    private DiceManager m_rollManager;
    private int m_rollVersion;
    private Coroutine m_settleRoutine;

    internal void SetRollManager(DiceManager manager)
    {
        m_rollManager = manager;
        m_rollVersion = manager.RollVersion;
    }

    internal void CancelPendingRoll()
    {
        if (m_settleRoutine != null) StopCoroutine(m_settleRoutine);
        m_settleRoutine = null;
        m_rollManager = null;
    }

    public void SetDiceInfo(BaseDice diceInfo, UnitController owner)
    {
        if (diceInfo == null)
        {
            Debug.LogError($"DiceHandler on {name} received a null dice.");
            return;
        }

        m_diceFaceInfo = diceInfo;
        m_owner = owner;
    }

    public void Awake()
    {
        m_cmpRigidBody = GetComponent<Rigidbody>();
        if (!m_cmpRigidBody)
        {
            Debug.LogError("DiceHandler::Awake - Rigid body component is not " +
                "attached to the DiceHandler.");
            enabled = false;
            return;
        }
    }

    public void LaunchDice(Vector3 launchForce, Vector3 torqueForce)
    {
        if (!m_cmpRigidBody)
        {
            Debug.LogError("DiceHandler::LaunchDice - Rigid body component is not " +
                "attached to the DiceHandler.");
            enabled = false;
            return;
        }

        // Enable gravity for the dice
        m_cmpRigidBody.useGravity = true;
        // Launch force
        m_cmpRigidBody.AddForce(launchForce, ForceMode.Impulse);
        // Random spin
        m_cmpRigidBody.AddTorque(torqueForce, ForceMode.Impulse);
        // Force it down.
        m_cmpRigidBody.AddForce(Vector3.down * 12f, ForceMode.Impulse);

        // Start a coroutine to wait for the dice to settle and then read the face value.
        if (m_settleRoutine != null) StopCoroutine(m_settleRoutine);
        m_settleRoutine = StartCoroutine(WaitForDiceToSettle());
    }

    int GetFaceUp()
    {
        float bestDot = -1f;
        int bestValue = -1;

        foreach (var face in faces)
        {
            Vector3 worldNormal = transform.TransformDirection(face.localNormal);
            float dot = Vector3.Dot(worldNormal, Vector3.up);

            if (dot > bestDot)
            {
                bestDot = dot;
                bestValue = face.value;
            }
        }
        return bestValue;
    }

    IEnumerator WaitForDiceToSettle()
    {
        // Wait until the die stops moving
        while (!m_cmpRigidBody.IsSleeping())
        {
            yield return new WaitForFixedUpdate();
        }

        m_settleRoutine = null;
        if (m_rollManager == null || !m_rollManager.OwnsRoll(m_rollVersion)) yield break;
        int result = GetFaceUp();
        switch (m_diceFaceInfo)
        {
            case ResourceDice resourceDice:
                {
                    Debug.Log($"Resource Dice rolled: {GetFaceUp()}");
                    var faceInfo = resourceDice.m_lstDieFaces[result - 1];
                    DiceManager.ProcessDiceValue(name, m_owner, faceInfo);
                }
                break;
            case BurnDice burnDice:
                {
                    Debug.Log($"Burn Dice rolled: {GetFaceUp()}");
                    var faceInfo = burnDice.m_lstDieFaces[result - 1];
                    DiceManager.ProcessDiceValue(name, m_owner, faceInfo);
                }
                break;
            case TraversalDice traversalDice:
                DiceManager.ProcessDiceValue(name, new TraversalDieResult(traversalDice, result));
                break;
            default:
                Debug.LogError("Unknown dice type.");
                break;
        }
    }
}
