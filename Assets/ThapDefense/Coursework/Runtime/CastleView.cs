using UnityEngine;
namespace ThapDefense.Coursework {
public class CastleView : MonoBehaviour {
    public bool useLevelArt;

    static Sprite[] castleStates, hitFrames;
    static Sprite fortressGate;
    SpriteRenderer castleRenderer, hitRenderer;
    CastleHealth health;
    int previousHP = -1;
    float hitStarted = float.NegativeInfinity;

    public void Initialize() {
        if (useLevelArt && LoadLevelArt()) {
            health = GetComponentInParent<CastleHealth>();
            LoadFortress();
            castleRenderer = SpriteLibrary.Part(transform, "Castle Gate", fortressGate ? fortressGate : castleStates[0],
                Color.white, Vector2.zero, Vector2.one, 5);
            castleRenderer.transform.localScale = Vector3.one;
            hitRenderer = SpriteLibrary.Part(transform, "Gate Impact", null,
                Color.white, Vector2.zero, Vector2.one, 20);
            return;
        }
        var sprite=SpriteLibrary.Find("castle");
        if(sprite) {SpriteLibrary.Part(transform,"Castle PNG",sprite,Color.white,Vector2.zero,new Vector2(1.2f,1.7f),5); return;}
        SpriteLibrary.Part(transform,"Wall",DemoArt.Square,new Color(.32f,.4f,.46f),Vector2.zero,new Vector2(.65f,1.3f),5);
        for(int y=-1;y<=1;y++) SpriteLibrary.Part(transform,"Battlement",DemoArt.Square,new Color(.7f,.76f,.8f),new Vector2(-.35f,y*.5f),Vector2.one*.25f,6);
        SpriteLibrary.Part(transform,"Gate",DemoArt.Square,new Color(.18f,.12f,.08f),new Vector2(-.1f,0),new Vector2(.3f,.5f),7);
        SpriteLibrary.Part(transform,"Flag",DemoArt.Square,new Color(.3f,.7f,1),new Vector2(0,.9f),new Vector2(.6f,.28f),7);
    }

    static bool LoadLevelArt() {
        if (castleStates != null) return true;
        var asset = Resources.Load<TextAsset>("LevelArt/castle_sheet");
        if (!asset) return false;
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!texture.LoadImage(asset.bytes, true) || texture.width != 2048 || texture.height != 1024) {
            Destroy(texture);
            return false;
        }
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        // Shared pivot matches the doorway threshold in the supplied artwork.
        var threshold = new Vector2(.46f, .30f);
        castleStates = new Sprite[4];
        hitFrames = new Sprite[3];
        for (int i = 0; i < castleStates.Length; i++)
            castleStates[i] = Sprite.Create(texture, new Rect(i * 512, 512, 512, 512),
                threshold, 250, 0, SpriteMeshType.FullRect);
        for (int i = 0; i < hitFrames.Length; i++)
            hitFrames[i] = Sprite.Create(texture, new Rect(i * 512, 0, 512, 512),
                threshold, 250, 0, SpriteMeshType.FullRect);
        return true;
    }

    static void LoadFortress() {
        if (fortressGate) return;
        var asset = Resources.Load<TextAsset>("LevelArt/fortress_gate");
        if (!asset) return;
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!texture.LoadImage(asset.bytes, true)) {
            Destroy(texture);
            return;
        }

        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        // Measure the threshold from the source image's top-left.
        var pivot = new Vector2(420f / 1536f, 1f - 705f / 1024f);
        fortressGate = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
            pivot, 340, 0, SpriteMeshType.FullRect);
    }

    void LateUpdate() {
        if (!castleRenderer || !health || health.MaxHP == 0) return;
        int hp = health.HP;
        if (hp != previousHP) {
            if (previousHP >= 0 && hp < previousHP) hitStarted = Time.unscaledTime;
            if (hp > previousHP) hitStarted = float.NegativeInfinity;
            float ratio = (float)hp / health.MaxHP;
            int state = hp == 0 ? 3 : ratio <= .30f ? 2 : ratio <= .60f ? 1 : 0;
            if (fortressGate) {
                float brightness = Mathf.Lerp(1f, .54f, state / 3f);
                castleRenderer.color = new Color(brightness, brightness, brightness);
            } else {
                castleRenderer.sprite = castleStates[state];
            }
            previousHP = hp;
        }
        float elapsed = Time.unscaledTime - hitStarted;
        hitRenderer.sprite = elapsed < .2f ? hitFrames[Mathf.Min(2, (int)(elapsed / (.2f / 3)))] : null;
    }
}
}
