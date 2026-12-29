#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace InfinityForge.EditorTools.AssetPipeline
{
    /// <summary>
    /// Import settings for every FBX under Assets/Game/Models/Generated (V2.2). Applied automatically, so the settings cannot drift:
    /// 1 unit = 1 m, no cameras/lights/animation/blend shapes, materials are NOT imported (the pipeline assigns shared IF_Env_* materials
    /// when it builds the prefab), no mesh compression, normals imported (flat shading comes from the file), no tangents, not readable
    /// (except the smoke marker, which the validator inspects).
    /// </summary>
    public class GeneratedAssetImporter : AssetPostprocessor
    {
        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(PipelinePaths.ModelsRoot + "/")) return;
            var mi = (ModelImporter)assetImporter;
            mi.bakeAxisConversion = true;   // identity node rotations (V2.3: part pivots/axes must be clean)
            mi.globalScale = 1f;
            mi.useFileScale = true;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importVisibility = false;
            mi.importBlendShapes = false;
            mi.importAnimation = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.isReadable = assetPath.Contains("/_Smoke/");
            mi.meshCompression = ModelImporterMeshCompression.Off;
            mi.importNormals = ModelImporterNormals.Import;
            mi.importTangents = ModelImporterTangents.None;
            mi.addCollider = false;
            mi.generateSecondaryUV = false;
            mi.optimizeMeshPolygons = false;
            mi.optimizeMeshVertices = false;
            mi.weldVertices = false;
        }
    }
}
#endif
