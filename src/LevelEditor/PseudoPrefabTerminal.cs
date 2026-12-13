using LevelEditorStub;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


namespace OC2DIYLevel
{
    public class PseudoPrefabTerminal : PseudoPrefab
    {
        public override void Setup()
        {
            PseudoPrefabTerminalStub terminalStub = (PseudoPrefabTerminalStub)stub;
            if (terminalStub.pilotableObject != null)
            {
                childGameObject.GetComponent<Terminal>().m_pilotableObject = terminalStub.pilotableObject.GetComponent<PilotMovement>();
            }

            foreach (var component in childGameObject.GetComponents<ForwardTriggerToTarget>())
            {
                DestroyImmediate(component);
            }

            Type type_AnticipateInteractionHighlight = Type.GetType("AnticipateInteractionHighlight, Assembly-CSharp");
            if (type_AnticipateInteractionHighlight != null)
            {
                if (childGameObject.GetComponent(type_AnticipateInteractionHighlight) == null)
                    childGameObject.AddComponent(type_AnticipateInteractionHighlight);
            }

            if (terminalStub.joystickMatSO != null)
            {
                Material material = PseudoPrefabManagerBase.LoadAsset<Material>(terminalStub.joystickMatSO);
                TerminalCosmeticDecisions terminalCosmeticDecisions = childGameObject.GetComponent<TerminalCosmeticDecisions>();
                if (terminalCosmeticDecisions != null)
                {
                    terminalCosmeticDecisions.ActiveMaterial = material;
                    terminalCosmeticDecisions.InUseMaterial = material;
                }
                foreach (Renderer renderer in childGameObject.RequestComponentsRecursive<Renderer>())
                    renderer.sharedMaterial = material;
            }
        }
    }
}