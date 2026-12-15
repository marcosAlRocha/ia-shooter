using UnityEditor;
using UnityEngine;

namespace Vanguard.EditorTools
{
    /// <summary>Atalhos de teste manual no Editor (só funcionam em Play Mode).</summary>
    public static class DebugMenu
    {
        private const string SPAWN_BOSS = "Vanguard/Debug/Spawn Boss";
        private const float BOSS_START_Z = 30f;

        [MenuItem(SPAWN_BOSS)]
        public static void SpawnBoss()
        {
            PoolManager pool = PoolManager.Instance;
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BossSetup.BOSS_PREFAB_PATH);
            if (pool == null || prefab == null)
            {
                Debug.LogWarning("[Vanguard] PoolManager ou prefab do boss ausente. Rode Vanguard/Setup/Boss.");
                return;
            }

            pool.Register(prefab, 1, 2);
            GameObject instance = pool.Get(prefab, new Vector3(0f, 0f, BOSS_START_Z), Quaternion.identity);
            if (BossController.TryGet(instance, out BossController boss))
            {
                boss.Spawn(new Vector3(0f, 0f, BOSS_START_Z), 1f);
                Debug.Log("[Vanguard] Boss criado. Atire nele antes que encoste na tropa.");
            }
        }

        [MenuItem(SPAWN_BOSS, true)]
        private static bool ValidateSpawnBoss()
        {
            return Application.isPlaying;
        }

        // ---------------------------------------------------------------- Arma e tamanho da tropa (teste manual)

        private const string WEAPONS = "Assets/_Project/ScriptableObjects/Weapons/";

        private static void EquipWeapon(string assetName)
        {
            SquadShooter shooter = SquadShooter.Instance;
            WeaponDataSO weapon = AssetDatabase.LoadAssetAtPath<WeaponDataSO>($"{WEAPONS}{assetName}.asset");
            if (shooter == null || weapon == null)
            {
                Debug.LogWarning("[Vanguard] Atirador ou preset ausente. Dê Play na MainScene e rode Vanguard/Setup/Weapons.");
                return;
            }

            shooter.SetWeapon(weapon);
            Debug.Log($"[Vanguard] Arma equipada: {weapon.displayName} (o nome aparece sob o contador da tropa).");
        }

        private static void SetSquad(int count)
        {
            SquadManager squad = SquadManager.Instance;
            if (squad == null) return;

            squad.SetCount(count);
            Debug.Log($"[Vanguard] Tropa: {squad.ActiveCount} soldados.");
        }

        private static bool InPlayWithSquad()
        {
            return Application.isPlaying && SquadManager.Instance != null;
        }

        // Cada item tem seu próprio método de validação (só ativo em Play Mode com a tropa na cena).
        [MenuItem("Vanguard/Debug/Arma/Rifle")] private static void WeaponRifle() { EquipWeapon("Rifle"); }
        [MenuItem("Vanguard/Debug/Arma/Rifle", true)] private static bool CanWeaponRifle() { return InPlayWithSquad(); }

        [MenuItem("Vanguard/Debug/Arma/Shotgun")] private static void WeaponShotgun() { EquipWeapon("Shotgun"); }
        [MenuItem("Vanguard/Debug/Arma/Shotgun", true)] private static bool CanWeaponShotgun() { return InPlayWithSquad(); }

        [MenuItem("Vanguard/Debug/Arma/Minigun")] private static void WeaponMinigun() { EquipWeapon("Minigun"); }
        [MenuItem("Vanguard/Debug/Arma/Minigun", true)] private static bool CanWeaponMinigun() { return InPlayWithSquad(); }

        [MenuItem("Vanguard/Debug/Arma/Rocket Launcher")] private static void WeaponRocket() { EquipWeapon("RocketLauncher"); }
        [MenuItem("Vanguard/Debug/Arma/Rocket Launcher", true)] private static bool CanWeaponRocket() { return InPlayWithSquad(); }

        [MenuItem("Vanguard/Debug/Tropa/100 soldados")] private static void Squad100() { SetSquad(100); }
        [MenuItem("Vanguard/Debug/Tropa/100 soldados", true)] private static bool CanSquad100() { return InPlayWithSquad(); }

        [MenuItem("Vanguard/Debug/Tropa/300 soldados")] private static void Squad300() { SetSquad(300); }
        [MenuItem("Vanguard/Debug/Tropa/300 soldados", true)] private static bool CanSquad300() { return InPlayWithSquad(); }

        [MenuItem("Vanguard/Debug/Tropa/1000 soldados")] private static void Squad1000() { SetSquad(1000); }
        [MenuItem("Vanguard/Debug/Tropa/1000 soldados", true)] private static bool CanSquad1000() { return InPlayWithSquad(); }

        [MenuItem("Vanguard/Debug/Tropa/9999 soldados (maximo)")] private static void Squad9999() { SetSquad(9999); }
        [MenuItem("Vanguard/Debug/Tropa/9999 soldados (maximo)", true)] private static bool CanSquad9999() { return InPlayWithSquad(); }
    }
}
