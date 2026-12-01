using UnityEngine;

namespace ThapDefense.Coursework {
    public class TowerSheetVisual : MonoBehaviour {
        const float PixelsPerUnit = 400f;
        const float FrameTime = .045f;
        static readonly Sprite[] Bases = new Sprite[12];
        static readonly Sprite[][] Frames = new Sprite[12][];
        readonly struct SheetLayout {
            public readonly RectInt BaseRect;
            public readonly Vector2Int BasePivot;
            public readonly float MountHeight;
            public readonly int[] Edges, MountX, MountY;

            public SheetLayout(RectInt rect, Vector2Int pivot, float height, int[] edges, int[] mountX, int[] mountY) {
                BaseRect = rect;
                BasePivot = pivot;
                MountHeight = height;
                Edges = edges;
                MountX = mountX;
                MountY = mountY;
            }
        }

        static readonly string[] SheetNames = { "Archer", "Canon", "Magic", "Ice" };
        static readonly SheetLayout[] OtherLayouts = {
            new SheetLayout(new RectInt(262, 178, 432, 380), new Vector2Int(478, 461), 0.4400f, new[] { 0, 277, 553, 830, 1106, 1383, 1659 }, new[] { 138, 413, 687, 959, 1230, 1505 }, new[] { 865, 863, 863, 863, 863, 863 }), // CanonTowerLV1
            new SheetLayout(new RectInt(243, 155, 473, 428), new Vector2Int(479, 474), 0.4975f, new[] { 0, 278, 555, 830, 1106, 1383, 1659 }, new[] { 137, 413, 686, 958, 1232, 1506 }, new[] { 870, 870, 870, 869, 869, 869 }), // CanonTowerLV2
            new SheetLayout(new RectInt(243, 156, 502, 427), new Vector2Int(494, 475), 0.4975f, new[] { 0, 279, 560, 830, 1107, 1383, 1659 }, new[] { 134, 413, 686, 962, 1237, 1513 }, new[] { 870, 871, 874, 871, 871, 871 }), // CanonTowerLV3
            new SheetLayout(new RectInt(267, 192, 426, 369), new Vector2Int(480, 466), 0.4250f, new[] { 0, 277, 553, 830, 1106, 1383, 1659 }, new[] { 154, 419, 685, 941, 1225, 1501 }, new[] { 860, 859, 860, 858, 860, 860 }), // MagicTowerLV1
            new SheetLayout(new RectInt(256, 171, 449, 397), new Vector2Int(480, 467), 0.4600f, new[] { 0, 277, 553, 830, 1106, 1382, 1659 }, new[] { 137, 410, 677, 947, 1218, 1492 }, new[] { 852, 852, 852, 852, 852, 852 }), // MagicTowerLV2
            new SheetLayout(new RectInt(236, 169, 499, 419), new Vector2Int(485, 481), 0.4875f, new[] { 0, 277, 553, 830, 1106, 1383, 1659 }, new[] { 145, 420, 693, 966, 1239, 1513 }, new[] { 863, 863, 863, 863, 863, 863 }), // MagicTowerLV3
            new SheetLayout(new RectInt(249, 170, 446, 407), new Vector2Int(472, 473), 0.4725f, new[] { 0, 277, 553, 830, 1106, 1383, 1659 }, new[] { 144, 421, 693, 960, 1236, 1513 }, new[] { 877, 877, 877, 877, 877, 877 }), // IceTowerLV1
            new SheetLayout(new RectInt(245, 172, 470, 425), new Vector2Int(480, 489), 0.4950f, new[] { 0, 277, 553, 830, 1106, 1383, 1659 }, new[] { 137, 409, 684, 956, 1232, 1505 }, new[] { 861, 863, 863, 863, 863, 863 }), // IceTowerLV2
            new SheetLayout(new RectInt(228, 162, 497, 442), new Vector2Int(476, 492), 0.5150f, new[] { 0, 277, 553, 830, 1113, 1383, 1659 }, new[] { 140, 411, 687, 964, 1243, 1514 }, new[] { 857, 858, 858, 857, 859, 858 }), // IceTowerLV3
        };
        TowerType towerType;
        Sprite[] frames;
        Transform artRoot;
        Transform aim;
        SpriteRenderer pedestalRenderer;
        SpriteRenderer head;
        float elapsed;
        bool firing;

