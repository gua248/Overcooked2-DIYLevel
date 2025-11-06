using LevelEditorStub;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;


namespace OC2DIYLevel
{
    public class PseudoPrefabTeleportal : PseudoPrefab
    {
        public override void LateSetup()
        {
            PseudoPrefabTeleportalStub teleportalStub = (PseudoPrefabTeleportalStub)stub;
            childGameObject.GetComponent<Teleportal>().m_exitPortal = teleportalStub.exitPortal.GetComponent<PseudoPrefab>().childGameObject;
        }
    }
}