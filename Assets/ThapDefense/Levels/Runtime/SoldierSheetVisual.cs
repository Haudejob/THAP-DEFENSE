using UnityEngine;

namespace ThapDefense.Levels {
    [RequireComponent(typeof(SpriteRenderer))]
    public class SoldierSheetVisual : MonoBehaviour {
        static Sprite[][] clips;
        SpriteRenderer body;
        int pose;
        float elapsed;
        bool pendingHit;
        bool dying;
        bool effect;

        static bool Load() {
            if (clips != null) return true;
            var asset = Resources.Load<TextAsset>("LevelArt/soldier_sheet");
            if (!asset) return false;
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(asset.bytes, true) || texture.width != 1536 || texture.height != 1024) {
                Destroy(texture);
                return false;
            }
            texture.wrapMode = TextureWrapMode.Clamp;
            clips = new[] {
                Row(texture, 5, 185, 173, new[] {130, 325, 535, 746, 956}, new[] {218, 432, 642, 852}),
                Row(texture, 200, 412, 380, new[] {130, 324, 531, 761, 1010, 1205, 1411}, new[] {218, 434, 656, 858, 1080, 1308}),
                Row(texture, 414, 594, 580, new[] {130, 326, 540, 741}, new[] {218, 432, 641}),
                Row(texture, 605, 799, 780, new[] {130, 327, 531, 748, 968, 1180, 1438}, new[] {218, 432, 642, 848, 1052, 1260}),
                Row(texture, 800, 1024, 968, new[] {114, 322, 547, 773, 995, 1210, 1440}, new[] {221, 436, 662, 883, 1098, 1321})
            };
            return true;
        }

        static Sprite[] Row(Texture2D texture, int top, int bottom, int anchorY, int[] edges, int[] anchors) {
            var frames = new Sprite[anchors.Length];
            for (int i = 0; i < frames.Length; i++) {
                float width = edges[i + 1] - edges[i];
                var rect = new Rect(edges[i], texture.height - bottom, width, bottom - top);
                var pivot = new Vector2((anchors[i] - edges[i]) / width, (bottom - anchorY) / rect.height);
                frames[i] = Sprite.Create(texture, rect, pivot, 490, 0, SpriteMeshType.FullRect);
            }
            return frames;
        }

        public static SpriteRenderer Create(Transform parent, Vector3 position, bool summon = false) {
            if (!Load()) return null;
            var actor = new GameObject(summon ? "Summon effect" : "Soldier");
            actor.transform.SetParent(parent, false);
            actor.transform.localPosition = position;
            var animation = actor.AddComponent<SoldierSheetVisual>();
            animation.body = actor.GetComponent<SpriteRenderer>();
            animation.body.sortingOrder = summon ? 18 : 19;
            animation.effect = summon;
            animation.SetPose(summon ? 4 : 0);
            actor.transform.localScale = Vector3.one * (summon ? 4.6f : 2f);
            return animation.body;
        }

        public void Attack(float targetX) {
            body.flipX = targetX < transform.position.x;
            if (pose != 1 && pose != 2) SetPose(1);
        }

        public void Hit() {
            if (pose == 1) pendingHit = true;
            else SetPose(2);
        }

        public void Fall(Transform matchRoot) {
            transform.SetParent(matchRoot, true);
            dying = true;
            SetPose(3);
        }

        void SetPose(int next) {
            pose = next;
            elapsed = 0;
            body.sprite = clips[pose][0];
        }

        void Update() {
            elapsed += Time.deltaTime;
            var frames = clips[pose];
            float frameTime = pose == 0 ? .16f : pose == 3 ? .11f : .075f;
            int frame = Mathf.FloorToInt(elapsed / frameTime);
            if (pose == 0) {
                body.sprite = frames[frame % frames.Length];
            } else if (frame < frames.Length) {
                body.sprite = frames[frame];
            } else if (dying || effect) {
                body.sprite = frames[frames.Length - 1];
                if (effect || elapsed >= frames.Length * frameTime + .35f) Destroy(gameObject);
            } else {
                SetPose(pendingHit ? 2 : 0);
                pendingHit = false;
            }
        }
    }
}

