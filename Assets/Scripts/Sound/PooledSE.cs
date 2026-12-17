using System;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class PooledSE : MonoBehaviour
{
    private AudioSource _audioSource;
    private Action<GameObject> _returnToPoolAction;

    private bool _isPlaying;
    private bool _isReturned;

    private float _defaultVolume;
    private float _defaultPitch;

    private bool _isLooping;
    private float _loopStartTime;
    private float _loopEndTime;

    private void Awake()
    {
        _audioSource = GetComponent<AudioSource>();

        _defaultVolume = _audioSource.volume;
        _defaultPitch = _audioSource.pitch;
    }

    public void RegisterReturnAction(Action<GameObject> returnAction)
    {
        _returnToPoolAction = returnAction;
    }

    public void Play()
    {
        Play(_defaultVolume, _defaultPitch);
    }

    public void Play(float volume, float pitch = 1f, bool loop = false, float loopStartTime = 0f, float loopEndTime = 0f)
    {
        _isReturned = false;
        _isPlaying = true;

        _audioSource.volume = Mathf.Clamp01(volume);
        _audioSource.pitch = Mathf.Clamp(pitch, -3f, 3f);

        /* ループ再開地点の設定 */
        _loopStartTime = Mathf.Max(0f, loopStartTime);

        if (_loopStartTime >= _audioSource.clip.length)
        {
            _loopStartTime = 0f;
        }

        /* ループ終了地点の設定 */
        _loopEndTime = loopEndTime;
        if (_loopEndTime <= _loopStartTime || _loopEndTime > _audioSource.clip.length)
        {
            _loopEndTime = _audioSource.clip.length;
        }


        _isLooping = loop && (_loopStartTime > 0f || loopEndTime < _audioSource.clip.length);   /* 再生地点が選ばれているときは手動でループ */

        _audioSource.loop = loop && !_isLooping; /* ループ再生する場合、再生地点が選ばれていなければAudioSourceのloopを有効にする */

        _audioSource.time = 0f;
        _audioSource.Play();
    }

    private void Update()
    {
        if (!_isPlaying || _isReturned)
        {
            return;
        }

        // 手動ループ再生の処理
        if (_isLooping)
        {
            if (!_audioSource.isPlaying)
            {
                _audioSource.time = _loopStartTime;
                _audioSource.Play();
                return;
            }

            // ループ終了地点に到達したらループ開始地点に戻す
            if (_audioSource.time >= _loopEndTime)
            {
                float overTime = _audioSource.time - _loopEndTime;
                float loopLength = _loopEndTime - _loopStartTime;

                _audioSource.time = _loopStartTime + overTime % loopLength;
            }

            return;
        }

        // AudioSourceの再生が終わったらプールへ返す
        if (!_audioSource.isPlaying)
        {
            ReturnToPool();
        }
    }

    public void StopAndReturn()
    {
        if (!_isPlaying && _isReturned)
        {
            return;
        }

        _audioSource.Stop();
        ReturnToPool();
    }

    private void ReturnToPool()
    {
        if (_isReturned)
        {
            return;
        }

        _isReturned = true;
        _isPlaying = false;
        _isLooping = false;
        _audioSource.loop = false;
        _loopStartTime = 0f;
        _audioSource.time = 0f;

        // 一時的に変更した値を戻す
        _audioSource.volume = _defaultVolume;
        _audioSource.pitch = _defaultPitch;

        _returnToPoolAction?.Invoke(gameObject);
    }
}
