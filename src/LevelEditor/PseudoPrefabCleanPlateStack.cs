using LevelEditorStub;
using OC2DIYLevel;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


namespace OC2DIYLevel
{
    public class PseudoPrefabCleanPlateStack : PseudoPrefab
    {
        public override void SetupAfterStartSynchronising()
        {
            PseudoPrefabCleanPlateStackStub stackStub = (PseudoPrefabCleanPlateStackStub)stub;

            ServerCleanPlateStack serverCleanPlateStack = childGameObject.GetComponent<ServerCleanPlateStack>();
            if (serverCleanPlateStack != null)
                for (int i = 0; i < stackStub.plateCount; i++)
                    serverCleanPlateStack.AddToStack();
        }
    }
}
