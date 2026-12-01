using ThapDefense.Coursework;
using UnityEngine;
using UnityEngine.UI;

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

            var anchor = new Vector2(.5f, 1);
            var group = UIFactory.Rect(ui.modalCard, "Music Volume", anchor,
                new Vector2(0, -444), new Vector2(720, 86));
            ui.musicSettings = group.gameObject;
            var label = UIFactory.Label(group, "Music Volume Label", anchor, Vector2.zero,
                new Vector2(720, 34), VolumeLabel(), 23, TextAnchor.MiddleCenter);
            var track = UIFactory.Rect(group, "Music Slider", anchor,
                new Vector2(0, -38), new Vector2(720, 44));
            UIFactory.Panel(track, new Color(.18f, .19f, .20f));
            var slider = track.gameObject.AddComponent<Slider>();
            var handle = UIFactory.Rect(track, "Handle", Vector2.one * .5f,
                Vector2.zero, new Vector2(32, -10));
            var grip = UIFactory.Panel(handle, UIFactory.Gold);
            slider.handleRect = handle;
            slider.targetGraphic = grip;
            slider.SetValueWithoutNotify(music.volume);
            slider.onValueChanged.AddListener(value => {
                music.volume = value;
                PlayerPrefs.SetFloat(VolumeKey, value);
                label.text = VolumeLabel();
            });
            group.gameObject.SetActive(false);
        }

        string VolumeLabel() => $"Nhạc nền: {music.volume * 100:0}%";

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
