using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Vanguard.Tests
{
    /// <summary>Valida a matemática de dispersão e os presets reais gerados por Vanguard/Setup/Weapons.</summary>
    public class WeaponTests
    {
        private const string FOLDER = "Assets/_Project/ScriptableObjects/Weapons/";

        private static WeaponDataSO Load(string name)
        {
            WeaponDataSO weapon = AssetDatabase.LoadAssetAtPath<WeaponDataSO>(FOLDER + name + ".asset");
            Assert.NotNull(weapon, $"Preset '{name}' ausente: rode Vanguard/Setup/Weapons.");
            return weapon;
        }

        // ---- GetAngle
        [Test]
        public void GetAngle_WithoutSpread_IsAlwaysZero()
        {
            WeaponDataSO w = ScriptableObject.CreateInstance<WeaponDataSO>();
            w.spreadAngle = 0f;

            Assert.AreEqual(0f, w.GetAngle(0, 1));
            Assert.AreEqual(0f, w.GetAngle(3, 5));
            Object.DestroyImmediate(w);
        }

        [Test]
        public void GetAngle_Fixed_DistributesEvenlyAcrossCone()
        {
            WeaponDataSO w = ScriptableObject.CreateInstance<WeaponDataSO>();
            w.spreadAngle = 15f;
            w.spreadMode = SpreadMode.Fixed;

            float[] expected = { -15f, -7.5f, 0f, 7.5f, 15f };
            for (int i = 0; i < 5; i++) Assert.AreEqual(expected[i], w.GetAngle(i, 5), 1e-4f);
            Object.DestroyImmediate(w);
        }

        [Test]
        public void GetAngle_Random_StaysInsideCone_AndVaries()
        {
            WeaponDataSO w = ScriptableObject.CreateInstance<WeaponDataSO>();
            w.spreadAngle = 3f;
            w.spreadMode = SpreadMode.Random;

            float min = float.MaxValue, max = float.MinValue;
            for (int i = 0; i < 500; i++)
            {
                float a = w.GetAngle(0, 1);
                Assert.That(a, Is.InRange(-3f, 3f));
                min = Mathf.Min(min, a);
                max = Mathf.Max(max, a);
            }

            Assert.Less(min, -1f);
            Assert.Greater(max, 1f);
            Object.DestroyImmediate(w);
        }

        [Test]
        public void FireInterval_IsInverseOfFireRate()
        {
            WeaponDataSO w = ScriptableObject.CreateInstance<WeaponDataSO>();
            w.fireRate = 4f;

            Assert.AreEqual(0.25f, w.FireInterval, 1e-5f);
            Object.DestroyImmediate(w);
        }

        // ---- Presets (CLAUDE.md §5.2)
        [Test]
        public void Rifle_IsSingleShot_MediumRate()
        {
            WeaponDataSO rifle = Load("Rifle");

            Assert.AreEqual(1, rifle.projectileCount);
            Assert.AreEqual(0f, rifle.spreadAngle);
            Assert.AreEqual(0f, rifle.splashRadius);
            Assert.AreEqual(25f, rifle.range, "Alcance de 25 m do disparo automático.");
        }

        [Test]
        public void Shotgun_Fires5Pellets_InPlusMinus15Cone_ShortRange()
        {
            WeaponDataSO shotgun = Load("Shotgun");
            WeaponDataSO rifle = Load("Rifle");

            Assert.AreEqual(5, shotgun.projectileCount);
            Assert.AreEqual(15f, shotgun.spreadAngle);
            Assert.AreEqual(SpreadMode.Fixed, shotgun.spreadMode);
            Assert.Less(shotgun.range, rifle.range);
        }

        [Test]
        public void Minigun_IsSingleShot_3xRifleRate_PlusMinus3Spread()
        {
            WeaponDataSO minigun = Load("Minigun");
            WeaponDataSO rifle = Load("Rifle");

            Assert.AreEqual(1, minigun.projectileCount);
            Assert.AreEqual(rifle.fireRate * 3f, minigun.fireRate, 1e-4f);
            Assert.AreEqual(3f, minigun.spreadAngle);
            Assert.AreEqual(SpreadMode.Random, minigun.spreadMode);
        }

        [Test]
        public void RocketLauncher_IsSlow_WithSplash()
        {
            WeaponDataSO rocket = Load("RocketLauncher");
            WeaponDataSO rifle = Load("Rifle");

            Assert.Less(rocket.fireRate, rifle.fireRate);
            Assert.Greater(rocket.splashRadius, 0f);
            Assert.NotNull(rocket.projectilePrefab);
        }

        [Test]
        public void AllPresets_HaveValidProjectilePrefabs_WithoutPhysicsComponents()
        {
            foreach (string name in new[] { "Rifle", "Shotgun", "Minigun", "RocketLauncher" })
            {
                GameObject prefab = Load(name).projectilePrefab;

                Assert.NotNull(prefab, $"{name} sem projétil próprio.");
                Assert.NotNull(prefab.GetComponent<Projectile>());
                Assert.IsNull(prefab.GetComponent<Rigidbody>(), "Projétil não pode ter Rigidbody (CLAUDE.md §3.3).");
                Assert.IsNull(prefab.GetComponent<Collider>(), "Projétil não pode ter Collider.");
            }
        }

        [Test]
        public void EachWeapon_HasItsOwnLookingProjectile()
        {
            string[] names = { "Rifle", "Shotgun", "Minigun", "RocketLauncher" };
            System.Collections.Generic.HashSet<GameObject> prefabs = new System.Collections.Generic.HashSet<GameObject>();
            System.Collections.Generic.HashSet<Color> colors = new System.Collections.Generic.HashSet<Color>();

            foreach (string name in names)
            {
                GameObject prefab = Load(name).projectilePrefab;
                prefabs.Add(prefab);
                colors.Add(prefab.GetComponent<MeshRenderer>().sharedMaterial.GetColor("_BaseColor"));
            }

            Assert.AreEqual(4, prefabs.Count, "Um prefab por arma: dá para saber qual arma está atirando.");
            Assert.AreEqual(4, colors.Count, "Cada arma com sua cor.");
        }

        [Test]
        public void ProjectileLength_PointsAlongTheShot_ForTheElongatedWeapons()
        {
            foreach (string name in new[] { "Rifle", "Minigun", "RocketLauncher" })
            {
                Vector3 scale = Load(name).projectilePrefab.transform.localScale;
                Assert.Greater(scale.z, scale.x * 2f, $"{name}: projétil alongado no sentido do tiro (eixo Z).");
            }
        }

        [Test]
        public void SquadPrefab_ShowsTheCurrentWeaponName()
        {
            GameObject squad = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Squad/Squad.prefab");
            SerializedObject so = new SerializedObject(squad.GetComponent<SquadShooter>());

            Assert.NotNull(so.FindProperty("weaponLabel").objectReferenceValue, "Nome da arma sob o contador da tropa.");
        }
    }
}
