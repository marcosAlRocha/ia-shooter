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
    }
}
