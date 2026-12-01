using UnityEngine;

namespace ThapDefense.Coursework {
    public class ArcherSheetVisual : MonoBehaviour {
        const float PixelsPerUnit = 400f;
        const float FrameTime = .045f;
        static readonly Sprite[] Bases = new Sprite[3];
        static readonly Sprite[][] Frames = new Sprite[3][];
        Sprite[] frames;
        Transform artRoot;
        Transform aim;
        SpriteRenderer pedestalRenderer;
        SpriteRenderer head;
        float elapsed;
        bool firing;

        public static bool TryAttach(Transform root, Transform turret, out ArcherSheetVisual visual) {
            visual = null;
            if (!LoadSprites(0)) return false;
            var pedestal = new GameObject("Archer base");
            pedestal.transform.SetParent(root, false);
            var renderer = pedestal.AddComponent<SpriteRenderer>();
            renderer.sprite = Bases[0];
            renderer.sortingOrder = 11;

            turret.localPosition = new Vector3(.02f, .43f);
            visual = turret.gameObject.AddComponent<ArcherSheetVisual>();
            visual.head = turret.gameObject.AddComponent<SpriteRenderer>();
            visual.artRoot = root;
            visual.aim = turret;
            visual.pedestalRenderer = renderer;
            visual.SetLevel(1);
            visual.head.sortingOrder = 14;
            return true;
        }

        static bool LoadSprites(int tier) {
            if (Bases[tier]) return true;
            var source = Resources.Load<TextAsset>(tier == 0 ? "LevelArt/archer_sheet" : $"LevelArt/archer_sheet_lv{tier + 1}");
            if (!source) return false;
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(source.bytes, true) || texture.width != 1659 || texture.height != 948) {
                Destroy(texture);
                return false;
            }
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            Bases[tier] = tier == 2
                ? Slice(texture, 249, 165, 470, 420, 483, 486, 450)
                : Slice(texture, 285, 175, 402, 380, 481, 456);
            int[] edges = tier == 0 ? new[] { 20, 292, 566, 820, 1124, 1393, 1659 }
                : tier == 1 ? new[] { 10, 299, 575, 836, 1129, 1395, 1659 }
                : new[] { 8, 291, 562, 828, 1123, 1383, 1659 };
            int[] mounts = tier == 0 ? new[] { 145, 418, 690, 961, 1233, 1510 }
                : tier == 1 ? new[] { 146, 421, 694, 962, 1242, 1519 }
                : new[] { 155, 426, 693, 955, 1233, 1509 };
            Frames[tier] = new Sprite[6];
            for (int i = 0; i < Frames[tier].Length; i++)
                Frames[tier][i] = Slice(texture, edges[i], 625, edges[i + 1] - edges[i], 290, mounts[i], tier == 2 ? 865 : 860);
            return true;
        }

        static Sprite Slice(Texture2D texture, int x, int y, int width, int height, int anchorX, int anchorY, float pixelsPerUnit = PixelsPerUnit) {
            var rect = new Rect(x, texture.height - y - height, width, height);
            var pivot = new Vector2((anchorX - x) / (float)width, (y + height - anchorY) / (float)height);
            return Sprite.Create(texture, rect, pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        public void SetLevel(int level) {
            int tier = Mathf.Clamp(level - 1, 0, 2);
            artRoot.localScale = Vector3.one * (1.20f + .10f * tier);
            if (!LoadSprites(tier)) return;
            pedestalRenderer.sprite = Bases[tier];
            aim.localPosition = new Vector3(tier == 1 ? .027f : .02f, tier == 2 ? .45f : .43f);
            frames = Frames[tier];
            firing = false;
            head.sprite = frames[0];
        }

        public void PlayShot() {
            elapsed = 0;
            firing = true;
            head.sprite = frames[0];
        }

        void Update() {
            if (!firing) return;
            elapsed += Time.deltaTime;
            int frame = Mathf.FloorToInt(elapsed / FrameTime);
            firing = frame < frames.Length;
            head.sprite = firing ? frames[frame] : frames[0];
        }
    }
}

