using System.Collections.Generic;
using UnityEngine;
namespace ThapDefense.Coursework {
public class EnemyAgent : MonoBehaviour {
    struct SlowEffect {public float factor,until;}
    readonly List<SlowEffect> slows=new List<SlowEffect>(3);
    GameManager game;
    int waypoint;
    Vector3[] alternatePath;
    float laneOffset;
    bool resolved;
    float flashUntil;
    Transform visual;
    SpriteRenderer body;
    EnemySheetVisual sheet;
    Color color;
    float castUntil;
    bool siegeBraced;
    public EnemyDefinition Definition {get;private set;}
    public float HP {get;private set;}
    public float MaxHP {get;private set;}
    public float DistanceTravelled {get;private set;}
    public float HealthFraction=>MaxHP>0?HP/MaxHP:0;
    public bool IsAlive=>!resolved && HP>0 && gameObject.activeSelf;
    public float SpeedFactor {get {float factor=1; for(int i=slows.Count-1;i>=0;i--) {if(slows[i].until<=Time.time) slows.RemoveAt(i); else factor=Mathf.Min(factor,slows[i].factor);} return factor;}}
    public void Initialize(GameManager owner,EnemyDefinition definition,float multiplier, float offset=0, Vector3[] path = null) {
        alternatePath = path;
        game=owner; laneOffset=offset; Definition=definition; HP=MaxHP=definition.hp*Mathf.Max(.1f,multiplier); waypoint=1; resolved=false;
        var collider=GetComponent<CircleCollider2D>(); if(collider) collider.radius=definition.size*.5f;
        if (owner.UseTowerSheets) sheet = EnemySheetVisual.Create(transform, definition, owner.UseAshstormDragon && definition.type == EnemyType.Boss, owner.UseMordrak && definition.type == EnemyType.Boss);
        if (sheet) { var original = GetComponent<SpriteRenderer>(); if (original) original.enabled = false; }
        else BuildVisual();
    }
    void BuildVisual() {
        var original=GetComponent<SpriteRenderer>(); if(original) original.enabled=false;
        visual=new GameObject("Enemy Art").transform; visual.SetParent(transform,false); visual.localScale=Vector3.one*Definition.size;
        var sprite=SpriteLibrary.Find(Definition.spriteKey); color=Definition.color;
        if(sprite) {body=SpriteLibrary.Part(visual,"PNG",sprite,Color.white,Vector2.zero,Vector2.one); color=Color.white; return;}
        bool skeleton=Definition.type==EnemyType.Skeleton,boss=Definition.type==EnemyType.Boss,armored=Definition.type>=EnemyType.Orc;
        SpriteLibrary.Part(visual,"Shadow",DemoArt.Disc,new Color(0,0,0,.25f),new Vector2(.05f,-.08f),new Vector2(1.1f,.7f),9);
        body=SpriteLibrary.Part(visual,"Body",armored?DemoArt.Diamond:DemoArt.Disc,color,Vector2.zero,new Vector2(.85f,1));
        SpriteLibrary.Part(visual,"Head",DemoArt.Disc,color,new Vector2(0,.22f),Vector2.one*.65f,14);
        for(int side=-1;side<=1;side+=2) {
            SpriteLibrary.Part(visual,"Eyes",DemoArt.Square,skeleton?new Color(.18f,.18f,.2f):Color.white,new Vector2(side*.13f,.25f),new Vector2(.13f,.1f),15);
            if(!skeleton) SpriteLibrary.Part(visual,"Ears",DemoArt.Diamond,color,new Vector2(side*.38f,.23f),new Vector2(.35f,.22f),13);
            if(armored) SpriteLibrary.Part(visual,"Plate",DemoArt.Diamond,new Color(.65f,.67f,.72f),new Vector2(side*.37f,-.02f),Vector2.one*.34f,14);
            if(boss) SpriteLibrary.Part(visual,"Horns",DemoArt.Diamond,new Color(1,.76f,.25f),new Vector2(side*.3f,.5f),new Vector2(.2f,.45f),15);
            if(skeleton) SpriteLibrary.Part(visual,"Bones",DemoArt.Square,new Color(.95f,.94f,.8f),new Vector2(side*.34f,-.12f),new Vector2(.14f,.6f),14);
        }
        if(skeleton) for(int i=0;i<3;i++) SpriteLibrary.Part(visual,"Rib",DemoArt.Square,new Color(.3f,.3f,.3f),new Vector2(0,-i*.12f),new Vector2(.35f,.04f),15);
    }
    void Update() {
        if(!game || !game.Flow.CanBuild || resolved) return;
        if (!siegeBraced && Time.time >= castUntil && game.EnemyBlocker?.Invoke(this) != true) {
            var previous = transform.position;
            Advance(Time.deltaTime);
            if (sheet && IsAlive) sheet.Move(transform.position.x - previous.x, SpeedFactor, Time.deltaTime);
        }
        if(visual) visual.localPosition=Vector3.up*Mathf.Sin(Time.time*10+DistanceTravelled)*.025f;
        if(body) body.color=Time.time<flashUntil?Color.white:SpeedFactor<1?Color.cyan:color;
    }
    public void SetSiegeFrame(int frame) {
        siegeBraced = frame >= 0;
        if (sheet) sheet.SiegeFrame(frame);
    }

    public void CastAshstorm() {
        castUntil = Time.time + 1.2f;
        if (sheet) sheet.CastAshstorm();
    }

    public void PlayAttack(float targetX) { if (sheet) sheet.Attack(targetX); }
    public void Advance(float seconds) {
        if(!IsAlive || !game || siegeBraced) return;
        float left=Definition.speed*SpeedFactor*Mathf.Max(0,seconds);
        int pathLength = alternatePath?.Length ?? game.waypoints.Length;
        while (waypoint < pathLength) {
            var target = alternatePath == null ? game.LanePoint(waypoint, laneOffset) : alternatePath[waypoint];
            float distance = Vector3.Distance(transform.position, target);
            float step=Mathf.Min(left,distance); transform.position=Vector3.MoveTowards(transform.position,target,step); DistanceTravelled+=step;
            if(distance>left) return;
            left-=distance; waypoint++;
        }
        resolved=true; game.Resolve(this,false);
    }
    public float ReceiveDamage(float power,DamageType type,float penetration=0) {
        if(!IsAlive || power<=0 || !game || game.Flow.IsTerminal) return 0;
        float resistance=type==DamageType.Magic?Definition.magicResistance:Definition.armor;
        float dealt=Mathf.Max(0,power)*(1-Mathf.Clamp(resistance,0,.9f)*(1-Mathf.Clamp01(penetration)));
        HP=Mathf.Max(0,HP-dealt); flashUntil=Time.time+.08f;
        if(HP<=0) {resolved=true; if (sheet) sheet.Die(game.RuntimeRoot); game.Resolve(this,true); }
        else if (sheet) sheet.Hit();
        return dealt;
    }
    public void ApplySlow(float factor,float seconds) {
        if(!IsAlive || seconds<=0 || factor>=1) return;
        factor=Mathf.Clamp(factor,.25f,1);
        for(int i=0;i<slows.Count;i++) if(Mathf.Approximately(slows[i].factor,factor)) {slows[i]=new SlowEffect{factor=factor,until=Time.time+seconds}; return;}
        if(slows.Count>=4) slows.RemoveAt(0);
        slows.Add(new SlowEffect{factor=factor,until=Time.time+seconds});
    }
}
}


