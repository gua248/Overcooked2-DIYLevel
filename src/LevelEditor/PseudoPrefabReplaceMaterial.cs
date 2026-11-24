using LevelEditorStub;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;


namespace OC2DIYLevel
{
    public class PseudoPrefabReplaceMaterial : PseudoPrefab
    {
        public override void ResetChild()
        {
            if (stub == null)
                stub = GetComponent<PseudoPrefabStub>();

            Material mat = PseudoPrefabManagerBase.LoadAsset<Material>(stub.pseudoPrefabSO);
            ClearChild();
            if (gameObject.GetComponent<MeshRenderer>() != null)
                gameObject.GetComponent<MeshRenderer>().sharedMaterials = new Material[] { mat };
        }

        public override void Cleanup()
        {
            if (gameObject.GetComponent<MeshRenderer>() != null)
                gameObject.GetComponent<MeshRenderer>().sharedMaterials = new Material[0];
        }
    }
}
