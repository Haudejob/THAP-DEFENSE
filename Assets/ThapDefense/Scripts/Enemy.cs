using UnityEngine;
namespace ThapDefense {
public class Enemy : MonoBehaviour {
    DefenseGame game;
    float hp,maxHp,speed,slowUntil,slowFactor=1,hitUntil;
    int next;
    Transform rig;
    SpriteRenderer body;
    Color bodyColor;
    public int Kind {get;private set;}
    public float HealthFraction=>maxHp>0?Mathf.Clamp01(hp/maxHp):0;
    public void Init(DefenseGame owner,float health,float moveSpeed,int kind=0) {
        game=owner; hp=maxHp=health; speed=moveSpeed; next=1; Kind=kind;
        GetComponent<SpriteRenderer>().enabled=false;
        transform.localScale=Vector3.one*(kind==2?.85f:kind==1?.63f:.5f);
        rig=new GameObject("Goblin Visual").transform; rig.SetParent(transform,false);
        var external=Resources.Load<Sprite>("DemoAssets/"+(kind==2?"enemy_boss":kind==1?"enemy_armored":"enemy_goblin"));
        bodyColor=kind==2?new Color(.57f,.22f,.55f):kind==1?new Color(.36f,.43f,.5f):new Color(.3f,.64f,.27f);
        if(external) {body=DemoArt.Part(rig,"Imported Sprite",external,Color.white,Vector2.zero,Vector2.one); bodyColor=Color.white; return;}
        DemoArt.Part(rig,"Shadow",DemoArt.Disc,new Color(0,0,0,.25f),new Vector2(.06f,-.1f),new Vector2(1.1f,.7f),9);
        body=DemoArt.Part(rig,"Armor",kind>0?DemoArt.Diamond:DemoArt.Disc,bodyColor,Vector2.zero,new Vector2(.85f,1));
        var skin=kind==2?new Color(.65f,.35f,.7f):new Color(.52f,.76f,.28f);
        DemoArt.Part(rig,"Head",DemoArt.Disc,skin,new Vector2(0,.22f),new Vector2(.65f,.6f),14);
        for(int side=-1;side<=1;side+=2) {
            DemoArt.Part(rig,"Ear",DemoArt.Diamond,skin,new Vector2(side*.38f,.23f),new Vector2(.38f,.23f),13);
            DemoArt.Part(rig,"Eye",DemoArt.Square,Color.white,new Vector2(side*.13f,.25f),new Vector2(.12f,.1f),15);
            DemoArt.Part(rig,"Pupil",DemoArt.Square,new Color(.1f,.12f,.17f),new Vector2(side*.13f,.23f),new Vector2(.055f,.055f),16);
            if(kind>0) DemoArt.Part(rig,"Shoulder",DemoArt.Diamond,new Color(.7f,.72f,.75f),new Vector2(side*.37f,-.03f),new Vector2(.35f,.35f),14);
            if(kind==2) DemoArt.Part(rig,"Horn",DemoArt.Diamond,new Color(1,.76f,.3f),new Vector2(side*.3f,.5f),new Vector2(.18f,.45f),15);
        }
        DemoArt.Part(rig,"Belt",DemoArt.Square,new Color(.25f,.16f,.1f),new Vector2(0,-.2f),new Vector2(.68f,.13f),15);
    }
    void Update() {
        if(!game || game.finished || game.paused) return;
        Advance(Time.deltaTime);
        if(rig) rig.localPosition=Vector3.up*Mathf.Sin(Time.time*12+transform.position.x)*.035f;
        if(body) body.color=Time.time<hitUntil?Color.white:Time.time<slowUntil?Color.cyan:bodyColor;
    }
    public void Slow(float factor,float duration) {slowFactor=Mathf.Min(slowFactor,Mathf.Clamp(factor,.25f,1)); slowUntil=Mathf.Max(slowUntil,Time.time+duration);}
    public void Advance(float delta) {
        if(!game || hp<=0) return;
        if(Time.time>=slowUntil) slowFactor=1;
        float remaining=speed*slowFactor*Mathf.Max(0,delta);
        while(next<game.waypoints.Length) {
            var target=game.waypoints[next].position;
            float distance=Vector3.Distance(transform.position,target);
            if(distance>remaining) {transform.position=Vector3.MoveTowards(transform.position,target,remaining); return;}
            transform.position=target; remaining-=distance; next++;
        }
        game.Resolve(this,false);
    }
    public void Hit(float damage) {if(hp<=0 || damage<=0) return; hp-=damage; hitUntil=Time.time+.09f; if(hp<=0) game.Resolve(this,true);}
}
}

