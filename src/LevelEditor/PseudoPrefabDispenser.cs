using LevelEditorStub;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;


namespace OC2DIYLevel
{
	public class PseudoPrefabDispenser : PseudoPrefab
	{
        public override void Setup()
        {
            PseudoPrefabDispenserStub dispenserStub = (PseudoPrefabDispenserStub)stub;
            PickupItemSpawner pickupItemSpawner = childGameObject.GetComponent<PickupItemSpawner>();
            pickupItemSpawner.m_itemPrefab = RecipeHelper.GetIngredientPrefabForOptional(dispenserStub.spawnerItemPrefabSO);

            if (childGameObject.GetComponent<Backpack>() != null) return;
        }
    }
}