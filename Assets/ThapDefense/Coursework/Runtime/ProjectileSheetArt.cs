using UnityEngine;

namespace ThapDefense.Coursework {
    static class ProjectileSheetArt {
        static readonly string[] Names = { "Archer", "Cannon", "Magic", "Ice" };
        static readonly Sprite[][] Cache = new Sprite[12][];
        static readonly RectInt[][] Layouts = {
            new[] { new RectInt(828, 129, 515, 168), new RectInt(137, 469, 369, 83), new RectInt(668, 464, 377, 102), new RectInt(1162, 449, 426, 115), new RectInt(1774, 465, 346, 98) }, // ArcherBulletLV1
            new[] { new RectInt(803, 136, 566, 162), new RectInt(40, 454, 478, 102), new RectInt(577, 444, 487, 125), new RectInt(1111, 432, 505, 141), new RectInt(1662, 446, 480, 125) }, // ArcherBulletLV2
            new[] { new RectInt(798, 128, 585, 175), new RectInt(63, 448, 440, 103), new RectInt(575, 439, 482, 128), new RectInt(1108, 446, 491, 120), new RectInt(1649, 453, 495, 103) }, // ArcherBulletLV3
            new[] { new RectInt(974, 80, 230, 229), new RectInt(27, 436, 508, 192), new RectInt(559, 434, 527, 195), new RectInt(1086, 431, 543, 199), new RectInt(1632, 435, 511, 193) }, // CannonBulletLV1
            new[] { new RectInt(962, 75, 254, 242), new RectInt(34, 453, 471, 147), new RectInt(554, 430, 508, 177), new RectInt(1100, 433, 500, 183), new RectInt(1650, 449, 499, 151) }, // CannonBulletLV2
            new[] { new RectInt(921, 59, 328, 297), new RectInt(13, 424, 506, 191), new RectInt(532, 417, 552, 210), new RectInt(1084, 412, 534, 216), new RectInt(1633, 417, 528, 204) }, // CannonBulletLV3
            new[] { new RectInt(846, 121, 473, 220), new RectInt(59, 450, 468, 127), new RectInt(579, 449, 489, 129), new RectInt(1109, 450, 500, 132), new RectInt(1654, 451, 493, 125) }, // MagicBulletLV1
            new[] { new RectInt(820, 87, 527, 256), new RectInt(26, 439, 513, 126), new RectInt(560, 428, 520, 138), new RectInt(1098, 428, 525, 141), new RectInt(1640, 430, 526, 139) }, // MagicBulletLV2
            new[] { new RectInt(796, 75, 564, 280), new RectInt(35, 445, 501, 126), new RectInt(564, 435, 515, 136), new RectInt(1105, 431, 515, 145), new RectInt(1645, 437, 518, 133) }, // MagicBulletLV3
            new[] { new RectInt(811, 125, 520, 187), new RectInt(46, 451, 477, 119), new RectInt(571, 449, 499, 125), new RectInt(1108, 441, 509, 144), new RectInt(1649, 449, 499, 126) }, // IceBulletLV1
            new[] { new RectInt(822, 79, 517, 248), new RectInt(46, 477, 468, 117), new RectInt(582, 469, 468, 141), new RectInt(1109, 464, 478, 150), new RectInt(1647, 461, 498, 151) }, // IceBulletLV2
            new[] { new RectInt(762, 71, 648, 281), new RectInt(30, 449, 508, 135), new RectInt(555, 440, 525, 145), new RectInt(1097, 427, 527, 164), new RectInt(1639, 439, 526, 143) }, // IceBulletLV3
        };

        public static Sprite[] Load(TowerType type, int level) {
            int tier = Mathf.Clamp(level, 1, 3);
            int slot = (int)type * 3 + tier - 1;
            if (Cache[slot] != null) return Cache[slot];
            var asset = Resources.Load<TextAsset>($"LevelArt/Projectiles/{Names[(int)type]}BulletLV{tier}");
            if (!asset) return null;

            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(asset.bytes, true) || texture.width != 2172 || texture.height != 724) {
                Object.Destroy(texture);
                return null;
            }
            texture.wrapMode = TextureWrapMode.Clamp;
            var layout = Layouts[slot];
            var sprites = new Sprite[layout.Length];
            float bodyWidth = (type == TowerType.Cannon ? .24f : .40f) + .035f * (tier - 1);
            float trailWidth = .48f + .09f * (tier - 1);
            int widestTrail = 1;
            for (int i = 1; i < layout.Length; i++) widestTrail = Mathf.Max(widestTrail, layout[i].width);

            for (int i = 0; i < layout.Length; i++) {
                var area = layout[i];
                var rect = new Rect(area.x, texture.height - area.yMax, area.width, area.height);
                var pivot = i == 0 ? new Vector2(.5f, .5f) : new Vector2(.96f, .5f);
                float pixelsPerUnit = i == 0 ? rect.width / bodyWidth : widestTrail / trailWidth;
                sprites[i] = Sprite.Create(texture, rect, pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
            }
            return Cache[slot] = sprites;
        }
    }
}
