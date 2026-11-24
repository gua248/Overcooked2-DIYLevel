using LevelEditorStub;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;


namespace OC2DIYLevel
{
    public class SetupPushableObject : SetupCustomPrefab
    {
        public override void Setup()
        {
            base.Setup();
            SetupPushableObjectStub setupPushableObjectStub = (SetupPushableObjectStub)stub;
            GameObject prefab = PseudoPrefabManagerBase.LoadAsset(setupPushableObjectStub.iconPrefabSO);
            ContextualInteractHoverIcon icon = gameObject.GetComponent<ContextualInteractHoverIcon>();
            typeof(ButtonHoverIcon).GetField("m_iconPrefab", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(icon, prefab);
        }

        public override void Clear()
        {
            base.Clear();
            ContextualInteractHoverIcon icon = gameObject.GetComponent<ContextualInteractHoverIcon>();
            typeof(ButtonHoverIcon).GetField("m_iconPrefab", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(icon, null);
        }
    }
}
