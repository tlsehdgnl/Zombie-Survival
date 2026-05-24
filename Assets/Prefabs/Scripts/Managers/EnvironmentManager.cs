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
        [SerializeField] private float dayIntensity = 1.2f; // 지상은 충분히 밝게
        [SerializeField] private float nightIntensity = 0.2f; 
        [SerializeField] private Color daySunColor = Color.white;
        [SerializeField] private Color nightSunColor = new Color(0.3f, 0.3f, 0.6f);

        [Header("Ambient Settings")]
        [SerializeField] private Color dayAmbientColor = new Color(0.5f, 0.5f, 0.5f);
        [SerializeField] private Color nightAmbientColor = new Color(0.15f, 0.15f, 0.25f);

        [Header("Skybox Settings")]
        [SerializeField] private Material daySkybox;
        [SerializeField] private Material nightSkybox;
        [SerializeField] private float dayExposure = 0.6f; // 구름이 잘 보이도록 낮춤
        [SerializeField] private float nightExposure = 0.4f; 

        [Header("Fog Settings")]
        [SerializeField] private bool useFog = true;
        [SerializeField] private Color dayFogColor = new Color(0.5f, 0.6f, 0.7f);
        [SerializeField] private Color nightFogColor = new Color(0.05f, 0.05f, 0.1f);
        [SerializeField] private float nightFogDensity = 0.03f;

        [Header("Transition Settings")]
        [SerializeField] private float transitionDuration = 5.0f;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);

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

        private void Start()
        {
            ApplyDaySettingsImmediately();
        }

        private void ApplyDaySettingsImmediately()
        {
            if (sunLight != null)
            {
                sunLight.intensity = dayIntensity;
                sunLight.color = daySunColor;
            }
            RenderSettings.ambientLight = dayAmbientColor;
            
            if (daySkybox != null) RenderSettings.skybox = daySkybox;
            if (RenderSettings.skybox != null && RenderSettings.skybox.HasProperty("_Exposure"))
            {
                RenderSettings.skybox.SetFloat("_Exposure", dayExposure);
            }
            
            RenderSettings.fogColor = dayFogColor;
            RenderSettings.fogDensity = 0.01f;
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

            if (toNight && nightSkybox != null) RenderSettings.skybox = nightSkybox;
            else if (!toNight && daySkybox != null) RenderSettings.skybox = daySkybox;

            while (elapsed < transitionDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / transitionDuration;
                float smoothT = Mathf.SmoothStep(0, 1, t);

                if (sunLight != null)
                {
                    sunLight.intensity = Mathf.Lerp(startIntensity, targetIntensity, smoothT);
                    sunLight.color = Color.Lerp(startSunColor, targetSunColor, smoothT);
                }

                RenderSettings.ambientLight = Color.Lerp(startAmbient, targetAmbient, smoothT);
                RenderSettings.fogColor = Color.Lerp(startFogColor, targetFogColor, smoothT);
                
                if (toNight)
                    RenderSettings.fogDensity = Mathf.Lerp(0.01f, nightFogDensity, smoothT);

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
