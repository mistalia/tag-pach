using UnityEngine;
using UnityEngine.Tilemaps;

public class Warunoko_BombThrower : MonoBehaviour
{
    private BombSpawner spawner;
    private Bomb throwObject;
    private Vector3 landingPoint;
    private FieldTile targetTile;
    private float currentCountTime = 0.0f;
    private bool throwWaiting = false;
    private bool animated = false;

    [Header("Serring")]
    [SerializeField]private float throwWaitTime = 0.3f;
    [SerializeField]private float afterWaitTime = 0.4f;

    [Header("Reference")]
    [SerializeField] Animator animator;

    private void Awake()
    {
        if (!animator)
        {
            Debug.Log("ワルノコ: アニメーターがアタッチされていません");
        }
    }

    public void Initialize(BombSpawner spawner, Bomb throwObject, Vector3 landingPoint, FieldTile targetTile)
    {
        ResetForPool();

        if (animator)
        {
            animator.Rebind();
            animator.Update(0f);
        }

        this.spawner = spawner;
        this.throwObject = throwObject;
        this.landingPoint = landingPoint;
        this.targetTile = targetTile;
        currentCountTime = 0.0f;
        animated = false;
        throwWaiting = true;
        currentCountTime = throwWaitTime;
        if(EffectManager.Instance != null)
        {
            EffectManager.Instance?.PlayEffect("WarunokoSpawn", transform.position);
            EffectManager.Instance?.PlayEffect("Glitch", transform.position);
        }
    }

    public void Cancel()
    {
        throwWaiting = false;
        animated = false;
        currentCountTime = 0.0f;

        if (throwObject != null)
        {
            spawner?.ReturnPendingBomb(throwObject);
            throwObject = null;
        }

        EffectManager.Instance?.PlayEffect("WarunokoSpawn", transform.position);

        if (spawner != null)
            spawner.ReturnThrower(this);
        else
            Destroy(this.gameObject);
    }

    private void FixedUpdate()
    {
        if(throwWaiting)
        {
            if (currentCountTime >= 0.0f)
            {
                currentCountTime -= Time.fixedDeltaTime;
            }
            else
            {
                StartThrow();
                throwWaiting = false;
            }
        }
        if (animated)
        {
            if (currentCountTime >= 0.0f)
            {
                currentCountTime -= Time.fixedDeltaTime;
            }
            else
            {
                //ここで削除イベント
                EffectManager.Instance?.PlayEffect("WarunokoSpawn", transform.position);

                if (spawner != null)
                    spawner.ReturnThrower(this);
                else
                    Destroy(this.gameObject);

                animated = false;
            }
        }
    }

    private void StartThrow()
    {
        animator?.SetTrigger("tThrow");
        CreateBomb();
    }

    private void CreateBomb()
    {
        throwObject.transform.position = transform.position + (Vector3.up * 1.5f);
        spawner.RegisterBomb(throwObject, targetTile);
        spawner.StartBomb(throwObject, landingPoint);
        throwObject = null;
        animated = true;
        currentCountTime = afterWaitTime;
    }

    public void ResetForPool()
    {
        StopAllCoroutines();

        throwWaiting = false;
        animated = false;
        currentCountTime = 0f;

        spawner = null;
        throwObject = null;
        targetTile = null;
        landingPoint = Vector3.zero;
    }
}
