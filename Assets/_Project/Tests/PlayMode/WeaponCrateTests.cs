using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Vanguard.Tests
{
    public class WeaponCrateTests
    {
        private GameObject poolHost;
        private GameObject soldierPrefab;
        private GameObject projectilePrefab;
        private GameObject squadHost;
        private GameObject crateHost;
        private SquadManager squad;
        private SquadShooter shooter;
        private WeaponDataSO rifle;
        private WeaponDataSO shotgun;

        [SetUp]
        public void SetUp()
        {
            poolHost = new GameObject("PoolManagerTest");
            poolHost.AddComponent<PoolManager>();

            soldierPrefab = new GameObject("SoldierTest");
            soldierPrefab.SetActive(false);
            projectilePrefab = new GameObject("ProjectileTest");
            projectilePrefab.AddComponent<Projectile>();
            projectilePrefab.SetActive(false);

            rifle = ScriptableObject.CreateInstance<WeaponDataSO>();
            rifle.fireRate = 4f; rifle.damage = 10f; rifle.range = 25f; rifle.poolSize = 16;
            shotgun = ScriptableObject.CreateInstance<WeaponDataSO>();
            shotgun.displayName = "Shotgun";
            shotgun.fireRate = 1.5f; shotgun.damage = 6f; shotgun.projectileCount = 5;
            shotgun.spreadAngle = 15f; shotgun.range = 12f; shotgun.poolSize = 16;

            squadHost = new GameObject("SquadTest");
            squadHost.SetActive(false);
            squad = squadHost.AddComponent<SquadManager>();
            squad.Configure(soldierPrefab, null, 10);
            shooter = squadHost.AddComponent<SquadShooter>();
            shooter.Configure(squad, rifle, projectilePrefab);
            squadHost.SetActive(true);

            crateHost = new GameObject("CrateTest");
            crateHost.layer = LayerMask.NameToLayer(ProjectLayers.OBSTACLES);
            crateHost.transform.position = new Vector3(0f, 0f, 6f);
            BoxCollider box = crateHost.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(2f, 2f, 2f);
            crateHost.SetActive(false);
            Crate = crateHost.AddComponent<WeaponCrate>();
            Crate.Weapon = shotgun;
            SetField(Crate, "triggerCollider", box);
            SetField(Crate, "maxHealth", 30f);
            crateHost.SetActive(true);
        }

        private WeaponCrate Crate { get; set; }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(crateHost);
            Object.DestroyImmediate(squadHost);
            Object.DestroyImmediate(poolHost);
            Object.DestroyImmediate(soldierPrefab);
            Object.DestroyImmediate(projectilePrefab);
            Object.DestroyImmediate(rifle);
            Object.DestroyImmediate(shotgun);
        }

        private static void SetField(object target, string name, object value)
        {
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }

        [UnityTest]
        public IEnumerator Damage_BelowHealth_DoesNotBreak()
        {
            yield return null;

            Crate.ApplyProjectileDamage(10f, Vector3.zero);

            Assert.IsFalse(Crate.IsBroken);
            Assert.AreEqual(20f, Crate.Health);
            Assert.AreEqual(rifle, shooter.Weapon);
        }

        [UnityTest]
        public IEnumerator Destroyed_EquipsWeaponOnSquad_AndDisappears()
        {
            yield return null;
            bool brokenEvent = false;
            Crate.Broken += _ => brokenEvent = true;

            Crate.ApplyProjectileDamage(15f, Vector3.zero);
            Crate.ApplyProjectileDamage(15f, Vector3.zero);

            Assert.IsTrue(Crate.IsBroken);
            Assert.IsTrue(brokenEvent);
            Assert.AreEqual(shotgun, shooter.Weapon);
            Assert.IsFalse(crateHost.activeSelf);
            Assert.IsFalse(Crate.BlocksProjectiles);
        }

        [UnityTest]
        public IEnumerator ExtraDamageAfterBreak_DoesNotReEquip()
        {
            yield return null;
            Crate.ApplyProjectileDamage(100f, Vector3.zero);
            shooter.SetWeapon(rifle);

            Crate.ApplyProjectileDamage(100f, Vector3.zero);

            Assert.AreEqual(rifle, shooter.Weapon);
        }

        [UnityTest]
        public IEnumerator ShotByTheSquad_BreaksAndSwitchesToShotgun()
        {
            yield return new WaitForFixedUpdate();

            for (int i = 0; i < 600 && !Crate.IsBroken; i++)
            {
                shooter.Tick(0.01f);
                foreach (Projectile p in Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None))
                {
                    if (p.IsActive) p.Tick(0.01f);
                }
            }

            Assert.IsTrue(Crate.IsBroken, "O caixote deve ser destruído pelos tiros da tropa.");
            Assert.AreEqual(shotgun, shooter.Weapon);
        }

        [UnityTest]
        public IEnumerator ResetCrate_RestoresHealthAndCollider()
        {
            yield return null;
            Crate.ApplyProjectileDamage(100f, Vector3.zero);
            crateHost.SetActive(true);

            Crate.ResetCrate();

            Assert.IsFalse(Crate.IsBroken);
            Assert.AreEqual(30f, Crate.Health);
            Assert.IsTrue(Crate.BlocksProjectiles);
        }
    }
}
