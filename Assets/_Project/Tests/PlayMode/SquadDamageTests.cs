using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Vanguard.Tests
{
    public class SquadDamageTests
    {
        private GameObject poolHost;
        private GameObject soldierPrefab;
        private GameObject squadHost;
        private GameObject gameManagerHost;
        private SquadManager squad;
        private GameManager gameManager;
        private IntEventSO damagedEvent;
        private GameEventSO eliminatedEvent;
        private IntEventSO stateEvent;
        private GameEventSO gameOverEvent;
        private readonly List<Object> extras = new List<Object>();

        private int lastDamage;
        private int damagedCalls;
        private int eliminatedCalls;
        private int gameOverCalls;

        [SetUp]
        public void SetUp()
        {
            lastDamage = 0;
            damagedCalls = 0;
            eliminatedCalls = 0;
            gameOverCalls = 0;

            damagedEvent = ScriptableObject.CreateInstance<IntEventSO>();
            eliminatedEvent = ScriptableObject.CreateInstance<GameEventSO>();
            stateEvent = ScriptableObject.CreateInstance<IntEventSO>();
            gameOverEvent = ScriptableObject.CreateInstance<GameEventSO>();
            damagedEvent.RegisterListener(v => { lastDamage = v; damagedCalls++; });
            eliminatedEvent.RegisterListener(() => eliminatedCalls++);
            gameOverEvent.RegisterListener(() => gameOverCalls++);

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
            SetField(squad, "squadDamaged", damagedEvent);
            SetField(squad, "squadEliminated", eliminatedEvent);
            squadHost.SetActive(true);

            gameManagerHost = new GameObject("GameManagerTest");
            gameManagerHost.SetActive(false);
            gameManager = gameManagerHost.AddComponent<GameManager>();
            SetField(gameManager, "squadEliminated", eliminatedEvent);
            SetField(gameManager, "gameStateChanged", stateEvent);
            SetField(gameManager, "gameOver", gameOverEvent);
            gameManagerHost.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in extras) Object.DestroyImmediate(o);
            extras.Clear();
            Object.DestroyImmediate(gameManagerHost);
            Object.DestroyImmediate(squadHost);
            Object.DestroyImmediate(poolHost);
            Object.DestroyImmediate(soldierPrefab);
            Object.DestroyImmediate(damagedEvent);
            Object.DestroyImmediate(eliminatedEvent);
            Object.DestroyImmediate(stateEvent);
            Object.DestroyImmediate(gameOverEvent);
        }

        private static void SetField(object target, string name, object value)
        {
            target.GetType()
                .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(target, value);
        }

        private GameObject CreateHazard(string name, string layer, Vector3 position)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerMask.NameToLayer(layer);
            go.transform.position = position;
            BoxCollider box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(2f, 2f, 2f);
            extras.Add(go);
            return go;
        }

        // ---------------------------------------------------------------- Dano direto

        [UnityTest]
        public IEnumerator TakeDamage_RemovesSoldiers_AndPublishesLoss()
        {
            yield return null;

            int lost = squad.TakeDamage(4);

            Assert.AreEqual(4, lost);
            Assert.AreEqual(6, squad.ActiveCount);
            Assert.AreEqual(6, squad.VisibleCount);
            Assert.AreEqual(4, lastDamage);
            Assert.AreEqual(1, damagedCalls);
            Assert.AreEqual(0, eliminatedCalls);
        }

        [UnityTest]
        public IEnumerator TakeDamage_BeyondCount_ReportsOnlyEffectiveLoss()
        {
            yield return null;

            int lost = squad.TakeDamage(500);

            Assert.AreEqual(10, lost);
            Assert.AreEqual(10, lastDamage);
            Assert.AreEqual(0, squad.ActiveCount);
        }

        [UnityTest]
        public IEnumerator Crush_RemovesFractionRoundedUp()
        {
            yield return null;

            int lost = squad.Crush(0.25f);

            Assert.AreEqual(3, lost); // ceil(10 * 0.25)
            Assert.AreEqual(7, squad.ActiveCount);
        }

        [UnityTest]
        public IEnumerator Damage_WhenAlreadyEmpty_DoesNothing()
        {
            yield return null;
            squad.SetCount(0);
            damagedCalls = 0;

            Assert.AreEqual(0, squad.TakeDamage(5));
            Assert.AreEqual(0, damagedCalls);
        }

        // ---------------------------------------------------------------- Derrota

        [UnityTest]
        public IEnumerator ReachingZero_RaisesEliminatedOnce()
        {
            yield return null;

            squad.TakeDamage(10);
            squad.TakeDamage(10);

            Assert.AreEqual(0, squad.ActiveCount);
            Assert.AreEqual(1, eliminatedCalls);
        }

        [UnityTest]
        public IEnumerator InitialZero_DoesNotRaiseEliminated()
        {
            yield return null;
            squad.SetCount(0);
            eliminatedCalls = 0;

            squad.SetCount(0);
            squad.SetCount(5);

            Assert.AreEqual(0, eliminatedCalls);
        }

        [UnityTest]
        public IEnumerator GateSubtractToZero_AlsoEliminates()
        {
            yield return null;

            squad.SetCount(GateMath.Apply(GateOperation.Subtract, 50, squad.ActiveCount));

            Assert.AreEqual(0, squad.ActiveCount);
            Assert.AreEqual(1, eliminatedCalls);
        }

        [UnityTest]
        public IEnumerator Eliminated_WhilePlaying_MovesGameManagerToGameOver()
        {
            yield return null;
            Assert.IsTrue(gameManager.SetState(GameState.Playing));

            squad.TakeDamage(10);

            Assert.AreEqual(GameState.GameOver, gameManager.State);
            Assert.AreEqual(1, gameOverCalls);
        }

        [UnityTest]
        public IEnumerator Eliminated_WhileInMenu_DoesNotChangeState()
        {
            yield return null;

            squad.TakeDamage(10);

            Assert.AreEqual(GameState.Menu, gameManager.State);
            Assert.AreEqual(0, gameOverCalls);
        }

        // ---------------------------------------------------------------- Contato por física

        [UnityTest]
        public IEnumerator EnemyContact_ByPhysics_RemovesSoldiersOnce()
        {
            yield return null;
            EnemyDataSO data = ScriptableObject.CreateInstance<EnemyDataSO>();
            data.contactDamage = 3;
            extras.Add(data);

            GameObject enemy = CreateHazard("Enemy", ProjectLayers.ENEMIES, new Vector3(0f, 0f, 30f));
            enemy.SetActive(false);
            ContactDamage contact = enemy.AddComponent<ContactDamage>();
            contact.Data = data;
            SetField(contact, "triggerCollider", enemy.GetComponent<Collider>());
            enemy.SetActive(true);

            squadHost.transform.position = new Vector3(0f, 0f, 30f);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.AreEqual(7, squad.ActiveCount);
            Assert.IsTrue(contact.IsConsumed);
            Assert.AreEqual(1, damagedCalls);
        }

        [UnityTest]
        public IEnumerator ConcreteContact_ByPhysics_CrushesFraction()
        {
            yield return null;
            squad.SetCount(100);
            ObstacleDataSO data = ScriptableObject.CreateInstance<ObstacleDataSO>();
            data.crushFraction = 0.3f;
            extras.Add(data);

            GameObject obstacle = CreateHazard("Concrete", ProjectLayers.OBSTACLES, new Vector3(0f, 0f, 40f));
            obstacle.SetActive(false);
            CrushObstacle crush = obstacle.AddComponent<CrushObstacle>();
            crush.Data = data;
            SetField(crush, "triggerCollider", obstacle.GetComponent<Collider>());
            obstacle.SetActive(true);

            squadHost.transform.position = new Vector3(0f, 0f, 40f);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.AreEqual(70, squad.ActiveCount);
            Assert.IsTrue(crush.IsConsumed);
        }

        // Issue 6.16: o trigger da tropa é um quadrado maior que a formação; o dano exige tocar o círculo.
        private ContactDamage CreateEnemyAt(Vector3 position, out BoxCollider box)
        {
            EnemyDataSO data = ScriptableObject.CreateInstance<EnemyDataSO>();
            data.contactDamage = 3;
            extras.Add(data);

            GameObject enemy = CreateHazard("Enemy", ProjectLayers.ENEMIES, position);
            enemy.SetActive(false);
            box = enemy.GetComponent<BoxCollider>();
            box.size = new Vector3(0.9f, 0.9f, 0.9f);
            ContactDamage contact = enemy.AddComponent<ContactDamage>();
            contact.Data = data;
            SetField(contact, "triggerCollider", box);
            enemy.SetActive(true);
            return contact;
        }

        private void MakeSquadTriggerLikeTheGame()
        {
            squad.SetCount(100);
            BoxCollider squadBox = squadHost.GetComponent<BoxCollider>();
            float half = SquadContact.TriggerHalfSize(squad.VisibleCount, 0.28f);
            squadBox.size = new Vector3(half * 2f, 1f, half * 2f);
        }

        [UnityTest]
        public IEnumerator EnemyInTheCornerOfTheBox_NotTouchingTheFormation_DoesNoDamage()
        {
            yield return null;
            squadHost.transform.position = new Vector3(0f, 0f, 50f);
            MakeSquadTriggerLikeTheGame();

            // Canto do quadrado: dentro da caixa antiga, a ~3,6 m do centro (círculo de ~3 m).
            ContactDamage contact = CreateEnemyAt(new Vector3(3.0f, 0f, 53.0f), out BoxCollider enemyBox);

            for (int i = 0; i < 4; i++) yield return new WaitForFixedUpdate();
            Physics.SyncTransforms();
            Assert.IsTrue(squadHost.GetComponent<BoxCollider>().bounds.Intersects(enemyBox.bounds),
                "o caso só vale se o trigger quadrado (antigo) já tocasse o inimigo");

            Assert.AreEqual(100, squad.ActiveCount);
            Assert.IsFalse(contact.IsConsumed);
            Assert.AreEqual(0, damagedCalls);
        }

        [UnityTest]
        public IEnumerator EnemyArrivingAtAnIdleSquad_AfterItWouldSleep_StillDamagesOnTouch()
        {
            yield return null;
            squadHost.transform.position = new Vector3(0f, 0f, 50f);
            MakeSquadTriggerLikeTheGame();
            ContactDamage contact = CreateEnemyAt(new Vector3(0f, 0f, 62f), out BoxCollider enemyBox);

            // Tropa parada tempo suficiente para um Rigidbody comum dormir.
            yield return new WaitForSeconds(0.7f);
            Assert.AreEqual(100, squad.ActiveCount);

            // O inimigo chega pela frente e toca o círculo (z mín. 2,55 m, raio ~3 m).
            enemyBox.transform.position = new Vector3(0f, 0f, 53.0f);
            for (int i = 0; i < 4; i++) yield return new WaitForFixedUpdate();
            yield return null;

            Assert.IsTrue(contact.IsConsumed);
            Assert.AreEqual(97, squad.ActiveCount);
            Assert.AreEqual(1, damagedCalls);
        }

        [UnityTest]
        public IEnumerator DodgedObstacle_NoContact_NoDamage()
        {
            yield return null;
            ObstacleDataSO data = ScriptableObject.CreateInstance<ObstacleDataSO>();
            extras.Add(data);

            GameObject obstacle = CreateHazard("Concrete", ProjectLayers.OBSTACLES, new Vector3(20f, 0f, 40f));
            obstacle.SetActive(false);
            CrushObstacle crush = obstacle.AddComponent<CrushObstacle>();
            crush.Data = data;
            obstacle.SetActive(true);

            squadHost.transform.position = new Vector3(0f, 0f, 40f); // desviou: 20 m ao lado
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.AreEqual(10, squad.ActiveCount);
            Assert.IsFalse(crush.IsConsumed);
        }
    }
}
