using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using LevelEditorStub;


namespace OC2DIYLevel
{
	public class PseudoPrefabDispenser : PseudoPrefab
	{
        public override void Setup()
        {
            PseudoPrefabDispenserStub dispenserStub = (PseudoPrefabDispenserStub)stub;
            PickupItemSpawner pickupItemSpawner = childGameObject.GetComponent<PickupItemSpawner>();
            pickupItemSpawner.m_itemPrefab = PseudoPrefabManager.LoadAsset(dispenserStub.spawnerItemPrefabSO);
        }
    }
}