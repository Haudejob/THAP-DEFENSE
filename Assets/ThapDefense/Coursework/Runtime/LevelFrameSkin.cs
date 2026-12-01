using UnityEngine;
using UnityEngine.UI;

namespace ThapDefense.Coursework {
    public static class LevelFrameSkin {
        static Sprite large, compact, bar, primary, secondary;

        static bool Load() {
            if (large) return true;
            var source = Resources.Load<TextAsset>("LevelArt/ui_frames");
            if (!source) return false;
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(source.bytes, true) || texture.width != 1254 || texture.height != 1254) {
                Object.Destroy(texture);
                return false;
            }
            texture.wrapMode = TextureWrapMode.Clamp;
            large = Slice(texture, new RectInt(224, 34, 184, 182), 29);
            compact = Slice(texture, new RectInt(431, 30, 184, 194), 30);
            bar = Slice(texture, new RectInt(6, 96, 204, 62), 19);
            primary = Slice(texture, new RectInt(6, 298, 199, 85), 24);
            secondary = Slice(texture, new RectInt(844, 298, 191, 85), 24);
            return true;
        }

        static Sprite Slice(Texture2D texture, RectInt area, float border) {
            var rect = new Rect(area.x, texture.height - area.yMax, area.width, area.height);
            return Sprite.Create(texture, rect, Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect, Vector4.one * border);
        }

        static void Apply(Image image, Sprite sprite) {
            if (!image) return;
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
        }

        public static void Apply(GameUI ui) {
            if (!Load()) return;
            Apply(ui.menu.transform.Find("Menu Card")?.GetComponent<Image>(), large);
            Apply(ui.modalCard.GetComponent<Image>(), compact);
            Apply(ui.hud.transform.Find("Top Bar")?.GetComponent<Image>(), bar);
            Apply(ui.hud.transform.Find("Tower Selector")?.GetComponent<Image>(), bar);
            Apply(ui.inspector.GetComponent<Image>(), compact);
            Apply(ui.bossPanel.GetComponent<Image>(), bar);
            foreach (var button in ui.GetComponentsInChildren<Button>(true)) {
                bool mainAction = button == ui.play || button == ui.resume || button == ui.startWave
                    || button == ui.upgrade || button.name == "Reinforcements";
                StyleButton(button, mainAction ? primary : secondary);
            }
        }

        public static bool StyleTower(Button button, bool selected) {
            if (!Load()) return false;
            StyleButton(button, selected ? primary : secondary);
            return true;
        }

        public static void StyleSite(Button button) {
            if (Load()) StyleButton(button, bar);
        }

        static void StyleButton(Button button, Sprite sprite) {
            Apply(button.targetGraphic as Image, sprite);
            if (button.colors.normalColor == Color.white && button.colors.highlightedColor == new Color(1f, .92f, .77f)) return;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, .92f, .77f);
            colors.pressedColor = new Color(.80f, .70f, .58f);
            colors.disabledColor = new Color(.58f, .56f, .53f, .82f);
            button.colors = colors;
        }
    }
}
