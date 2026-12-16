using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

public sealed class WinCameraSequence : MonoBehaviour
{
    [Header("References")]
    [SerializeField, Tooltip("勝利演出で操作するMainCameraを設定")]
    private Camera targetCamera;

    [SerializeField, Tooltip("通常のカメラ追跡を管理するFieldCameraを設定")]
    private FieldCamera fieldCamera;

    private readonly List<Vector3> winningStonePositions = new List<Vector3>();

    private Coroutine sequenceCoroutine;

    private Transform activeCameraRoot;
    private WinCameraPoint[] activeCameraPoints;

    [Header("Straight Camera")]
    [SerializeField, Tooltip("縦横方向の勝利演出で使用するCameraRoot")]
    private Transform straightCameraRoot;

    [SerializeField, Tooltip("縦横方向の勝利演出で使用するCameraPoint")]
    private WinCameraPoint[] straightCameraPoints;

    [Header("Diagonal Camera")]
    [SerializeField, Tooltip("斜め方向の勝利演出で使用するCameraRoot")]
    private Transform diagonalCameraRoot;

    [SerializeField, Tooltip("斜め方向の勝利演出で使用するCameraPoint")]
    private WinCameraPoint[] diagonalCameraPoints;

    [SerializeField, Tooltip("Cutは瞬時に画角を切り替え、Smoothは指定時間をかけて移動")]
    private WinCameraSwitchMode switchMode = WinCameraSwitchMode.Cut;

    [SerializeField, Tooltip("Uniformは全CameraPoint共通の表示時間、Individualは各CameraPointに設定されたDurationを使用")]
    private WinCameraTimingMode timingMode = WinCameraTimingMode.Uniform;

    [SerializeField, Min(0.0f), Tooltip("Uniform方式で使用する、各CameraPointの表示時間(秒)")]
    private float uniformInterval = 1.0f;

    [SerializeField, Min(0.0f), Tooltip("Smooth方式でCameraPoint間を移動する時間(秒)、通常カメラへの復帰にも使用、Cut方式では使用しない")]
    private float transitionDuration = 0.5f;

    [Header("Final Zoom")]
    [SerializeField, Tooltip("すべてのCameraPointを表示後、勝利ラインへ最後のズームを行うか設定")]
    private bool enableFinalZoom = true;

    [SerializeField, Min(0.01f), Tooltip("最終ズームの移動にかける時間(秒)")]
    private float finalZoomDuration = 0.5f;

    [SerializeField, Min(0.1f), Tooltip("自動距離計算で使用する最低距離、カメラが勝利ラインへ近づきすぎることを防ぐ")]
    private float minimumFinalZoomDistance = 8.0f;

    [SerializeField, Range(1.0f, 179.0f), Tooltip("最終ズーム時の視野角(FOV)")]
    private float finalZoomFieldOfView = 40.0f;

    [SerializeField, Min(0.0f), Tooltip("最終ズームが完了後、その画角を維持する時間(秒)")]
    private float finalZoomHoldDuration = 1.0f;

    [SerializeField, Range(0.5f, 1.0f), Tooltip("勝利ラインを画面内に収める際の余白設定、値を小さくすると余白が広くなる")]
    private float finalZoomScreenMargin = 0.8f;

    [SerializeField, Min(0.0f), Tooltip("勝利ラインの表示範囲計算に使用するタイルの一辺の長さ、変更不要")]
    private float tileSize = 2.0f;

    [Header("Highlight")]
    [SerializeField, Min(0.0f), Tooltip("床の色を変更してから、CameraPointの切り替えを開始するまでの待機時間(秒)")]
    private float highlightDelay = 0.5f;

    [Header("CameraShake")]
    [SerializeField, Tooltip("CameraShakeの演出")]
    private ImpactFeedbackProfile ImpactFeedbackProfile;

    // 演出が途中で停止した場合に、通常カメラ制御へ戻す
    private void OnDisable()
    {
        if (sequenceCoroutine != null)
        {
            StopCoroutine(sequenceCoroutine);
            sequenceCoroutine = null;
        }

        if (fieldCamera != null)
            fieldCamera.SetWinCameraActive(false);
    }

