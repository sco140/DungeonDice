using System;
using System.Collections.Generic;
using System.Linq;
using GameUtility;
using NUnit.Framework;
using UnityEngine;

namespace DungeonDice.Map.Tests
{
    /// <summary>Map progress, the dice pick and the roll total, without a scene.</summary>
    public class MapRunStateTests
    {
        private readonly List<ScriptableObject> m_created = new();
        private ActDefinition m_act;

        [SetUp]
        public void SetUp()
        {
            m_act = ScriptableObject.CreateInstance<ActDefinition>();
            m_act.startNode = 0;
            m_act.nodes = PrototypeAct.BuildNodes();
            m_created.Add(m_act);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var so in m_created) UnityEngine.Object.DestroyImmediate(so);
            m_created.Clear();
        }

        private MapRunState ActiveRun()
        {
            var run = new MapRunState();
            run.StartNewRun(1);
            run.EnterAct(m_act);
            return run;
        }

        [Test]
        public void EnterAct_StartsAtAResolvedStartNode()
        {
            var run = ActiveRun();
            Assert.AreEqual(MapPhase.Map, run.Phase);
            Assert.AreEqual(NodeType.Start, run.CurrentNode.type);
            Assert.IsTrue(run.CurrentNodeResolved, "the Start node has no content");
            Assert.AreEqual(new[] { 0 }, run.VisitedNodes.ToArray());
        }

        [Test]
        public void MoveTo_MarksVisited_AndNeedsResolving()
        {
            var run = ActiveRun();
            run.MoveTo(2);
            Assert.IsFalse(run.CurrentNodeResolved);
            Assert.AreEqual(new[] { 0, 2 }, run.VisitedNodes.OrderBy(i => i).ToArray());
            run.ResolveCurrentNode();
            Assert.IsTrue(run.CurrentNodeResolved);
            Assert.Throws<ArgumentOutOfRangeException>(() => run.MoveTo(99));
        }

        [Test]
        public void StartNewRun_ForgetsTheLastRun()
        {
            var run = ActiveRun();
            run.AddTraversalDie(TestDice.Make(m_created, "Pilgrim", 1, 2, 3, 4, 5, 6));
            run.EndRun(RunOutcome.Victory);
            run.StartNewRun(2);
            Assert.AreEqual(RunOutcome.None, run.Outcome);
            Assert.AreEqual(0, run.TraversalDice.Count);
            Assert.IsNull(run.CurrentNode);
            Assert.AreEqual(2, run.Seed);
        }

        [Test]
        public void TraversalPick_TakesThreeDifferentDice_AndTogglesOff()
        {
            var pool = new[] { "Low", "Steady", "High", "Wild" }.Select(n => TestDice.Make(m_created, n, 1, 2, 3, 4, 5, 6)).ToArray();
            var pick = new TraversalPickSelection(pool, 3);
            Assert.IsTrue(pick.Toggle(pool[0]));
            Assert.IsTrue(pick.Toggle(pool[1]));
            Assert.IsTrue(pick.Toggle(pool[2]));
            Assert.IsTrue(pick.CanConfirm);
            Assert.IsFalse(pick.Toggle(pool[3]), "a fourth die is refused");
            Assert.IsTrue(pick.Toggle(pool[1]), "clicking a chosen die puts it back");
            Assert.IsFalse(pick.CanConfirm);
        }

        [Test]
        public void RollResult_AddsWhatTheFacesAreWorth_NotTheFaceNumbers()
        {
            var low = TestDice.Make(m_created, "Low Road", 1, 1, 2, 2, 3, 3);
            var high = TestDice.Make(m_created, "High Road", 4, 4, 5, 5, 6, 6);
            var roll = new TraversalRollResult(new[] { new TraversalDieResult(low, 6), new TraversalDieResult(high, 1) });
            Assert.AreEqual(7, roll.Total);
            Assert.AreEqual("3 + 4 = 7", roll.Breakdown);
        }
    }
}
