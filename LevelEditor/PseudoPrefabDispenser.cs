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
            pickupItemSpawner.m_itemPrefab = PseudoPrefabManager.LoadAsset(dispenserStub.spawnerItemPrefabSO);

            var optionalRecipeMatchListItems = PseudoPrefabManager.stub.levelInfo.optionalRecipeMatchListItems;
            if (optionalRecipeMatchListItems != null)
            {
                foreach (var optionalRecipe in optionalRecipeMatchListItems)
                {
                    if (optionalRecipe is CustomRecipeOptionalPizzaSO)
                    {
                        var optionalPizza = (CustomRecipeOptionalPizzaSO)optionalRecipe;
                        if (optionalPizza.doughSO.assetPath == dispenserStub.spawnerItemPrefabSO.assetPath)
                        {
                            GameObject prefabAsset = pickupItemSpawner.m_itemPrefab;
                            GameObject prefabAssetNext = prefabAsset.GetComponent<WorkableItem>().m_nextPrefab;
                            GameObject doughPrefab = RuntimePrefabManager.CloneAsInactivePrefab(prefabAsset);
                            GameObject doughPrefabNext = RuntimePrefabManager.CloneAsInactivePrefab(prefabAssetNext);

                            doughPrefabNext.GetComponent<IngredientContainer>().m_capacity = optionalPizza.ingredientContainerCapacity;
                            CookablePreparationContainer container = doughPrefabNext.GetComponent<CookablePreparationContainer>();
                            OrderToPrefabLookup uncookedLookup = RecipeHelper.GetOrderToPrefabLookupPizza(optionalPizza, cooked: false);
                            OrderToPrefabLookup cookedLookup = RecipeHelper.GetOrderToPrefabLookupPizza(optionalPizza, cooked: true);
                            container.m_containerRestrictions = uncookedLookup;
                            GameObject cosmeticsPrefabAsset = doughPrefabNext.GetComponent<CookablePreparationContainer>().m_cosmeticsPrefab;
                            GameObject cosmeticsPrefab = RuntimePrefabManager.CloneAsInactivePrefab(cosmeticsPrefabAsset);
                            PizzaCosmeticDecisions pizzaCosmetic = cosmeticsPrefab.GetComponent<PizzaCosmeticDecisions>();
                            pizzaCosmetic.GetType()
                                .GetField("m_uncookedPrefabLookup", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                                .SetValue(pizzaCosmetic, uncookedLookup);
                            pizzaCosmetic.GetType()
                                .GetField("m_cookedPrefabLookup", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                                .SetValue(pizzaCosmetic, cookedLookup);
                            container.m_cosmeticsPrefab = cosmeticsPrefab;

                            doughPrefab.GetComponent<WorkableItem>().m_nextPrefab = doughPrefabNext;
                            pickupItemSpawner.m_itemPrefab = doughPrefab;
                            break;
                        }
                    }
                }
            }

            if (childGameObject.GetComponent<Backpack>() != null) return;
        }
    }
}