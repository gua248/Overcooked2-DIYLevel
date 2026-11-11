using LevelEditorStub;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace OC2DIYLevel
{
    public abstract class CustomRecipeOptionalImpl
    {
        protected CustomRecipeSO recipeSO;

        public virtual void Init(ICustomRecipeOptional recipeSO)
        {
            this.recipeSO = recipeSO as CustomRecipeSO;
        }

        public abstract OrderDefinitionNode GetOrderDefinitionNode();

        public abstract GameObject GetIngredientPrefab(GameObject originalPrefab);

        public virtual int GetMaxComposition() { return 0; }
    }
}