    // 勝利ラインを構成する同じ所有者の駒のワールド座標を取得
    public bool TryGetWinningStonePositions(MatchData matchData, out List<Vector3> positions)
    {
        winningStonePositions.Clear();
        positions = winningStonePositions;

        FieldManager fieldManager = FieldManager.Instance;
        
        if (fieldManager == null)
            return false;

        Vector2Int fieldSize = fieldManager.GetFieldSize();

        if (matchData.Direction == Vector2Int.zero)
            return false;

        Vector2Int startCoordinate = matchData.Coordinate;
        Vector2Int direction = matchData.Direction;

        List<Vector3> negativePositions = new List<Vector3>();

        for (int step = 1; step < matchData.Num; step++)
        {
            Vector2Int coordinate = startCoordinate - direction * step;

            if (!IsWithinField(coordinate, fieldSize))
                break;

            FieldTile tile = fieldManager.GetFieldTile(coordinate);

            if (tile == null || tile.PutedStone == null || tile.PutedStone.Owner != matchData.Owner)
                break;

            negativePositions.Add(tile.PutedStone.transform.position);
        }

        negativePositions.Reverse();
        winningStonePositions.AddRange(negativePositions);

        FieldTile centerTile = fieldManager.GetFieldTile(startCoordinate);

        if (centerTile == null || centerTile.PutedStone == null || centerTile.PutedStone.Owner != matchData.Owner)
            return false;

        winningStonePositions.Add(centerTile.PutedStone.transform.position);

        for (int step = 1; step < matchData.Num; step++)
        {
            Vector2Int coordinate = startCoordinate + direction * step;

            if (!IsWithinField(coordinate, fieldSize))
                break;

            FieldTile tile = fieldManager.GetFieldTile(coordinate);

            if (tile == null || tile.PutedStone == null || tile.PutedStone.Owner != matchData.Owner)
                break;

            winningStonePositions.Add(tile.PutedStone.transform.position);
        }

        return winningStonePositions.Count >= 5;
    }

    // 勝利ラインを構成する駒の中心座標を計算
    private Vector3 GetWinningLineCenter(List<Vector3> positions)
    {
        Vector3 centerPosition = Vector3.zero;

        foreach (Vector3 position in positions)
            centerPosition += position;

        return centerPosition / positions.Count;
    }

    // 勝利ラインの中心へCameraRootを移動し、CameraPointの相対配置を維持
    private void UpdateCameraRoot(List<Vector3> positions)
    {
        if (activeCameraRoot == null)
            return;

        Vector3 centerPosition = GetWinningLineCenter(positions);
        activeCameraRoot.position = centerPosition;
    }

    // 勝利ラインが斜め方向か判定する
    private bool IsDiagonalWin(Vector2Int direction)
    {
        return direction.x != 0 && direction.y != 0;
    }

    // 勝利方向に応じて使用するCameraRootとCameraPointsを選択する
    private void SelectCameraSequence(Vector2Int direction)
    {
        if (IsDiagonalWin(direction))
        {
            activeCameraRoot = diagonalCameraRoot;
            activeCameraPoints = diagonalCameraPoints;
        }
        else
        {
            activeCameraRoot = straightCameraRoot;
            activeCameraPoints = straightCameraPoints;
        }
    }

    // 勝利ラインを取得し、通常カメラ制御から勝利演出へ切り替え
    public bool StartSequence(MatchData matchData, Action onComplete)
    {
        if (targetCamera == null || fieldCamera == null)
        {
            Debug.LogError("[WinCameraSequence] CameraまたはFieldCameraが設定されていません。", this);
            return false;
        }

        if (sequenceCoroutine != null)
            return false;

        if (!TryGetWinningStonePositions(matchData, out List<Vector3> positions))
        {
            Debug.LogWarning("[WinCameraSequence] 勝利ラインの駒を取得できませんでした。", this);
            return false;
        }

        SelectCameraSequence(matchData.Direction);

        float totalDuration = GetTotalWinCameraDuration();
        FieldManager.Instance.HighlightAllStoneColor(totalDuration, 0.0f);

        UpdateCameraRoot(positions);

        // 通常追跡によるカメラ位置の上書きを防ぐ
        fieldCamera.SetWinCameraActive(true);

        sequenceCoroutine = StartCoroutine(WinSequence(onComplete));
        return true;
    }

    // 床の色変更後に待機し、設定されたカメラ切り替え方式を開始
    private IEnumerator WinSequence(Action onComplete)
    {
        if (highlightDelay > 0.0f)
            yield return new WaitForSeconds(highlightDelay);

        if (switchMode == WinCameraSwitchMode.Cut)
            yield return CutSequence(onComplete);
        else
            yield return SmoothSequence(onComplete);
    }

