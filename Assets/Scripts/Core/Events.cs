using UnityEngine;

namespace TN141.Core
{
    public class OnAimTargetChanged
    {
        public GameObject NewTarget { get; }

        public OnAimTargetChanged(GameObject newTarget)
        {
            NewTarget = newTarget;
        }
    }
    
    public class OnNeedToDespawnFood
    {
        public GameObject FoodObject { get; }
        public float Delay { get; }

        public OnNeedToDespawnFood(GameObject foodObject, float delay = -1)
        {
            FoodObject = foodObject;
            Delay = delay;
        }
    }

    public class OnFoodInMouth
    {
        public GameObject FoodObject { get; }

        public OnFoodInMouth(GameObject foodObject)
        {
            FoodObject = foodObject;
        }
    }

    public class OnHeldFoodChanged
    {
        public GameObject NewHeldFood { get; }

        public OnHeldFoodChanged(GameObject newHeldFood)
        {
            NewHeldFood = newHeldFood;
        }
    }
}