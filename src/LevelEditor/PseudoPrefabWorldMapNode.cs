using LevelEditorStub;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace OC2DIYLevel
{
    public class PseudoPrefabWorldMapNode : PseudoPrefab
    {
        public override void ResetChild()
        {
            deactivateBeforeInstantiating = true;
            base.ResetChild();
        }

        public override void Setup()
        {
            PseudoPrefabWorldMapNodeStub nodeStub = (PseudoPrefabWorldMapNodeStub)stub;
            childGameObject.GetComponent<LevelPortalMapNode>().m_levelIndex = nodeStub.levelIndex;
        }

        public override void LateSetup()
        {
            GridAutoParenting gridAutoParenting = childGameObject.GetComponent<GridAutoParenting>();
            typeof(GridAutoParenting)
                .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(gridAutoParenting, null);
        }
    }
}