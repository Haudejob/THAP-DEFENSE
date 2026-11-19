using System;
using UnityEngine;
namespace ThapDefense {
public enum TowerKind { Cannon, Frost, Mortar }
public static class DemoArt {
    static Sprite disc, square, diamond;
    public static Sprite Disc=>disc?disc:disc=Make((x,y)=>x*x+y*y<=1);
    public static Sprite Square=>square?square:square=Make((x,y)=>true);
    public static Sprite Diamond=>diamond?diamond:diamond=Make((x,y)=>Mathf.Abs(x)+Mathf.Abs(y)<=1);
    static Sprite Make(Func<float,float,bool> inside) {
        var tex=new Texture2D(32,32,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,name="Prototype Shape"};
        for(int y=0;y<32;y++) for(int x=0;x<32;x++) tex.SetPixel(x,y,inside((x-15.5f)/16,(y-15.5f)/16)?Color.white:Color.clear);
        tex.Apply(); return Sprite.Create(tex,new Rect(0,0,32,32),new Vector2(.5f,.5f),32);
    }
    public static SpriteRenderer Part(Transform parent,string name,Sprite sprite,Color color,Vector2 position,Vector2 size,int order=12) {
        var obj=new GameObject(name); obj.transform.SetParent(parent,false); obj.transform.localPosition=position; obj.transform.localScale=new Vector3(size.x,size.y,1);
        var renderer=obj.AddComponent<SpriteRenderer>(); renderer.sprite=sprite; renderer.color=color; renderer.sortingOrder=order; return renderer;
    }
    public static void Burst(Vector3 position,Color color,int count=6) {
        for(int i=0;i<count;i++) {
            var part=Part(null,"Impact",Diamond,color,position,Vector2.one*.1f,25);
            var effect=part.gameObject.AddComponent<DemoParticle>();
            float a=i*Mathf.PI*2/count; effect.velocity=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*1.5f;
        }
    }
}
public class DemoParticle : MonoBehaviour {
    public Vector3 velocity;
    float life=.38f;
    void Update() {
        if(Time.timeScale<=0) return;
        life-=Time.deltaTime; transform.position+=velocity*Time.deltaTime;
        var renderer=GetComponent<SpriteRenderer>(); var color=renderer.color; color.a=Mathf.Clamp01(life/.38f); renderer.color=color;
        if(life<=0) Destroy(gameObject);
    }
}
}