        public static bool TryAttach(TowerType type, Transform root, Transform turret, out TowerSheetVisual visual) {
            visual = null;
            if (!LoadSprites(type, 0)) return false;
            var pedestal = new GameObject("Tower base");
            pedestal.transform.SetParent(root, false);
            var renderer = pedestal.AddComponent<SpriteRenderer>();

            renderer.sortingOrder = 11;

            turret.localPosition = new Vector3(.02f, .43f);
            visual = turret.gameObject.AddComponent<TowerSheetVisual>();
            visual.head = turret.gameObject.AddComponent<SpriteRenderer>();
            visual.towerType = type;
            visual.artRoot = root;
            visual.aim = turret;
            visual.pedestalRenderer = renderer;
            visual.SetLevel(1);
            visual.head.sortingOrder = 14;
            return true;
        }

        static bool LoadSprites(TowerType type, int tier) {
            int slot = (int)type * 3 + tier;
            if (Bases[slot]) return true;
            var name = type == TowerType.Archer
                ? (tier == 0 ? "archer_sheet" : $"archer_sheet_lv{tier + 1}")
                : $"{SheetNames[(int)type]}TowerLV{tier + 1}";
            var source = Resources.Load<TextAsset>("LevelArt/" + name);
            if (!source) return false;
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(source.bytes, true) || texture.width != 1659 || texture.height != 948) {
                Destroy(texture);
                return false;
            }
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            if (type != TowerType.Archer) {
                var layout = OtherLayouts[slot - 3];
                var rect = layout.BaseRect;
                Bases[slot] = Slice(texture, rect.x, rect.y, rect.width, rect.height, layout.BasePivot.x, layout.BasePivot.y);
                Frames[slot] = new Sprite[6];
                for (int i = 0; i < 6; i++) {
                    int left = layout.Edges[i];
                    Frames[slot][i] = Slice(texture, left, 610, layout.Edges[i + 1] - left, 318, layout.MountX[i], layout.MountY[i]);
                }
                return true;
            }
            Bases[slot] = tier == 2
                ? Slice(texture, 249, 165, 470, 420, 483, 486, 450)
                : Slice(texture, 285, 175, 402, 380, 481, 456);
            int[] edges = tier == 0 ? new[] { 20, 292, 566, 820, 1124, 1393, 1659 }
                : tier == 1 ? new[] { 10, 299, 575, 836, 1129, 1395, 1659 }
                : new[] { 8, 291, 562, 828, 1123, 1383, 1659 };
            int[] mounts = tier == 0 ? new[] { 145, 418, 690, 961, 1233, 1510 }
                : tier == 1 ? new[] { 146, 421, 694, 962, 1242, 1519 }
                : new[] { 155, 426, 693, 955, 1233, 1509 };
            Frames[slot] = new Sprite[6];
            for (int i = 0; i < Frames[slot].Length; i++)
                Frames[slot][i] = Slice(texture, edges[i], 625, edges[i + 1] - edges[i], 290, mounts[i], tier == 2 ? 865 : 860);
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
            if (!LoadSprites(towerType, tier)) return;
            int slot = (int)towerType * 3 + tier;
            pedestalRenderer.sprite = Bases[slot];
            aim.localPosition = towerType == TowerType.Archer
                ? new Vector3(tier == 1 ? .027f : .02f, tier == 2 ? .45f : .43f)
                : Vector3.up * OtherLayouts[slot - 3].MountHeight;
            frames = Frames[slot];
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



