using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Assertions;
using Random = UnityEngine.Random;

namespace TN141.Core.FoodSystem
{
    public class FoodSpawner : MonoBehaviour
    {
        [Inject]
        private readonly EventDispatcher _eventDispatcher;
        [Inject]
        private readonly FoodPool _foodPool;

        [SerializeField]
        private Vector2 _spawnRadius = new Vector2(10f, 10f);
        [SerializeField]
        private int _startFoodCount = 3;
        [SerializeField]
        private int _maxFood = 5;
        [SerializeField]
        private float _minSpawnTime = 2f;
        [SerializeField]
        private float _maxSpawnTime = 5f;
        [SerializeField]
        private ExclusiveZone[] _exclusiveZones;

        private readonly List<FoodBehaviour> _foods = new();
        private CancellationTokenSource _cts;
        
        private void OnEnable()
        {
            _cts?.Cancel();
            _cts = new CancellationTokenSource();

            // Events
            _eventDispatcher.Subscribe<OnNeedToDespawnFood>(OnNeedToDespawnFoodHandler);
            
            // Initial spawn
            for (int i = _foods.Count; i < _startFoodCount; ++i)
            {
                SpawnFood();
            }
            
            // Begin loop
            var token = CancellationTokenSource.CreateLinkedTokenSource(
                _cts.Token,
                destroyCancellationToken).Token;

            SpawnLoop(token).Forget();
        }

        private void OnDisable()
        {
            // Events
            _eventDispatcher.Unsubscribe<OnNeedToDespawnFood>(OnNeedToDespawnFoodHandler);
            
            if (_cts != null)
            {
                _cts.Cancel();
                _cts = null;
            }
        }

        private void OnNeedToDespawnFoodHandler(OnNeedToDespawnFood ev)
        {
            var go = ev.FoodObject;
            if (go == null)
                return;

            var food = go.GetComponent<FoodBehaviour>();
            if (food == null)
                return;

            Despawn(ev.Delay, food, destroyCancellationToken).Forget();
        }

        private async UniTask SpawnLoop(CancellationToken token)
        {
            while (_foods.Count < _maxFood)
            {
                token.ThrowIfCancellationRequested();
                
                float waitTime = Random.Range(_minSpawnTime, _maxSpawnTime);
                await UniTask.WaitForSeconds(waitTime, cancellationToken: token);

                SpawnFood();
            }
        }
        
        private void OnDrawGizmosSelected()
        {
            var prevColor = Gizmos.color;
            var prevMatrix = Gizmos.matrix;

            Gizmos.matrix = transform.localToWorldMatrix;

            Gizmos.color = new Color(0f, 0f, 1f, 0.1f);
            var size = new Vector3(_spawnRadius.x * 2f, transform.localScale.y, _spawnRadius.y * 2f);
            Gizmos.DrawCube(Vector3.zero, size);

            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(Vector3.zero, size);

            if (_exclusiveZones != null && _exclusiveZones.Length > 0)
            {
                foreach (var zone in _exclusiveZones)
                {
                    Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
                    var zoneSize = new Vector3(zone._radius.x * 2f, transform.localScale.y, zone._radius.y * 2f);
                    var zoneCenter = new Vector3(zone._center.x, 0f, zone._center.y);
                    Gizmos.DrawCube(zoneCenter, zoneSize);

                    Gizmos.color = Color.red;
                    Gizmos.DrawWireCube(zoneCenter, zoneSize);
                }
            }

            Gizmos.matrix = prevMatrix;
            Gizmos.color = prevColor;
        }


        private void SpawnFood()
        {
            for (int i = 0; i < 10; ++i)
            {
                float x = Random.Range(-_spawnRadius.x, _spawnRadius.x);
                float z = Random.Range(-_spawnRadius.y, _spawnRadius.y);

                if (IsInExclusionZone(new Vector2(x, z)))
                    continue;

                Debug.DrawRay(new Vector3(x, transform.position.y, z), Vector3.down * 5f, Color.yellow, 10f);
                _foods.Add(_foodPool.Spawn(new Vector3(x, transform.position.y, z)));
                break;
            }
        }

        private async UniTask Despawn(float delay, FoodBehaviour food, CancellationToken token)
        {
            Assert.IsNotNull(food);
            
            if (delay > 0)
            {
                // Disable any interaction with despawning food
                string oldTag = food.tag;
                food.tag = "Untagged";
                
                try
                {
                    await UniTask.WaitForSeconds(delay, cancellationToken: token);
                }
                finally
                {
                    if (food != null)
                        food.tag = oldTag;
                }
            }

            if (!_foods.Remove(food))
                return;
            
            _foodPool.Despawn(food);

            // Restore spawn loop if needed
            if (_foods.Count == _maxFood - 1)
            {
                _cts?.Cancel();
                _cts = new CancellationTokenSource();
                
                var linkedToken = CancellationTokenSource.CreateLinkedTokenSource(
                    _cts.Token,
                    token).Token;

                SpawnLoop(linkedToken).Forget();
            }
        }

        private bool IsInExclusionZone(Vector2 position)
        {
            foreach (var zone in _exclusiveZones)
            {
                var center = zone._center;
                var radius = zone._radius;

                if (position.x >= center.x - radius.x && position.x <= center.x + radius.x 
                    && position.y >= center.y - radius.y && position.y <= center.y + radius.y)
                {
                    return true;
                }
            }

            return false;
        }

        [Serializable]
        private class ExclusiveZone
        {
            public Vector2 _center;
            public Vector2 _radius;
        }
    }
}