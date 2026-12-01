using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace ThapDefense.Coursework {
    public sealed class MenuBackgroundVideo : MonoBehaviour {
        static Texture2D still;
        RawImage backdrop;
        VideoPlayer player;

        public void Initialize(RawImage image) {
            backdrop = image;
            if (!still) {
                var asset = Resources.Load<TextAsset>("LevelArt/MenuStill");
                if (asset) {
                    still = new Texture2D(2, 2);
                    if (!still.LoadImage(asset.bytes, true)) {
                        Destroy(still);
                        still = null;
                    } else still.wrapMode = TextureWrapMode.Clamp;
                }
            }
            if (still) backdrop.texture = still;

            var clip = Resources.Load<VideoClip>("LevelArt/MenuLoop");
            if (!clip) return;
            player = gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.clip = clip;
            player.isLooping = true;
            player.audioOutputMode = VideoAudioOutputMode.None;
            player.renderMode = VideoRenderMode.APIOnly;
            player.waitForFirstFrame = true;
            player.sendFrameReadyEvents = true;
            player.frameReady += ShowFirstFrame;
            player.errorReceived += RestoreStill;
            player.Play();
        }

        void ShowFirstFrame(VideoPlayer source, long frame) {
            if (!source.texture || !isActiveAndEnabled) return;
            backdrop.texture = source.texture;
            source.sendFrameReadyEvents = false;
        }

        void RestoreStill(VideoPlayer source, string message) {
            if (backdrop) backdrop.texture = still;
            Debug.LogWarning("Menu video: " + message, this);
        }

        void OnEnable() {
            if (!player) return;
            player.sendFrameReadyEvents = true;
            player.Play();
        }

        void OnDisable() {
            if (!player) return;
            player.Stop();
            backdrop.texture = still;
        }
    }
}
