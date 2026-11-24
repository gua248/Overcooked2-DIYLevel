using LevelEditorStub;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;


namespace OC2DIYLevel
{
    public class PseudoPrefabIngredientSpray : PseudoPrefab
    {
        public override void Setup()
        {
            PseudoPrefabIngredientSprayStub ingredientSprayStub = (PseudoPrefabIngredientSprayStub)stub;
            IngredientSpray ingredientSpray = childGameObject.GetComponent<IngredientSpray>();
            ingredientSpray.m_OrderPrefab = PseudoPrefabManagerBase.LoadAsset(ingredientSprayStub.orderPrefabSO);
        }
    }
}
