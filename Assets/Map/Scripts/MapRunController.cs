using System;
using System.Collections.Generic;
using System.Linq;
using GameUtility;
using UnityEngine;

namespace DungeonDice.Map
{
    /// <summary>
    /// Runs the map: owns the <see cref="MapRunState"/>, shows one screen per <see cref="MapPhase"/>,
    /// and hands Combat, Elite and Boss nodes to whoever listens for
    /// <see cref="EventNames.MapCombatRequested"/>. Screens call back into this class rather than
    /// changing the state themselves. Screens are built in code under this object's canvas.
    /// </summary>
    public class MapRunController : MonoBehaviour
    {
        public static MapRunController Instance { get; private set; }

        [SerializeField] private ActDefinition m_act;
        [Tooltip("The dice offered at the start; the player takes three of them.")]
        [SerializeField] private List<TraversalDice> m_startingDice = new();
        [Tooltip("Treasure nodes offer dice from this list.")]
        [SerializeField] private List<TraversalDice> m_rewardDice = new();
        [Min(1)] [SerializeField] private int m_rewardChoices = 2;
        [Range(0f, 1f)] [SerializeField] private float m_restHealFraction = 0.3f;
        [Tooltip("0 = a new random seed each run. Any other value repeats the same rewards every run.")]
        [SerializeField] private int m_seedOverride = 0;
        [SerializeField] private MapIcons m_icons;
        [Tooltip("Prototype party character assets, in combat slot order.")]
        [SerializeField] private List<BaseCharacters> m_partyCharacters = new();

        private readonly Dictionary<MapPhase, GameObject> m_screens = new();

        public MapRunState State { get; } = new();
        public MapPhase Phase => State.Phase;
        public IReadOnlyList<TraversalDice> StartingDice => m_startingDice;
        public MapIcons Icons => m_icons;
        public float RestHealFraction => m_restHealFraction;
        /// <summary>True while a listener that accepted the combat request is playing the fight.</summary>
        public bool CombatHandedOff { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            AddScreen<TraversalPickScreen>(MapPhase.TraversalPick);
            AddScreen<MapScreen>(MapPhase.Map);
            AddScreen<CombatStandInScreen>(MapPhase.Combat);
            AddScreen<RewardScreen>(MapPhase.Reward);
            AddScreen<RunEndScreen>(MapPhase.RunEnd);
            if (GetComponent<MapCombatCoordinator>() == null)
                gameObject.AddComponent<MapCombatCoordinator>();
        }

        private void Start()
        {
            StartRun(CreatePrototypeParty());
        }

