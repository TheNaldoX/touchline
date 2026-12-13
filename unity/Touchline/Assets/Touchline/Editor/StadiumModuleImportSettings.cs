using UnityEditor;

namespace Touchline.Editor
{
    // Modules de stade Blender (Resources/Models/Stadium) : maillage seul, matieres choisies par le code,
    // lisible (le jeu mesure l'orientation de la partie haute), sans compression ni animation.
    public sealed class StadiumModuleImportSettings : AssetPostprocessor
    {
        const string Folder="Assets/Touchline/Resources/Models/Stadium/";
        public override uint GetVersion()=>1;
        void OnPreprocessModel()
        {
            if(!assetPath.Replace('\\','/').StartsWith(Folder)||!assetPath.EndsWith(".fbx",System.StringComparison.OrdinalIgnoreCase))return;
            var importer=(ModelImporter)assetImporter;
            importer.materialImportMode=ModelImporterMaterialImportMode.None;importer.importAnimation=false;importer.importCameras=false;importer.importLights=false;
            importer.importBlendShapes=false;importer.isReadable=true;importer.meshCompression=ModelImporterMeshCompression.Off;importer.animationType=ModelImporterAnimationType.None;
            importer.addCollider=false;importer.generateSecondaryUV=false;importer.importNormals=ModelImporterNormals.Import;
        }
    }
}
