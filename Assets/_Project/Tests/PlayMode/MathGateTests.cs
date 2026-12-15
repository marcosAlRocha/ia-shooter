using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace Vanguard.Tests
{
    public class MathGateTests
    {
        private GameObject poolHost;
        private GameObject soldierPrefab;
        private GameObject squadHost;
        private SquadManager squad;
        private readonly System.Collections.Generic.List<GameObject> gateObjects = new System.Collections.Generic.List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            poolHost = new GameObject("PoolManagerTest");
            poolHost.AddComponent<PoolManager>();

            soldierPrefab = new GameObject("SoldierTest");
            soldierPrefab.SetActive(false);

            squadHost = new GameObject("SquadTest");
            squadHost.layer = LayerMask.NameToLayer(ProjectLayers.SQUAD);
            Rigidbody body = squadHost.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            BoxCollider box = squadHost.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(2f, 1f, 2f);

            squadHost.SetActive(false);
            squad = squadHost.AddComponent<SquadManager>();
            squad.Configure(soldierPrefab, null, 10);
            squadHost.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject g in gateObjects) Object.DestroyImmediate(g);
            gateObjects.Clear();
            Object.DestroyImmediate(squadHost);
            Object.DestroyImmediate(poolHost);
            Object.DestroyImmediate(soldierPrefab);
        }

        private MathGate CreateGate(GateOperation op, int value, bool evolvable, int step, Vector3 position,
            TMP_Text label = null)
        {
            GameObject go = new GameObject($"Gate_{op}");
            go.layer = LayerMask.NameToLayer(ProjectLayers.GATES);
            go.transform.position = position;
            BoxCollider box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(2f, 2f, 2f);

            go.SetActive(false);
            MathGate gate = go.AddComponent<MathGate>();
            SetField(gate, "triggerCollider", box);
            if (label != null) SetField(gate, "label", label);
            gate.Setup(op, value, evolvable, step);
            go.SetActive(true);

            gateObjects.Add(go);
            return gate;
        }

        private static void SetField(object target, string name, object value)
        {
            target.GetType()
                .GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(target, value);
        }

        [UnityTest]
        public IEnumerator Activate_AppliesOperationToSquad()
        {
            yield return null;
            MathGate gate = CreateGate(GateOperation.Multiply, 3, false, 0, new Vector3(0f, 0f, 50f));

            Assert.IsTrue(gate.Activate(squad));

            Assert.AreEqual(30, squad.ActiveCount);
            Assert.IsTrue(gate.IsConsumed);
        }

        [UnityTest]
        public IEnumerator Activate_DisablesBothCollidersOfThePair_InTheSameCall()
        {
            yield return null;
            MathGate left = CreateGate(GateOperation.Add, 5, false, 0, new Vector3(-3f, 0f, 50f));
            MathGate right = CreateGate(GateOperation.Multiply, 2, false, 0, new Vector3(3f, 0f, 50f));
            left.PairedGate = right;
            right.PairedGate = left;

            left.Activate(squad);

            Assert.AreEqual(15, squad.ActiveCount);
            Assert.IsTrue(left.IsConsumed);
            Assert.IsTrue(right.IsConsumed);
            Assert.IsFalse(left.GetComponent<Collider>().enabled);
            Assert.IsFalse(right.GetComponent<Collider>().enabled);

            // O par não pode ser ativado depois (sem dupla ativação).
            Assert.IsFalse(right.Activate(squad));
            Assert.AreEqual(15, squad.ActiveCount);
        }

        [UnityTest]
        public IEnumerator Evolvable_HitsIncreaseValue_AndFlipFavorabilityAtZero()
        {
            yield return null;
            MathGate gate = CreateGate(GateOperation.Add, -10, true, 5, new Vector3(0f, 0f, 50f));
            Assert.IsFalse(gate.IsFavorable);

            gate.OnProjectileHit();
            Assert.AreEqual(-5, gate.Value);
            Assert.IsFalse(gate.IsFavorable);

            gate.OnProjectileHit();
            Assert.AreEqual(0, gate.Value);
            Assert.IsTrue(gate.IsFavorable);

            gate.Activate(squad);
            Assert.AreEqual(10, squad.ActiveCount); // +0
        }

        [UnityTest]
        public IEnumerator NonEvolvable_IgnoresProjectileHits()
        {
            yield return null;
            MathGate gate = CreateGate(GateOperation.Add, 10, false, 5, new Vector3(0f, 0f, 50f));

            Assert.IsFalse(gate.OnProjectileHit());
            Assert.AreEqual(10, gate.Value);
        }

        [UnityTest]
        public IEnumerator ResetGate_RestoresValueAndCollider()
        {
            yield return null;
            MathGate gate = CreateGate(GateOperation.Add, -10, true, 5, new Vector3(0f, 0f, 50f));
            gate.OnProjectileHit();
            gate.Activate(squad);

            gate.ResetGate();

            Assert.AreEqual(-10, gate.Value);
            Assert.IsFalse(gate.IsConsumed);
            Assert.IsTrue(gate.GetComponent<Collider>().enabled);
        }

        [UnityTest]
        public IEnumerator Trigger_WhenSquadOverlapsGate_AppliesOperation()
        {
            yield return null;
            MathGate gate = CreateGate(GateOperation.Add, 7, false, 0, new Vector3(0f, 0f, 20f));

            // Move a tropa (Rigidbody kinematic) para dentro do trigger e deixa a física rodar.
            squadHost.transform.position = new Vector3(0f, 0f, 20f);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.AreEqual(17, squad.ActiveCount);
            Assert.IsTrue(gate.IsConsumed);
        }

        [UnityTest]
        public IEnumerator Label_ShowsFormattedValue_WithoutDecimals()
        {
            yield return null;
            GameObject labelObject = new GameObject("LabelTest");
            gateObjects.Add(labelObject);
            TextMeshPro label = labelObject.AddComponent<TextMeshPro>();

            CreateGate(GateOperation.Add, 12, false, 0, new Vector3(0f, 0f, 50f), label);
            label.ForceMeshUpdate();

            Assert.AreEqual("+12", label.GetParsedText());
        }

        // ---------------------------------------------------------------- Evolução por dano acumulado

        [UnityTest]
        public IEnumerator EvolveByDamage_AccumulatesUntilAStep()
        {
            yield return null;
            MathGate gate = CreateGate(GateOperation.Add, -10, true, 5, new Vector3(0f, 0f, 50f));

            Assert.IsFalse(gate.EvolveByDamage(4f));
            Assert.IsFalse(gate.EvolveByDamage(4f));
            Assert.AreEqual(-10, gate.Value, "8 de dano ainda não completa um passo (10).");

            Assert.IsTrue(gate.EvolveByDamage(4f)); // 12 acumulados: um passo, sobram 2
            Assert.AreEqual(-5, gate.Value);

            gate.EvolveByDamage(8f); // 2 + 8 = 10: mais um passo
            Assert.AreEqual(0, gate.Value);
        }

        [UnityTest]
        public IEnumerator Evolution_IsTheSame_ForManySmallHitsAndOneBigHit()
        {
            yield return null;
            MathGate many = CreateGate(GateOperation.Add, -20, true, 3, new Vector3(-3f, 0f, 50f));
            MathGate one = CreateGate(GateOperation.Add, -20, true, 3, new Vector3(3f, 0f, 50f));

            for (int i = 0; i < 40; i++) many.EvolveByDamage(1f); // 40 projéteis de 1
            one.EvolveByDamage(40f);                            // 1 projétil de 40

            Assert.AreEqual(one.Value, many.Value, "O ritmo depende do poder de fogo, não do número de projéteis.");
            Assert.AreEqual(-8, one.Value, "4 passos de 3");
        }

        [UnityTest]
        public IEnumerator Evolution_StopsAtTheCap_AndStopsAbsorbingShots()
        {
            yield return null;
            MathGate gate = CreateGate(GateOperation.Add, -10, true, 5, new Vector3(0f, 0f, 50f));
            Assert.IsTrue(gate.BlocksProjectiles);

            gate.EvolveByDamage(100000f); // fogo de uma tropa enorme

            Assert.AreEqual(10, gate.Value, "Teto: |valor inicial|. Atirar não fabrica soldados sem limite.");
            Assert.IsTrue(gate.IsMaxedOut);
            Assert.IsFalse(gate.BlocksProjectiles, "No limite, o portão deixa os tiros passarem para o que vem atrás.");
            Assert.IsFalse(gate.EvolveByDamage(50f));
            Assert.IsFalse(gate.OnProjectileHit());
        }

        [UnityTest]
        public IEnumerator EvolveByDamage_IgnoresNonEvolvableAndConsumedGates()
        {
            yield return null;
            MathGate fixedGate = CreateGate(GateOperation.Add, -10, false, 5, new Vector3(-3f, 0f, 50f));
            MathGate used = CreateGate(GateOperation.Add, -10, true, 5, new Vector3(3f, 0f, 50f));
            used.Activate(squad);

            Assert.IsFalse(fixedGate.EvolveByDamage(100f));
            Assert.IsFalse(used.EvolveByDamage(100f));
            Assert.AreEqual(-10, fixedGate.Value);
        }

        [UnityTest]
        public IEnumerator ResetGate_ClearsTheAccumulatedDamage()
        {
            yield return null;
            MathGate gate = CreateGate(GateOperation.Add, -10, true, 5, new Vector3(0f, 0f, 50f));
            gate.EvolveByDamage(9f);

            gate.ResetGate();
            gate.EvolveByDamage(2f); // 9 sobrando + 2 = 11 evoluiria; zerado, não

            Assert.AreEqual(-10, gate.Value);
        }
    }
}
