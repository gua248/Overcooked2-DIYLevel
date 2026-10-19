using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;


namespace OC2DIYLevel
{
    public class MultiCookingStationTypes : MonoBehaviour
    {
        public CookingStationType[] cookingStationTypes;

        public bool MatchType(CookingStationType cookingStationType)
        {
            return cookingStationTypes != null && cookingStationTypes.Contains(cookingStationType);
        }
    }
}
