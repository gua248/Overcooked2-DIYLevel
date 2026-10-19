using LevelEditorStub;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;


namespace OC2DIYLevel
{
    public abstract class SetupCustomPrefab : MonoBehaviour
    {
        protected SetupCustomPrefabStub stub;

        protected virtual void Awake()
        {
            stub = GetComponent<SetupCustomPrefabStub>();
            Setup();
        }

        public virtual void Setup()
        {
        }

        public virtual void LateSetup()
        {
        }

        public virtual void Clear()
        {
        }
    }
}
