using UnityEngine;

namespace ProjectCap
{
    /// <summary>
    /// 게임 내 오디오 재생 및 관리를 담당하는 매니저 클래스입니다.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        private static AudioManager _instance;
        public static AudioManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindFirstObjectByType<AudioManager>();
                    if (_instance == null)
                    {
                        GameObject go = new GameObject("AudioManager");
                        _instance = go.AddComponent<AudioManager>();
                    }
                }
                return _instance;
            }
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public void PlaySfx(AudioClip clip)
        {
            if (clip == null) return;
            // TODO: SFX 재생 로직 구현
        }

        public void PlayBgm(AudioClip clip)
        {
            if (clip == null) return;
            // TODO: BGM 재생 로직 구현
        }
    }
}
