using UnityEngine;

namespace ThapDefense.Coursework {
    [RequireComponent(typeof(SpriteRenderer))]
    public class EnemySheetVisual : MonoBehaviour {
        static readonly string[] Names = { "Goblin", "Skeleton", "Orc", "VolcanicOrcKing" };
        static readonly Sprite[][][] Cache = new Sprite[6][][];
        Sprite[][] clips;
        SpriteRenderer render;
        int pose;
        float elapsed;
        float step;
        bool dying, siegePose;

        public static EnemySheetVisual Create(Transform parent, EnemyDefinition enemy, bool dragon = false, bool mordrak = false) {
            int kind = mordrak ? 5 : dragon ? 4 : (int)enemy.type;
            if (Cache[kind] == null) {
                var asset = Resources.Load<TextAsset>("LevelArt/Enemies/" + (mordrak ? "Mordrak" : dragon ? "AshstormDragon" : Names[kind]));
                if (!asset) return null;
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!texture.LoadImage(asset.bytes, true) || texture.width != 1774 || texture.height != 887) {
                    Destroy(texture);
                    return null;
                }
                texture.wrapMode = TextureWrapMode.Clamp;
                var counts = new[] { 8, enemy.type == EnemyType.Boss && !dragon && !mordrak ? 7 : 6, 3, 4 };
                var rows = new Sprite[counts.Length][];
                for (int row = 0; row < counts.Length; row++) {
                    rows[row] = new Sprite[counts[row]];
                    int top = Mathf.RoundToInt(row * texture.height / 4f);
                    int bottom = Mathf.RoundToInt((row + 1) * texture.height / 4f);
                    for (int col = 0; col < counts[row]; col++) {
                        int left = Mathf.RoundToInt(col * texture.width / 8f);
                        int right = Mathf.RoundToInt((col + 1) * texture.width / 8f);
                        var rect = new Rect(left, texture.height - bottom, right - left, bottom - top);
                        rows[row][col] = Sprite.Create(texture, rect, new Vector2(.5f, .17f), 190f / enemy.size, 0, SpriteMeshType.FullRect);
                    }
                }
                if (dragon) {
                    System.Array.Resize(ref rows, 5);
                    rows[4] = new[] { rows[0][0], rows[2][1], rows[2][0], rows[2][2], rows[0][0] };
                }
                Cache[kind] = rows;
            }

            var actor = new GameObject(enemy.displayName + " Visual");
            actor.transform.SetParent(parent, false);
            actor.transform.localScale = Vector3.one * 1.55f;
            var visual = actor.AddComponent<EnemySheetVisual>();
            visual.clips = Cache[kind];
            visual.render = actor.GetComponent<SpriteRenderer>();
            visual.render.sortingOrder = 12;
            visual.step = enemy.type == EnemyType.Goblin ? .075f : enemy.type == EnemyType.Boss ? .15f : .115f;
            visual.render.sprite = visual.clips[0][0];
            return visual;
        }

        public void Move(float dx, float speedFactor, float dt) {
            if (Mathf.Abs(dx) > .0001f) render.flipX = dx < 0;
            if (pose == 0) {
                elapsed += dt * speedFactor;
                render.sprite = clips[0][Mathf.FloorToInt(elapsed / step) % clips[0].Length];
            }
        }

        public void CastAshstorm() {
            if (clips.Length > 4) SetPose(4);
        }

        public void Attack(float targetX) {
            if (pose == 4 || siegePose) return;
            render.flipX = targetX < transform.position.x;
            SetPose(1);
        }

        public void Hit() {
            if (pose == 0 && !siegePose) SetPose(2);
        }

        public void SiegeFrame(int frame) {
            if (dying) return;
            siegePose = frame >= 0;
            if (siegePose) render.sprite = clips[1][frame];
            else SetPose(0);
        }

        public void Die(Transform matchRoot) {
            siegePose = false;
            transform.SetParent(matchRoot, true);
            dying = true;
            SetPose(3);
        }

        void SetPose(int next) {
            pose = next;
            elapsed = 0;
            render.sprite = clips[pose][0];
        }

        void Update() {
            if (pose == 0 || siegePose) return;
            elapsed += Time.deltaTime;
            float interval = pose == 4 ? .24f : pose == 2 ? .067f : .095f;
            int frame = Mathf.FloorToInt(elapsed / interval);
            var frames = clips[pose];
            if (frame < frames.Length) render.sprite = frames[frame];
            else if (!dying) SetPose(0);
            else if (elapsed >= frames.Length * interval + .25f) Destroy(gameObject);
            else render.sprite = frames[frames.Length - 1];
        }
    }
}
