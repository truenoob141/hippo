using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Assertions;

namespace TN141.Core.FoodSystem
{
    public class FoodPool : MonoBehaviour
    {
        [SerializeField]
        private FoodBehaviour _foodPrefab;

        private readonly Stack<FoodBehaviour> _inactives = new();

        public FoodBehaviour Spawn(Vector3 position)
        {
            if (_inactives.TryPop(out var food))
            {
                food.transform.position = position;
                food.transform.rotation = Quaternion.identity;
                food.transform.localScale = Vector3.one;
                food.gameObject.SetActive(true);
                return food;
            }

            var instance = Instantiate(_foodPrefab.gameObject, position, Quaternion.identity, transform);
            instance.transform.localScale = Vector3.one;
            instance.SetActive(true);
            return instance.GetComponent<FoodBehaviour>();
        }

        public void Despawn(FoodBehaviour instance)
        {
            Assert.IsNotNull(instance);

            instance.gameObject.SetActive(false);
            _inactives.Push(instance);
        }
    }
}