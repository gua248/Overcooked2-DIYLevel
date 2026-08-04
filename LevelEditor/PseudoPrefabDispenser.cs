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

            BuildOrderToPrefabLookup();

            if (childGameObject.GetComponent<Backpack>() != null) return;
        }

        private void BuildOrderToPrefabLookup()
        {
            var optionalRecipeMatchListItems = PseudoPrefabManager.stub.levelInfo.optionalRecipeMatchListItems;
            if (optionalRecipeMatchListItems == null) return;
            PseudoPrefabDispenserStub dispenserStub = (PseudoPrefabDispenserStub)stub;
            PickupItemSpawner pickupItemSpawner = childGameObject.GetComponent<PickupItemSpawner>();
            foreach (var optionalRecipe in optionalRecipeMatchListItems)
            {
                if (optionalRecipe is CustomRecipeOptionalBurgerSO)
                {
                    var optionalBurger = (CustomRecipeOptionalBurgerSO)optionalRecipe;
                    if (optionalBurger.bunSO != dispenserStub.spawnerItemPrefabSO) continue;
                    GameObject prefabAsset = pickupItemSpawner.m_itemPrefab;
                    GameObject bunPrefab = RuntimePrefabManager.CloneAsInactivePrefab(prefabAsset);

                    bunPrefab.GetComponent<IngredientContainer>().m_capacity = optionalBurger.ingredientContainerCapacity;
                    PreparationContainer container = bunPrefab.GetComponent<PreparationContainer>();
                    OrderToPrefabLookup oldLookup = container.m_containerRestrictions;
                    OrderToPrefabLookup lookup = RecipeHelper.GetOrderToPrefabLookupBurger(optionalBurger, oldLookup);
                    container.m_containerRestrictions = lookup;
                    GameObject cosmeticsPrefabAsset = container.m_cosmeticsPrefab;
                    GameObject cosmeticsPrefab = RuntimePrefabManager.CloneAsInactivePrefab(cosmeticsPrefabAsset);
                    BurgerBunCosmeticDecisions burgerBunCosmetic = cosmeticsPrefab.GetComponent<BurgerBunCosmeticDecisions>();
                    BurritoCosmeticDecisions burritoCosmetic = cosmeticsPrefab.GetComponent<BurritoCosmeticDecisions>();
                    if (burgerBunCosmetic != null)
                    {
                        typeof(BurgerBunCosmeticDecisions)
                            .GetField("m_prefabLookup", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                            .SetValue(burgerBunCosmetic, lookup);
                    }
                    else if (burritoCosmetic != null)
                    {
                        typeof(OverlapModelsMealDecisions)
                            .GetField("m_prefabLookup", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                            .SetValue(burritoCosmetic, lookup);
                    }
                    container.m_cosmeticsPrefab = cosmeticsPrefab;

                    pickupItemSpawner.m_itemPrefab = bunPrefab;
                    break;
                }
                else if (optionalRecipe is CustomRecipeOptionalPizzaSO)
                {
                    var optionalPizza = (CustomRecipeOptionalPizzaSO)optionalRecipe;
                    if (optionalPizza.doughSO != dispenserStub.spawnerItemPrefabSO) continue;
                    GameObject prefabAsset = pickupItemSpawner.m_itemPrefab;
                    GameObject prefabAssetNext = prefabAsset.GetComponent<WorkableItem>().m_nextPrefab;
                    GameObject doughPrefab = RuntimePrefabManager.CloneAsInactivePrefab(prefabAsset);
                    GameObject doughPrefabNext = RuntimePrefabManager.CloneAsInactivePrefab(prefabAssetNext);

                    doughPrefabNext.GetComponent<IngredientContainer>().m_capacity = optionalPizza.ingredientContainerCapacity;
                    CookablePreparationContainer container = doughPrefabNext.GetComponent<CookablePreparationContainer>();
                    PizzaCosmeticDecisions pizzaCosmeticDecisions = container.m_cosmeticsPrefab.GetComponent<PizzaCosmeticDecisions>();
                    OrderToPrefabLookup uncookedLookup = RecipeHelper.GetOrderToPrefabLookupPizza(optionalPizza, false, pizzaCosmeticDecisions);
                    OrderToPrefabLookup cookedLookup = RecipeHelper.GetOrderToPrefabLookupPizza(optionalPizza, true, pizzaCosmeticDecisions);
                    container.m_containerRestrictions = uncookedLookup;
                    GameObject cosmeticsPrefabAsset = container.m_cosmeticsPrefab;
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
}