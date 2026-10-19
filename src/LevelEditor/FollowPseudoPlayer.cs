using LevelEditorStub;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


namespace OC2DIYLevel
{
    public class FollowPseudoPlayer : MonoBehaviour
    {
        private FollowPseudoPlayerStub stub;
        private Transform target;
        private Vector3 relativePosition;
        private Quaternion relativeRotation;

        void Awake()
        {
            stub = GetComponent<FollowPseudoPlayerStub>();
        }

        public void LateSetup()
        {
            target = stub.playerStub.GetComponent<PseudoPrefabPlayer>().childGameObject.transform;
            if (target != null)
            {
                relativePosition = target.InverseTransformPoint(transform.position);
                relativeRotation = Quaternion.Inverse(target.rotation) * transform.rotation;
            }
        }

        void LateUpdate()
        {
            if (target == null || !target.gameObject.activeInHierarchy)
            {
                gameObject.SetActive(false);
            }
            else
            {
                gameObject.SetActive(true);
                transform.position = target.TransformPoint(relativePosition);
                transform.rotation = target.rotation * relativeRotation;
            }
        }
    }
}