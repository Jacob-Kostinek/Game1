#if UNITY_EDITOR || DEBUG
using UnityEngine;
using UnityEngine.InputSystem;
using InfinityForge.Visual;

namespace InfinityForge.StyleLab
{
    /// <summary>
    /// Style Lab scene controller (Task V1.1). Keys: 1/2/3/4 = Faceted Clean / Industrial Moody / Toon Bold / Faceted Natural,
    /// 0 = plain (no profile). Also carries the labels that the capture tool and performance recorder put in
    /// file names/metadata. Exists only in the Style Lab scene; never touches gameplay or saves.
    /// </summary>
    public class StyleLabController : MonoBehaviour
    {
        [SerializeField] private VisualProfile[] profiles;
        [SerializeField] private ProfileApplier applier;
        [Tooltip("Shown in capture file names and baseline reports.")]
        [SerializeField] private string scenario = "shell";
        [Tooltip("Camera preset label for captures (the Camera Lab arrives in V1.4).")]
        [SerializeField] private string cameraPreset = "C0-current";
        [SerializeField] private int startIndex = 1;

        private int activeIndex; // 0 = plain, 1..n = profiles[index-1]

        public string Scenario { get { return scenario; } }
        public string CameraPreset { get { return cameraPreset; } }
        public string StyleName
        {
            get
            {
                if (activeIndex <= 0 || profiles == null || activeIndex > profiles.Length || profiles[activeIndex - 1] == null)
                    return "Plain";
                return profiles[activeIndex - 1].style.ToString();
            }
        }

        /// <summary>Lets the lab stage put environment / preset / camera into capture file names.</summary>
        public void SetLabels(string scenarioLabel, string cameraLabel)
        {
            scenario = scenarioLabel;
            cameraPreset = cameraLabel;
        }

        public void Configure(VisualProfile[] lab, ProfileApplier profileApplier)
        {
            profiles = lab;
            applier = profileApplier;
        }

        private void Start()
        {
            SetStyle(startIndex);
        }

        private void Update()
        {
            Keyboard k = Keyboard.current;
            if (k == null) return;
            if (k.digit0Key.wasPressedThisFrame) SetStyle(0);
            if (k.digit1Key.wasPressedThisFrame) SetStyle(1);
            if (k.digit2Key.wasPressedThisFrame) SetStyle(2);
            if (k.digit3Key.wasPressedThisFrame) SetStyle(3);
            if (k.digit4Key.wasPressedThisFrame) SetStyle(4);
        }

        public void SetStyle(int index)
        {
            if (applier == null) return;
            if (index <= 0 || profiles == null || index > profiles.Length || profiles[index - 1] == null)
            {
                activeIndex = 0;
                applier.Reset();
                return;
            }
            activeIndex = index;
            applier.Apply(profiles[index - 1]);
        }

        private void OnGUI()
        {
            GUI.Label(new Rect(10, Screen.height - 28, 700, 24),
                "Style Lab - [0] plain  [1] Faceted Clean  [2] Industrial Moody  [3] Toon Bold  [4] Faceted Natural   |   active: " + StyleName);
        }
    }
}
#endif
