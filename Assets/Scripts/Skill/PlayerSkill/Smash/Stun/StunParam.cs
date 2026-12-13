using System;
using UnityEngine;

// Playerごとのスタンゲージと発動閾値を管理する
[Serializable]
public sealed class StunParam
{
    [Header("Stun Settings")]
    [SerializeField, Min(0.0f)]
    [Tooltip("Smashが命中したときに加算するスタン値")]
    private float stunAddValue = 25.0f;

    [SerializeField, Min(0.01f)]
    [Tooltip("スタンゲージがこの値以上になったときに追加ペナルティを発動")]
    private float stunThreshold = 100.0f;

    [Header("Stun Recovery")]
    [SerializeField, Min(0.01f)]
    [Tooltip("スタン値を回復する間隔(秒)")]
    private float recoveryInterval = 3.0f;

    [SerializeField, Min(0.0f)]
    [Tooltip("回復間隔ごとに減少させるスタン値")]
    private float recoveryAmount = 10.0f;

    private float recoveryTimer;

    private float currentStunValue;

    public float CurrentStunValue => currentStunValue;
    public float StunThreshold => stunThreshold;
    public bool HasReachedThreshold => currentStunValue >= stunThreshold;

    public float RecoveryRemainingTime => currentStunValue > 0.0f && recoveryAmount > 0.0f && recoveryInterval > 0.0f ? Mathf.Max(0.0f, recoveryInterval - recoveryTimer) : 0.0f;

    // Smash命中時にスタン値を加算する
    public void AddStun()
    {
        currentStunValue += stunAddValue;
        recoveryTimer = 0.0f;
    }

    // 閾値に到達していればゲージを消費する
    public bool TryConsumeStun()
    {
        if (!HasReachedThreshold)
            return false;

        Reset();
        return true;
    }

    // スタンゲージを初期化する
    public void Reset()
    {
        currentStunValue = 0.0f;
        recoveryTimer = 0.0f;
    }

    // 指定時間ごとにスタン値を減少させる
    public void UpdateRecovery(float deltaTime)
    {
        if (currentStunValue <= 0.0f || recoveryAmount <= 0.0f)
            return;

        if (recoveryInterval <= 0.0f)
            return;

        recoveryTimer += deltaTime;

        while (recoveryTimer >= recoveryInterval)
        {
            recoveryTimer -= recoveryInterval;
            currentStunValue = Mathf.Max(0.0f, currentStunValue - recoveryAmount);

            if (currentStunValue <= 0.0f)
            {
                recoveryTimer = 0.0f;
                break;
            }
        }
    }
}