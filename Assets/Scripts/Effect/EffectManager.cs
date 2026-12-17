using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

public class EffectManager : MonoBehaviour
{
    public static EffectManager Instance { get; private set; }

    [Serializable]
    public struct EffectConfig
    {
        public string effectKey;            // Unique identifier for the effect
        public GameObject effectPrefab;     // Prefab of the effect to be pooled
        public int defaultCapacity;         // Initial pool size
        public int maxCapacity;             // Maximum pool size
    }

    [SerializeField] private List<EffectConfig> _effectConfigs = new List<EffectConfig>();
    private Dictionary<string, EffectConfig> _configDictionary = new Dictionary<string, EffectConfig>();
    private Dictionary<string, ObjectPool<GameObject>> _effectDictionary = new Dictionary<string, ObjectPool<GameObject>>();

    private Transform inactiveRoot; // 初期生成時の自動再生を防止するための親
    private bool shuttingDown; // Manager破棄時の処理を制御するフラグ

    private void Awake()
    {
        if(Instance == null)
        {
            Instance = this;

            // 生成時にAwake・OnEnableが走らないようにする
            var root = new GameObject("InactiveEffectRoot");
            root.SetActive(false);

            inactiveRoot = root.transform;
            inactiveRoot.SetParent(transform, false);

            InitializePools();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        shuttingDown = true;

        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void InitializePools()
    {
        foreach(var originalConfig in _effectConfigs)
        {
            if (string.IsNullOrWhiteSpace(originalConfig.effectKey))
            {
                Debug.LogWarning("EffectManagerに空のEffectKeyが登録されています。");

                continue;
            }

            if (originalConfig.effectPrefab == null)
            {
                Debug.LogWarning($"EffectKey '{originalConfig.effectKey}' にPrefabが設定されていません。");

                continue;
            }


            if (_configDictionary.ContainsKey(originalConfig.effectKey))
            {
                Debug.LogError($"EffectKey '{originalConfig.effectKey}' が重複しています。");

                continue;
            }

            string key = originalConfig.effectKey;

            int defaultCapacity = Mathf.Max(0, originalConfig.defaultCapacity);

            int maxCapacity = Mathf.Max(1, originalConfig.maxCapacity);

            maxCapacity = Mathf.Max(defaultCapacity, maxCapacity);

            EffectConfig config = originalConfig;

            config.defaultCapacity = defaultCapacity;
            config.maxCapacity = maxCapacity;

            _configDictionary.Add(key, config);

            var pool = new ObjectPool<GameObject>(
                    createFunc: () => CreateInstance(key),
                    actionOnGet: null, // 初期生成数・最大保管数は変更しません
                    actionOnRelease: OnReleaseToPool,
                    actionOnDestroy: OnDestroyPoolObject,
                    collectionCheck: false,
                    defaultCapacity: defaultCapacity,
                    maxSize: maxCapacity
                );

            _effectDictionary.Add(key, pool);

            // Pre-warm the pool with the default capacity
            List<GameObject> warmUpList = new List<GameObject>();
            for(int i = 0; i < config.defaultCapacity ; i++)
            {
                warmUpList.Add(pool.Get());
            }

            // Return the pre-warmed instances back to the pool
            foreach (var obj in warmUpList)
            {
                pool.Release(obj);
            }
        }

    }

    // --- Callbacks for pool control ---
    private GameObject CreateInstance(string key)
    {
        EffectConfig config = _configDictionary[key];

        // 非アクティブな親の下で生成
        GameObject obj = Instantiate(config.effectPrefab, inactiveRoot, false);

        obj.SetActive(false);

        // 通常の管理階層に戻す
        obj.transform.SetParent(transform, false);

        obj.name = $"PooledEffect_{key}";

        PooledEffect pooledEffect = obj.GetComponent<PooledEffect>();

        if (pooledEffect == null)
        {
            pooledEffect = obj.AddComponent<PooledEffect>();
        }

        pooledEffect.RegisterReturnAction(targetObj =>
        {
            if (this != null &&
                !shuttingDown &&
                _effectDictionary.TryGetValue(key, out var pool))
            {
                pool.Release(targetObj);
            }
        });

        return obj;
    }

    private void OnReleaseToPool(GameObject obj)
    {
        obj.SetActive(false);
    }

    private void OnDestroyPoolObject(GameObject obj)
    {
        // Instances that exceed the maximum capacity will be destroyed
        Destroy(obj);
    }

    public GameObject PlayEffect(string key, Vector3 position, Quaternion rotation)
    {
        if (this == null || shuttingDown)
        {
            return null;
        }

        if (!_effectDictionary.TryGetValue(key, out var pool))
        {
            Debug.LogError($"EffectKey '{key}' は登録されていません。");
            return null;
        }

        GameObject obj = pool.Get();

        // 有効化する前に位置と回転を設定
        obj.transform.SetPositionAndRotation(position, rotation);

        obj.SetActive(true);

        if (obj.TryGetComponent<PooledEffect>(out var pooledEffect))
        {
            pooledEffect.Play();
        }

        return obj;
    }

    public GameObject PlayEffect(string key, Vector3 Position)
    {
        return PlayEffect(key, Position, Quaternion.identity);
    }

    public void StopEffect(GameObject effectObject)
    {
        if (effectObject == null)
        {
            return;
        }

        if (effectObject.TryGetComponent<PooledEffect>(out var pooledEffect))
        {
            pooledEffect.StopAndReturn();
        }
    }

}
