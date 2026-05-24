using UnityEngine;
using System.Collections;

namespace ProjectCap.Core
{
    /**
     * @file EnvironmentManager.cs
     * @purpose 게임 내 환경(낮/밤) 조명과 분위기를 관리합니다.
     */
    public class EnvironmentManager : MonoBehaviour
    {
        public static EnvironmentManager Instance { get; private set; }

        [Header("Sun Settings")]
        [SerializeField] private Light sunLight;
        [SerializeField] private float dayIntensity = 1.0f;
        [SerializeField] private float nightIntensity = 0.05f;
        [SerializeField] private Color daySunColor = Color.white;
        [SerializeField] private Color nightSunColor = new Color(0.2f, 0.2f, 0.5f);

        [Header("Ambient Settings")]
        [SerializeField] private Color dayAmbientColor = new Color(0.5f, 0.5f, 0.5f);
        [SerializeField] private Color nightAmbientColor = new Color(0.05f, 0.05f, 0.1f);

        [Header("Skybox Settings")]
        [SerializeField] private Material daySkybox;
        [SerializeField] private Material nightSkybox;
        [SerializeField] private float dayExposure = 1.0f;
        [SerializeField] private float nightExposure = 0.1f;

        [Header("Fog Settings")]
        [SerializeField] private bool useFog = true;
        [SerializeField] private Color dayFogColor = new Color(0.5f, 0.6f, 0.7f);
        [SerializeField] private Color nightFogColor = new Color(0.02f, 0.02f, 0.05f);
        [SerializeField] private float nightFogDensity = 0.05f;

        [Header("Transition Settings")]
        [SerializeField] private float transitionDuration = 5.0f;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);

            // 시작 시 태양빛 자동 할당 시도
            if (sunLight == null)
            {
                Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
                foreach (var l in lights)
                {
                    if (l.type == LightType.Directional)
                    {
                        sunLight = l;
                        break;
                    }
                }
            }
        }

        public void ChangeToNight()
        {
            StopAllCoroutines();
            StartCoroutine(TransitionRoutine(true));
        }

        public void ChangeToDay()
        {
            StopAllCoroutines();
            StartCoroutine(TransitionRoutine(false));
        }

        private IEnumerator TransitionRoutine(bool toNight)
        {
            float elapsed = 0f;
            
            float startIntensity = sunLight != null ? sunLight.intensity : dayIntensity;
            float targetIntensity = toNight ? nightIntensity : dayIntensity;

            Color startSunColor = sunLight != null ? sunLight.color : daySunColor;
            Color targetSunColor = toNight ? nightSunColor : daySunColor;

            Color startAmbient = RenderSettings.ambientLight;
            Color targetAmbient = toNight ? nightAmbientColor : dayAmbientColor;

            Color startFogColor = RenderSettings.fogColor;
            Color targetFogColor = toNight ? nightFogColor : dayFogColor;

            // 스카이박스 재질 교체
            if (toNight && nightSkybox != null) RenderSettings.skybox = nightSkybox;
            else if (!toNight && daySkybox != null) RenderSettings.skybox = daySkybox;

            while (elapsed < transitionDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / transitionDuration;
                float smoothT = Mathf.SmoothStep(0, 1, t);

                // 태양 강도 및 색상 조절
                if (sunLight != null)
                {
                    sunLight.intensity = Mathf.Lerp(startIntensity, targetIntensity, smoothT);
                    sunLight.color = Color.Lerp(startSunColor, targetSunColor, smoothT);
                }

                // 환경광 및 안개 조절
                RenderSettings.ambientLight = Color.Lerp(startAmbient, targetAmbient, smoothT);
                RenderSettings.fogColor = Color.Lerp(startFogColor, targetFogColor, smoothT);
                
                if (toNight)
                    RenderSettings.fogDensity = Mathf.Lerp(0.01f, nightFogDensity, smoothT);

                // 하늘 노출도(밝기) 조절
                if (RenderSettings.skybox != null && RenderSettings.skybox.HasProperty("_Exposure"))
                {
                    float currentExposure = Mathf.Lerp(toNight ? dayExposure : nightExposure, toNight ? nightExposure : dayExposure, smoothT);
                    RenderSettings.skybox.SetFloat("_Exposure", currentExposure);
                }

                yield return null;
            }
        }
    }
}
