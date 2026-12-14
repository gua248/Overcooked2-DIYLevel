using AssetBundles;
using LevelEditorStub;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace OC2DIYLevel
{
    public static class PseudoPrefabManagerBase
    {
        public static Dictionary<string, Material> editedMaterials = new Dictionary<string, Material>();

        public static bool IsInCustomScene
        {
            get
            {
                return PseudoPrefabManager.isInCustomLevel || WorldMapPseudoPrefabManager.isInCustomWorldMap;
            }
        }

        public static void ResetAllPseudoPrefabs()
        {
            Stub[] stubs = GameObject.FindObjectsOfType<Stub>();
            foreach (var stub in stubs)
            {
                if (stub.GetType() == typeof(PseudoPrefabStub))
                    stub.gameObject.AddComponent<PseudoPrefab>();
                else if (stub.GetType() == typeof(PseudoPrefabDispenserStub))
                    stub.gameObject.AddComponent<PseudoPrefabDispenser>();
                else if (stub.GetType() == typeof(PseudoPrefabCookingUtensilStub))
                    stub.gameObject.AddComponent<PseudoPrefabCookingUtensil>();
                else if (stub.GetType() == typeof(PseudoPrefabPlateReturnStub))
                    stub.gameObject.AddComponent<PseudoPrefabPlateReturn>();
                else if (stub.GetType() == typeof(PseudoPrefabPlayerStub))
                    stub.gameObject.AddComponent<PseudoPrefabPlayer>();
                else if (stub.GetType() == typeof(PseudoPrefabServingStationStub))
                    stub.gameObject.AddComponent<PseudoPrefabServingStation>();
                else if (stub.GetType() == typeof(PseudoPrefabCleanPlateStackStub))
                    stub.gameObject.AddComponent<PseudoPrefabCleanPlateStack>();
                else if (stub.GetType() == typeof(PseudoPrefabNPCStub))
                    stub.gameObject.AddComponent<PseudoPrefabNPC>();
                else if (stub.GetType() == typeof(PseudoPrefabMeshWithMaterialStub))
                    stub.gameObject.AddComponent<PseudoPrefabMeshWithMaterial>();
                else if (stub.GetType() == typeof(PseudoPrefabFlamethrowerStub))
                    stub.gameObject.AddComponent<PseudoPrefabFlamethrower>();
                else if (stub.GetType() == typeof(PseudoPrefabAttachingFoodSpawnerStub))
                    stub.gameObject.AddComponent<PseudoPrefabAttachingFoodSpawner>();
                else if (stub.GetType() == typeof(PseudoPrefabTravelatorStub))
                    stub.gameObject.AddComponent<PseudoPrefabTravelator>();
                else if (stub.GetType() == typeof(PseudoPrefabTeleportalStub))
                    stub.gameObject.AddComponent<PseudoPrefabTeleportal>();
                else if (stub.GetType() == typeof(PseudoPrefabConveyorStub))
                    stub.gameObject.AddComponent<PseudoPrefabConveyor>();
                else if (stub.GetType() == typeof(PseudoPrefabTerminalStub))
                    stub.gameObject.AddComponent<PseudoPrefabTerminal>();
                else if (stub.GetType() == typeof(PseudoPrefabMarkerStub))
                    stub.gameObject.AddComponent<PseudoPrefabMarker>();
                else if (stub.GetType() == typeof(PseudoPrefabSwitchStub))
                    stub.gameObject.AddComponent<PseudoPrefabSwitch>();
                else if (stub.GetType() == typeof(PseudoPrefabPressureSwitchStub))
                    stub.gameObject.AddComponent<PseudoPrefabPressureSwitch>();
                else if (stub.GetType() == typeof(PseudoPrefabBurnerStub))
                    stub.gameObject.AddComponent<PseudoPrefabBurner>();
                else if (stub.GetType() == typeof(PseudoPrefabReplaceMaterialStub))
                    stub.gameObject.AddComponent<PseudoPrefabReplaceMaterial>();
                else if (stub.GetType() == typeof(PseudoPrefabIngredientSprayStub))
                    stub.gameObject.AddComponent<PseudoPrefabIngredientSpray>();
                else if (stub.GetType() == typeof(PseudoPrefabToggleSwitchStub))
                    stub.gameObject.AddComponent<PseudoPrefabToggleSwitch>();
                else if (stub.GetType() == typeof(PseudoPrefabHeatedOvenStub))
                    stub.gameObject.AddComponent<PseudoPrefabHeatedOven>();
                else if (stub.GetType() == typeof(PseudoPrefabAutoWorkstationStub))
                    stub.gameObject.AddComponent<PseudoPrefabAutoWorkstation>();
                else if (stub.GetType() == typeof(PseudoPrefabLockableStub))
                    stub.gameObject.AddComponent<PseudoPrefabLockable>();
                else if (stub.GetType() == typeof(PseudoPrefabServingStationHordeStub))
                    stub.gameObject.AddComponent<PseudoPrefabServingStationHorde>();
                else if (stub.GetType() == typeof(PseudoPrefabWorldMapAvatarStub))
                    stub.gameObject.AddComponent<PseudoPrefabWorldMapAvatar>();
                else if (stub.GetType() == typeof(PseudoPrefabWorldMapNodeStub))
                    stub.gameObject.AddComponent<PseudoPrefabWorldMapNode>();
                else if (stub.GetType() == typeof(PseudoPrefabWorldMapPathStub))
                    stub.gameObject.AddComponent<PseudoPrefabWorldMapPath>();
                else if (stub.GetType() == typeof(PseudoPrefabWorldMapTileStub))
                    stub.gameObject.AddComponent<PseudoPrefabWorldMapTile>();
                else if (stub.GetType() == typeof(PseudoPrefabWorldMapDressingStub))
                    stub.gameObject.AddComponent<PseudoPrefabWorldMapDressing>();
                else if (stub.GetType() == typeof(PseudoPrefabWorldMapPortalStub))
                    stub.gameObject.AddComponent<PseudoPrefabWorldMapPortal>();

                else if (stub.GetType() == typeof(FloatingObjectShakeStub))
                    stub.gameObject.AddComponent<FloatingObjectShake>();
                else if (stub.GetType() == typeof(FollowPseudoPlayerStub))
                    stub.gameObject.AddComponent<FollowPseudoPlayer>();
                else if (stub.GetType() == typeof(TutorialRecipeGUIStub))
                    stub.gameObject.AddComponent<TutorialRecipeGUI>();

                else if (stub.GetType() == typeof(PseudoParticleSystemStub))
                    stub.gameObject.AddComponent<PseudoParticleSystem>();
                else if (stub.GetType() == typeof(SetupPushableObjectStub))
                    stub.gameObject.AddComponent<SetupPushableObject>();
                else if (stub.GetType() == typeof(SetupCannonStub))
                    stub.gameObject.AddComponent<SetupCannon>();
                // SetupCustomXXX is also added in its Awake (patch of SetupCustomPrefabStub.Awake)
                // since they could be prefabs to spawn during runtime
                else if (stub is SetupCustomPrefabStub)
                    LevelEditorPatch.SetupCustomPrefabStub_Awake_Patch(stub as SetupCustomPrefabStub);
            }

            foreach (var stub in stubs)
            {
                if (stub is PseudoPrefabStub)
                    stub.GetComponent<PseudoPrefab>().LateSetup();
                else if (stub is FollowPseudoPlayerStub)
                    stub.GetComponent<FollowPseudoPlayer>().LateSetup();
                else if (stub is SetupCustomPrefabStub)
                    stub.GetComponent<SetupCustomPrefab>().LateSetup();
            }
        }
        public static void SetupAfterStartSynchronisingAllPseudoPrefabs()
        {
            PseudoPrefab[] pseudoPrefabs = GameObject.FindObjectsOfType<PseudoPrefab>();
            foreach (var pseudoPrefab in pseudoPrefabs)
                pseudoPrefab.SetupAfterStartSynchronising();
        }

        public static AssetBundle GetAssetBundle(string bundleName)
        {
            string error;
            return AssetBundleManager.GetLoadedAssetBundle(bundleName, out error).m_AssetBundle;
        }

        public static GameObject LoadAsset(PseudoPrefabSO pseudoPrefabSO)
        {
            return LoadAsset<GameObject>(pseudoPrefabSO);
        }

        public static T LoadAsset<T>(PseudoPrefabSO pseudoPrefabSO) where T : UnityEngine.Object
        {
            if (pseudoPrefabSO.asset != null && pseudoPrefabSO.asset is T)
                return pseudoPrefabSO.asset as T;
            AssetBundle bundle = GetAssetBundle(pseudoPrefabSO.bundleName);
            return bundle.LoadAsset<T>(pseudoPrefabSO.assetPath);
        }

        public static Sprite LoadSpriteSubAsset(PseudoPrefabSO pseudoPrefabSO)
        {
            if (pseudoPrefabSO.asset != null && pseudoPrefabSO.asset is Sprite)
                return pseudoPrefabSO.asset as Sprite;
            AssetBundle bundle = GetAssetBundle(pseudoPrefabSO.bundleName);
            var sprite = bundle.LoadAssetWithSubAssets<Sprite>(pseudoPrefabSO.assetPath);
            return sprite.Length > 0 ? sprite[0] : null;
        }

        public static Mesh LoadMeshSubAsset(PseudoPrefabSO pseudoPrefabSO)
        {
            if (pseudoPrefabSO.asset != null && pseudoPrefabSO.asset is Mesh)
                return pseudoPrefabSO.asset as Mesh;
            AssetBundle bundle = GetAssetBundle(pseudoPrefabSO.bundleName);
            var mesh = bundle.LoadAssetWithSubAssets<Mesh>(pseudoPrefabSO.assetPath);
            return mesh.Length > 0 ? mesh[0] : null;
        }
    }
}
