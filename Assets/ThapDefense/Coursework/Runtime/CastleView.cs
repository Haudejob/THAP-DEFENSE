using UnityEngine;
namespace ThapDefense.Coursework {
public class CastleView : MonoBehaviour {
    public void Initialize() {
        var sprite=SpriteLibrary.Find("castle");
        if(sprite) {SpriteLibrary.Part(transform,"Castle PNG",sprite,Color.white,Vector2.zero,new Vector2(1.2f,1.7f),5); return;}
        SpriteLibrary.Part(transform,"Wall",DemoArt.Square,new Color(.32f,.4f,.46f),Vector2.zero,new Vector2(.65f,1.3f),5);
        for(int y=-1;y<=1;y++) SpriteLibrary.Part(transform,"Battlement",DemoArt.Square,new Color(.7f,.76f,.8f),new Vector2(-.35f,y*.5f),Vector2.one*.25f,6);
        SpriteLibrary.Part(transform,"Gate",DemoArt.Square,new Color(.18f,.12f,.08f),new Vector2(-.1f,0),new Vector2(.3f,.5f),7);
        SpriteLibrary.Part(transform,"Flag",DemoArt.Square,new Color(.3f,.7f,1),new Vector2(0,.9f),new Vector2(.6f,.28f),7);
    }
}
}