        private IMapParty CreatePrototypeParty()
        {
            if (m_partyCharacters.Count == 0)
            {
                Debug.LogWarning("MapRunController: no prototype party configured; using the combat stand-in.");
                return null;
            }
            try
            {
                return new PrototypeParty(m_partyCharacters);
            }
            catch (ArgumentException exception)
            {
                Debug.LogError($"MapRunController: invalid prototype party: {exception.Message}");
                return null;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void AddScreen<T>(MapPhase phase) where T : MonoBehaviour
        {
            var screen = new GameObject(typeof(T).Name, typeof(RectTransform));
            screen.SetActive(false); // before AddComponent, so nothing builds until it is first shown
            screen.transform.SetParent(transform, false);
            screen.AddComponent<T>();
            m_screens[phase] = screen;
        }

        private void SetPhase(MapPhase phase)
        {
            State.Phase = phase;
            foreach (var pair in m_screens)
            {
                bool show = pair.Key == phase && !(phase == MapPhase.Combat && CombatHandedOff);
                if (pair.Value.activeSelf != show) pair.Value.SetActive(show);
            }
        }

        // ------------------------------------------------------------ run lifecycle

        /// <summary>Begin a run. <paramref name="party"/> may be null.</summary>
        public void StartRun(IMapParty party)
        {
            CombatHandedOff = false;
            int seed = m_seedOverride != 0 ? m_seedOverride : Environment.TickCount;
            State.StartNewRun(seed, party);
            Debug.Log($"Map run started, seed {seed}.");
            SetPhase(MapPhase.TraversalPick);
        }

        /// <summary>Swap the party in the middle of a run.</summary>
        public void SetParty(IMapParty party) => State.Party = party;

        /// <summary>Throw the current run away and start again.</summary>
        public void RestartRun() => StartRun(CreatePrototypeParty());

        /// <summary>Called by the dice pick screen; enters the act at its start node.</summary>
        public void ConfirmTraversalDice(IReadOnlyList<TraversalDice> dice)
        {
            if (dice == null || dice.Count != MapRunState.TraversalPickCount)
                throw new ArgumentException($"Pick exactly {MapRunState.TraversalPickCount} traversal dice.", nameof(dice));
            if (m_act == null)
            {
                Debug.LogError("MapRunController: no act assigned.");
                return;
            }
            State.SetTraversalDice(dice);
            State.EnterAct(m_act);
            SetPhase(MapPhase.Map);
        }

        // ------------------------------------------------------------ nodes

        /// <summary>Play the current node's content.</summary>
        public void EnterCurrentNode()
        {
            var node = State.CurrentNode;
            if (node == null || State.CurrentNodeResolved || State.Phase != MapPhase.Map) return;

            switch (node.type)
            {
                case NodeType.Combat:
                case NodeType.Elite:
                case NodeType.Boss:
                {
                    var request = new MapCombatRequest(node.name, node.type, State.Party, State.Rng);
                    CombatHandedOff = false;
                    State.Phase = MapPhase.Combat; // so a listener may report a result straight away
                    EventManager.TriggerEventImmediate(EventNames.MapCombatRequested, request);
                    if (State.Phase != MapPhase.Combat) break; // already resolved by the listener
                    CombatHandedOff = request.Accepted;
                    SetPhase(MapPhase.Combat);
                    break;
                }

                case NodeType.Rest:
                    State.LastNodeSummary = State.Party != null
                        ? State.Party.Rest(m_restHealFraction)
                        : "Rested. No party is connected yet, so nobody was healed.";
                    State.ResolveCurrentNode();
                    break;

                case NodeType.Treasure:
                {
                    var pool = m_rewardDice.Where(d => d != null).Distinct().ToList();
                    if (pool.Count == 0)
                    {
                        State.LastNodeSummary = "The treasure was empty.";
                        State.ResolveCurrentNode();
                        break;
                    }
                    State.Rng.Shuffle(pool);
                    State.PendingReward = pool.Take(m_rewardChoices).ToList();
                    SetPhase(MapPhase.Reward);
                    break;
                }

                default:
                    State.ResolveCurrentNode();
                    break;
            }
        }

        /// <summary>Return an accepted encounter to the stand-in after a transition failure.</summary>
        public void CombatTransitionFailed()
        {
            if (State.Phase != MapPhase.Combat || !CombatHandedOff) return;
            CombatHandedOff = false;
            SetPhase(MapPhase.Combat);
        }

        /// <summary>Call this when a fight ends. Winning opens the node's exits (or wins the run at the Boss); losing ends the run.</summary>
        public void ReportCombatResult(bool won)
        {
            var node = State.CurrentNode;
            if (State.Phase != MapPhase.Combat || node == null)
            {
                Debug.LogWarning("MapRunController: a combat result arrived, but no combat is in progress.");
                return;
            }
            CombatHandedOff = false;
            if (!won)
            {
                State.EndRun(RunOutcome.Defeat);
                SetPhase(MapPhase.RunEnd);
                return;
            }
            State.ResolveCurrentNode();
            State.LastNodeSummary = $"Victory at {node.name}.";
            if (node.type == NodeType.Boss)
            {
                State.EndRun(RunOutcome.Victory);
                SetPhase(MapPhase.RunEnd);
            }
            else
            {
                SetPhase(MapPhase.Map);
            }
        }

        /// <summary>The Treasure screen's choice.</summary>
        public void ChooseReward(int optionIndex)
        {
            var offer = State.PendingReward;
            if (offer == null || optionIndex < 0 || optionIndex >= offer.Count)
            {
                Debug.LogWarning("MapRunController: no such reward.");
                return;
            }
            State.AddTraversalDie(offer[optionIndex]);
            State.LastNodeSummary = $"Treasure: gained the {offer[optionIndex].m_displayName} die.";
            State.PendingReward = null;
            State.ResolveCurrentNode();
            SetPhase(MapPhase.Map);
        }

        /// <summary>Move along a resolved node's exit.</summary>
        public void TravelTo(int nodeIndex)
        {
            if (!State.CurrentNodeResolved)
            {
                Debug.LogWarning("MapRunController: resolve the current node before travelling.");
                return;
            }
            State.MoveTo(nodeIndex);
        }
    }
}
