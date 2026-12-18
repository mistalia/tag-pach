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

            // 初期容量分を先に確保し、同じ個体の再取得を防ぐ
            var warmUpList = new List<GameObject>(config.defaultCapacity);

            for (int i = 0; i < config.defaultCapacity; i++)
            {
                warmUpList.Add(pool.Get());
            }

            // 1個ずつ同じフレーム内で再生・停止・返却する
            foreach (var obj in warmUpList)
            {
                var effect = obj.GetComponent<PooledEffect>();

                obj.SetActive(true);

                effect.Play();

                effect.StopAndReturn();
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

    // アプリケーション実行中の描画ウォームアップ完了フラグ
    private static bool graphicsWarmed;

    /// <summary>
    /// アプリケーション起動時にウォームアップ状態を初期化する。
    /// </summary>
    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetGraphicsWarmup()
    {
        graphicsWarmed = false;
    }

    /// <summary>
    /// エフェクトの初回描画負荷を軽減するため、
    /// 専用カメラを使用して画面外に事前描画する。
    /// </summary>
    private void Start()
    {
        // 重複実行・終了処理中・描画できない環境では実行しない
        if (Instance != this ||
            shuttingDown ||
            graphicsWarmed ||
            _effectDictionary.Count == 0 ||
            Application.isBatchMode ||
            SystemInfo.graphicsDeviceType ==
                UnityEngine.Rendering.GraphicsDeviceType.Null)
        {
            return;
        }

        // 未使用のレイヤー31を一時的に使用する
        const int layer = 31;

        // レイヤー31に名前が設定されている場合は実行しない
        if (!string.IsNullOrEmpty(LayerMask.LayerToName(layer)))
        {
            return;
        }

        // ウォームアップに使用したオブジェクトを管理
        var borrowed = new List<GameObject>();

        // 元のレイヤーを保存
        var layers = new Dictionary<GameObject, int>();

        // 描画状態と乱数状態を保存
        var previousTarget = RenderTexture.active;
        var randomState = UnityEngine.Random.state;

        RenderTexture target = null;
        GameObject cameraObject = null;

        try
        {
            // ウォームアップ専用カメラを生成
            cameraObject = new GameObject("EffectWarmupCamera");

            var cam = cameraObject.AddComponent<Camera>();

            // 自動描画を無効化
            cam.enabled = false;

            // ウォームアップ専用レイヤーのみ描画
            cam.cullingMask = 1 << layer;

            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.useOcclusionCulling = false;

            // エフェクトを描画できる位置に配置
            cam.transform.position = new Vector3(0f, 2f, -10f);
            cam.transform.LookAt(Vector3.zero);

            // 画面外描画用の一時RenderTextureを取得
            target = RenderTexture.GetTemporary(256, 144, 24);

            cam.targetTexture = target;

            // 登録されているエフェクトを1種類につき1個取得
            foreach (var entry in _effectDictionary)
            {
                // 通常再生中の個体には触れず、
                // ウォームアップによる追加生成も行わない
                if (entry.Value.CountInactive == 0)
                {
                    continue;
                }

                // エフェクトを分散して配置する
                int i = borrowed.Count;

                var position = new Vector3(
                    (i % 6 - 2.5f) * 1.7f,
                    (i / 6 - 1) * 2f,
                    0f
                );

                // 既存の再生処理を使用
                var obj = PlayEffect(
                    entry.Key,
                    position,
                    Quaternion.identity
                );

                if (obj == null)
                {
                    continue;
                }

                borrowed.Add(obj);

                // ParticleSystemRendererのレイヤーを一時変更
                foreach (var renderer in
                    obj.GetComponentsInChildren<ParticleSystemRenderer>(true))
                {
                    var go = renderer.gameObject;

                    // 同じオブジェクトのレイヤーを重複保存しない
                    if (!layers.ContainsKey(go))
                    {
                        layers.Add(go, go.layer);
                    }

                    go.layer = layer;
                }

                // 粒子を事前に発生させる
                var effect = obj.GetComponent<PooledEffect>();

                effect.SimulateForWarmup(0.12f);
            }

            // エフェクトを画面外に事前描画
            if (borrowed.Count > 0)
            {
                cam.Render();

                graphicsWarmed = true;
            }
        }
        catch (Exception ex)
        {
            // ウォームアップ中の例外を記録
            Debug.LogException(ex, this);
        }
        finally
        {
            // 元の描画状態を復元
            RenderTexture.active = previousTarget;

            // 専用カメラを破棄
            if (cameraObject != null)
            {
                var cam = cameraObject.GetComponent<Camera>();

                if (cam != null)
                {
                    cam.targetTexture = null;
                }

                Destroy(cameraObject);
            }

            // 一時RenderTextureを返却
            if (target != null)
            {
                RenderTexture.ReleaseTemporary(target);
            }

            // 元のレイヤーを復元
            foreach (var item in layers)
            {
                if (item.Key != null)
                {
                    item.Key.layer = item.Value;
                }
            }

            // 使用したエフェクトを停止してプールに返却
            foreach (var obj in borrowed)
            {
                StopEffect(obj);
            }

            // ゲーム側の乱数状態を復元
            UnityEngine.Random.state = randomState;
        }
    }

}
