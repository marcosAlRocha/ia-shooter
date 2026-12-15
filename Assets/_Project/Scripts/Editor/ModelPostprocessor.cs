using UnityEditor;

namespace Vanguard.EditorTools
{
    /// <summary>
    /// Configura sozinho a importação dos FBX de Assets/_Project/Art/Models (gerados pelo Blender):
    /// escala em metros, eixos já convertidos, sem materiais, animação, câmeras ou luzes (a cor vem dos Vertex Colors).
    /// </summary>
    public sealed class ModelPostprocessor : AssetPostprocessor
    {
        public const string MODELS_FOLDER = "Assets/_Project/Art/Models/";

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(MODELS_FOLDER)) return;

            ModelImporter importer = (ModelImporter)assetImporter;

            importer.globalScale = 1f;
            importer.useFileScale = true;      // o export já sai em metros
            importer.bakeAxisConversion = true; // vértices já no espaço do Unity, sem rotação de nó
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.None;
            importer.importBlendShapes = false;
            importer.importVisibility = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.meshCompression = ModelImporterMeshCompression.Off; // modelos minúsculos: compressão só estraga as cores
            importer.optimizeMeshPolygons = true;
            importer.optimizeMeshVertices = true;
            importer.weldVertices = false;     // sombreamento chapado: não unir vértices de faces diferentes
            importer.generateSecondaryUV = false;
            importer.isReadable = false;
        }
    }
}