    // CameraPointを瞬時に切り替え、各画角を指定時間表示
    private IEnumerator CutSequence(System.Action onComplete)
    {
        Vector3 startPosition = targetCamera.transform.position;
        Quaternion startRotation = targetCamera.transform.rotation;
        float startFieldOfView = targetCamera.fieldOfView;

        if(activeCameraPoints != null)
        {
            foreach (WinCameraPoint cameraPoint in activeCameraPoints)
            {
                if (cameraPoint == null || cameraPoint.Point == null)
                    continue;

                fieldCamera.StopWinCameraShake();
                targetCamera.transform.SetPositionAndRotation(cameraPoint.Point.position, cameraPoint.Point.rotation);
                ImpactFeedbackPlayer.Instance?.Play(ImpactFeedbackProfile);
                float duration = GetCameraPointDuration(cameraPoint);

                if (duration > 0.0f)
                    yield return new WaitForSeconds(duration);
                else
                    yield return null;
            }
        }

        fieldCamera.StopWinCameraShake();

        if (enableFinalZoom)
            yield return FinalZoomSequence();

        targetCamera.transform.SetPositionAndRotation(startPosition, startRotation);
        targetCamera.fieldOfView = startFieldOfView;

        fieldCamera.SetWinCameraActive(false);
        sequenceCoroutine = null;

        onComplete?.Invoke();
    }

    // CameraPoint間を補間移動し、各画角を指定時間表示
    private IEnumerator SmoothSequence(System.Action onComplete)
    {
        Vector3 originalPosition = targetCamera.transform.position;
        Quaternion originalRotation = targetCamera.transform.rotation;
        float originalFieldOfView = targetCamera.fieldOfView;

        if (activeCameraPoints != null)
        {
            foreach (WinCameraPoint cameraPoint in activeCameraPoints)
            {
                if (cameraPoint == null || cameraPoint.Point == null)
                    continue;

                fieldCamera.StopWinCameraShake();
                Vector3 startPosition = targetCamera.transform.position;
                Quaternion startRotation = targetCamera.transform.rotation;
                Vector3 targetPosition = cameraPoint.Point.position;
                Quaternion targetRotation = cameraPoint.Point.rotation;

                float elapsedTime = 0.0f;

                if (transitionDuration > 0.0f)
                {
                    while (elapsedTime < transitionDuration)
                    {
                        elapsedTime += Time.deltaTime;
                        float progress = Mathf.Clamp01(elapsedTime / transitionDuration);
                        float smoothProgress = Mathf.SmoothStep(0.0f, 1.0f, progress);

                        targetCamera.transform.position = Vector3.Lerp(startPosition, targetPosition, smoothProgress);
                        targetCamera.transform.rotation = Quaternion.Slerp(startRotation, targetRotation, smoothProgress);

                        yield return null;
                    }
                }

                targetCamera.transform.SetPositionAndRotation(targetPosition, targetRotation);
                ImpactFeedbackPlayer.Instance?.Play(ImpactFeedbackProfile);
                float duration = GetCameraPointDuration(cameraPoint);

                if (duration > 0.0f)
                    yield return new WaitForSeconds(duration);
                else
                    yield return null;
            }
        }

        fieldCamera.StopWinCameraShake();

        if (enableFinalZoom)
            yield return FinalZoomSequence();

        Vector3 returnStartPosition = targetCamera.transform.position;
        Quaternion returnStartRotation = targetCamera.transform.rotation;
        float returnElapsedTime = 0.0f;

        if (transitionDuration > 0.0f)
        {
            while (returnElapsedTime < transitionDuration)
            {
                returnElapsedTime += Time.deltaTime;
                float progress = Mathf.Clamp01(returnElapsedTime / transitionDuration);
                float smoothProgress = Mathf.SmoothStep(0.0f, 1.0f, progress);

                targetCamera.transform.position = Vector3.Lerp(returnStartPosition, originalPosition, smoothProgress);
                targetCamera.transform.rotation = Quaternion.Slerp(returnStartRotation, originalRotation, smoothProgress);

                yield return null;
            }
        }

        targetCamera.transform.SetPositionAndRotation(originalPosition, originalRotation);
        targetCamera.fieldOfView = originalFieldOfView;

        fieldCamera.SetWinCameraActive(false);
        sequenceCoroutine = null;

        onComplete?.Invoke();
    }

    // Uniform / Individualに応じて各CameraPointの表示時間を取得
    private float GetCameraPointDuration(WinCameraPoint cameraPoint)
    {
        if (timingMode == WinCameraTimingMode.Individual)
            return Mathf.Max(0.0f, cameraPoint.Duration);

        return Mathf.Max(0.0f, uniformInterval);
    }

