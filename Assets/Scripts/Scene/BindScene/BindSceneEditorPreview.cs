#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class BindSceneEditorPreview
{
    private static BindScenePresentation current;
    private static AnimationModeDriver poseDriver;
    private static float lift;
    private static bool saving;

    static BindSceneEditorPreview()
    {
        EditorApplication.update += Update;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        EditorSceneManager.sceneClosing += OnSceneClosing;
        EditorSceneManager.sceneSaving += OnSceneSaving;
        EditorSceneManager.sceneSaved += OnSceneSaved;
        AssemblyReloadEvents.beforeAssemblyReload += Close;
        EditorApplication.quitting += Close;
    }

    private static BindScenePresentation FindInActiveScene()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded ||
            (scene.name != "BindSceneCharacterSelect" && scene.name != "BindSceneLayoutReview"))
            return null;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            var presentation = root.GetComponentInChildren<BindScenePresentation>();
            if (presentation != null && presentation.isActiveAndEnabled)
                return presentation;
        }

        return null;
    }

    private static void Update()
    {
        if (saving || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        if (current != null && current.isActiveAndEnabled && current.gameObject.scene == SceneManager.GetActiveScene())
        {
            if (!Mathf.Approximately(lift, current.IconAreaLift))
            {
                lift = current.IconAreaLift;
                current.LayoutPreview(lift);
                SceneView.RepaintAll();
            }
            return;
        }

        Close();
        var presentation = FindInActiveScene();
        if (presentation == null)
            return;

        current = presentation;
        lift = current.IconAreaLift;
        current.OpenLayoutPreview();
        SampleIdlePoses(current.gameObject.scene);
        SceneView.RepaintAll();
    }

    private static void SampleIdlePoses(Scene scene)
    {
        if (AnimationMode.InAnimationMode())
            return;

        poseDriver = ScriptableObject.CreateInstance<AnimationModeDriver>();
        poseDriver.hideFlags = HideFlags.HideAndDontSave;
        AnimationMode.StartAnimationMode(poseDriver);
        AnimationMode.BeginSampling();
        try
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Animator animator in root.GetComponentsInChildren<Animator>())
                {
                    if (animator.runtimeAnimatorController is AnimatorController controller &&
                        controller.layers.Length > 0 &&
                        controller.layers[0].stateMachine.defaultState?.motion is AnimationClip clip)
                    {
                        // The idle clips also animate their prefab root. Keep the scene's authored placement.
                        Transform model = animator.transform;
                        Vector3 position = model.localPosition;
                        Quaternion rotation = model.localRotation;
                        Vector3 scale = model.localScale;
                        AnimationMode.SampleAnimationClip(animator.gameObject, clip, Mathf.Min(0.35f, clip.length));
                        model.SetLocalPositionAndRotation(position, rotation);
                        model.localScale = scale;
                    }
                }
            }
        }
        finally
        {
            AnimationMode.EndSampling();
        }
    }

    private static void Close()
    {
        if (poseDriver != null)
        {
            if (AnimationMode.InAnimationMode(poseDriver))
                AnimationMode.StopAnimationMode(poseDriver);
            Object.DestroyImmediate(poseDriver);
            poseDriver = null;
        }

        if (current != null)
            current.CloseLayoutPreview();
        current = null;
    }

    private static void OnSceneClosing(Scene scene, bool removingScene)
    {
        if (current != null && current.gameObject.scene == scene)
            Close();
    }

    private static void OnSceneSaving(Scene scene, string path)
    {
        if (current != null && current.gameObject.scene == scene)
        {
            saving = true;
            Close();
        }
    }

    private static void OnSceneSaved(Scene scene) => saving = false;

    private static void OnPlayModeStateChanged(PlayModeStateChange change)
    {
        if (change == PlayModeStateChange.ExitingEditMode)
            Close();
    }

    internal static BindScenePresentation GetActivePreview()
    {
        Update();
        return current;
    }
}
#endif
