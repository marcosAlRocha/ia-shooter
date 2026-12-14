using UnityEditor;
using UnityEngine;

namespace Vanguard.EditorTools
{
    /// <summary>
    /// Menu Vanguard/Setup/Damage: cria os ScriptableObjects base de balanceamento de dano
    /// (inimigo comum e obstáculo de concreto). Os prefabs vêm de Vanguard/Setup/Enemies. Idempotente.
    /// </summary>
    public static class DamageSetup
    {
        private const string DATA_FOLDER = "Assets/_Project/ScriptableObjects/Enemies";
        private const string ENEMY_DATA_PATH = DATA_FOLDER + "/Enemy_Common.asset";
        private const string OBSTACLE_DATA_PATH = DATA_FOLDER + "/Obstacle_Concrete.asset";

        [MenuItem("Vanguard/Setup/Damage")]
        public static void Apply()
        {
            if (!AssetDatabase.IsValidFolder(DATA_FOLDER))
            {
                AssetDatabase.CreateFolder("Assets/_Project/ScriptableObjects", "Enemies");
            }

            LoadOrCreate<EnemyDataSO>(ENEMY_DATA_PATH);
            LoadOrCreate<ObstacleDataSO>(OBSTACLE_DATA_PATH);

            AssetDatabase.SaveAssets();
            Debug.Log("[Vanguard] Setup de dano concluído (EnemyDataSO e ObstacleDataSO).");
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
