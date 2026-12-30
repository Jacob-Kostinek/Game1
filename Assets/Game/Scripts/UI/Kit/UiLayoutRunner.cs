using UnityEngine;

namespace InfinityForge.UI
{
    /// <summary>Creates itself once, applies the saved interface scale and density, and keeps them in step with the Settings page.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class UiLayoutRunner : MonoBehaviour
    {
        private float nextCheck;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (FindAnyObjectByType<UiLayoutRunner>() != null) return;
            var go = new GameObject("UiLayoutRunner");
            DontDestroyOnLoad(go);
            go.AddComponent<UiLayoutRunner>();
        }

        private void OnEnable() { UiPreferencesStore.Changed += OnChanged; }
        private void OnDisable() { UiPreferencesStore.Changed -= OnChanged; }
        private void Start() { UiLayout.ApplyAll(); }
        private void OnChanged() { UiLayout.ApplyAll(); }

        private void Update()
        {
            // documents that appear later (a page built on first open) register themselves; the panel settings are only looked up again now and then
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 2f;
            UiLayout.ApplyScale(UiPreferencesStore.Current.scalePercent);
        }

        private void OnApplicationQuit() { UiLayout.RestorePanels(); }
        private void OnDestroy() { UiLayout.RestorePanels(); }
    }
}