    // 全CameraPoint表示後、勝利ラインへズームして一定時間保持
    private IEnumerator FinalZoomSequence()
    {
        if (!enableFinalZoom)
            yield break;

        Vector3 centerPosition = GetWinningLineCenter(winningStonePositions);

        Vector3 startPosition = targetCamera.transform.position;
        Quaternion startRotation = targetCamera.transform.rotation;
        float startFieldOfView = targetCamera.fieldOfView;

        float zoomDistance = GetRequiredZoomDistance(winningStonePositions, centerPosition);
        Vector3 targetPosition = centerPosition - targetCamera.transform.forward * zoomDistance;
        Quaternion targetRotation = Quaternion.LookRotation(centerPosition - targetPosition);

        float elapsedTime = 0.0f;

        while (elapsedTime < finalZoomDuration)
        {
            elapsedTime += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsedTime / finalZoomDuration);
            float smoothProgress = Mathf.SmoothStep(0.0f, 1.0f, progress);

            targetCamera.transform.position = Vector3.Lerp(startPosition, targetPosition, smoothProgress);
            targetCamera.transform.rotation = Quaternion.Slerp(startRotation, targetRotation, smoothProgress);
            targetCamera.fieldOfView = Mathf.Lerp(startFieldOfView, finalZoomFieldOfView, smoothProgress);

            yield return null;
        }

        targetCamera.transform.SetPositionAndRotation(targetPosition, targetRotation);
        targetCamera.fieldOfView = finalZoomFieldOfView;

        if (finalZoomHoldDuration > 0.0f)
            yield return new WaitForSeconds(finalZoomHoldDuration);
    }

    // タイルの四隅と奥行きを考慮し、勝利ライン全体が映る距離を計算
    private float GetRequiredZoomDistance(List<Vector3> positions, Vector3 centerPosition)
    {
        Quaternion cameraRotation = targetCamera.transform.rotation;
        Quaternion inverseRotation = Quaternion.Inverse(cameraRotation);

        float maxHorizontal = 0.0f;
        float maxVertical = 0.0f;
        float maxDepth = 0.0f;
        float halfTileSize = tileSize * 0.5f;

        foreach (Vector3 position in positions)
        {
            for (int x = -1; x <= 1; x += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    Vector3 cornerPosition = position + new Vector3(x * halfTileSize, 0.0f, z * halfTileSize);
                    Vector3 localPosition = inverseRotation * (cornerPosition - centerPosition);

                    maxHorizontal = Mathf.Max(maxHorizontal, Mathf.Abs(localPosition.x));
                    maxVertical = Mathf.Max(maxVertical, Mathf.Abs(localPosition.y));
                    maxDepth = Mathf.Max(maxDepth, -localPosition.z);
                }
            }
        }

        float verticalHalfFov = finalZoomFieldOfView * 0.5f * Mathf.Deg2Rad;
        float horizontalHalfFov = Mathf.Atan(Mathf.Tan(verticalHalfFov) * targetCamera.aspect);

        float verticalDistance = maxVertical / Mathf.Tan(verticalHalfFov);
        float horizontalDistance = maxHorizontal / Mathf.Tan(horizontalHalfFov);

        float requiredDistance = (Mathf.Max(verticalDistance, horizontalDistance) / finalZoomScreenMargin) + maxDepth;

        return Mathf.Max(minimumFinalZoomDistance, requiredDistance);
    }

    // カメラ演出全体の所要時間を計算し、駒の発光時間に利用
    private float GetTotalWinCameraDuration()
    {
        float totalDuration = highlightDelay;

        if (activeCameraPoints != null)
        {
            foreach (WinCameraPoint cameraPoint in activeCameraPoints)
            {
                if (cameraPoint == null || cameraPoint.Point == null)
                    continue;

                totalDuration += GetCameraPointDuration(cameraPoint);

                if (switchMode == WinCameraSwitchMode.Smooth)
                    totalDuration += transitionDuration;
            }
        }

        if (enableFinalZoom)
        {
            totalDuration += finalZoomDuration;
            totalDuration += finalZoomHoldDuration;
        }

        if (switchMode == WinCameraSwitchMode.Smooth)
            totalDuration += transitionDuration;

        return totalDuration;
    }

    // フィールド外の座標をGetFieldTileへ渡さないための判定
    private bool IsWithinField(Vector2Int coordinate, Vector2Int fieldSize)
    {
        return coordinate.x >= 0 && coordinate.x < fieldSize.x && coordinate.y >= 0 && coordinate.y < fieldSize.y;
    }

}
