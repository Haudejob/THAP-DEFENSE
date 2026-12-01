using ThapDefense.Coursework;
using UnityEngine;

namespace ThapDefense.Levels {
    public class LevelMusic : MonoBehaviour {
        const string VolumeKey = "THAP.MusicVolume";
        AudioSource music;

        public void Initialize(GameUI ui) {
            var clip = Resources.Load<AudioClip>("LevelArt/Music/BloodyMary");
            if (!clip) return;

            music = gameObject.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;
            music.spatialBlend = 0;
            music.clip = clip;
            music.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, .35f));

            var group = UIFactory.Stretch(ui.audioCard, "Music Volume");
            ui.musicSettings = group.gameObject;
            var slider = UIFactory.AudioSlider(group, "Nhạc nền", "♪", -105, out var label);
            label.text = VolumeLabel();
            slider.SetValueWithoutNotify(music.volume);
            slider.onValueChanged.AddListener(value => {
                music.volume = value;
                PlayerPrefs.SetFloat(VolumeKey, value);
                label.text = VolumeLabel();
            });
            group.gameObject.SetActive(false);
        }

        string VolumeLabel() => $"{music.volume * 100:0}%";

        void Start() {
            if (music) music.Play();
        }

        void OnApplicationPause(bool paused) {
            if (paused && music) PlayerPrefs.Save();
        }

        void OnDestroy() {
            if (music) PlayerPrefs.Save();
        }
    }
}
