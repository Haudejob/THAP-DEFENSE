using UnityEngine;
namespace ThapDefense {
public class Tower : MonoBehaviour {
    public DefenseGame game;
    public BuildPad pad;
    public float range=3.2f,damage=24,interval=.65f;
    public int level=1;
    public TowerKind kind;
    public int UpgradeCost=>level*(kind==TowerKind.Frost?95:kind==TowerKind.Mortar?120:80);
    public int SellValue=>Mathf.FloorToInt(invested*.75f);
    public string DisplayName=>kind==TowerKind.Frost?"THÁP BĂNG":kind==TowerKind.Mortar?"THÁP CỐI":"THÁP PHÁO";
    int invested=DefenseGame.TowerCost;
    float cooldown,flash;
    LineRenderer beam,rangeRing;
    Material lineMaterial;
    Transform turret;
    SpriteRenderer stone;
    void Awake() {
        GetComponent<SpriteRenderer>().enabled=false;
        lineMaterial=new Material(Shader.Find("Sprites/Default"));
        beam=gameObject.AddComponent<LineRenderer>(); beam.positionCount=2;
        beam.startWidth=.055f; beam.endWidth=.025f; beam.sharedMaterial=lineMaterial;
        beam.startColor=Color.yellow; beam.endColor=Color.white; beam.sortingOrder=20; beam.enabled=false;
        var ring=new GameObject("Range"); ring.transform.SetParent(transform,false);
        rangeRing=ring.AddComponent<LineRenderer>(); rangeRing.sharedMaterial=lineMaterial;
        rangeRing.startWidth=rangeRing.endWidth=.025f; rangeRing.loop=true; rangeRing.positionCount=64;
        rangeRing.startColor=rangeRing.endColor=new Color(.3f,.85f,1,.5f); rangeRing.sortingOrder=1; rangeRing.enabled=false;
    }
    public void Configure(TowerKind type) {
        kind=type; invested=DefenseGame.Cost(type);
        range=kind==TowerKind.Frost?2.8f:kind==TowerKind.Mortar?3.6f:3.2f;
        damage=kind==TowerKind.Frost?9:kind==TowerKind.Mortar?35:24;
        interval=kind==TowerKind.Frost?.95f:kind==TowerKind.Mortar?1.6f:.65f;
        var root=new GameObject("Tower Visual").transform; root.SetParent(transform,false);
        turret=new GameObject("Turret").transform; turret.SetParent(root,false);
        var external=Resources.Load<Sprite>("DemoAssets/"+(kind==TowerKind.Frost?"tower_frost":kind==TowerKind.Mortar?"tower_mortar":"tower_cannon"));
        if(external) {stone=DemoArt.Part(turret,"Imported Sprite",external,Color.white,Vector2.zero,Vector2.one*1.35f); return;}
        DemoArt.Part(root,"Shadow",DemoArt.Disc,new Color(0,0,0,.25f),new Vector2(.08f,-.09f),new Vector2(1.25f,.95f),9);
        stone=DemoArt.Part(root,"Stone Base",DemoArt.Square,new Color(.26f,.32f,.39f),Vector2.zero,Vector2.one);
        DemoArt.Part(root,"Inner Base",DemoArt.Square,new Color(.48f,.55f,.6f),Vector2.zero,Vector2.one*.8f,13);
        Color accent=kind==TowerKind.Frost?new Color(.25f,.82f,.98f):kind==TowerKind.Mortar?new Color(.95f,.56f,.15f):new Color(.93f,.73f,.3f);
        for(int x=-1;x<=1;x+=2) for(int y=-1;y<=1;y+=2) DemoArt.Part(root,"Battlement",DemoArt.Square,accent,new Vector2(x*.4f,y*.4f),Vector2.one*.24f,14);
        DemoArt.Part(turret,"Mount",DemoArt.Disc,new Color(.13f,.19f,.24f),Vector2.zero,Vector2.one*.7f,14);
        if(kind==TowerKind.Frost) {
            DemoArt.Part(turret,"Crystal",DemoArt.Diamond,accent,Vector2.zero,new Vector2(.78f,.45f),15);
            DemoArt.Part(turret,"Core",DemoArt.Diamond,Color.white,new Vector2(.07f,0),new Vector2(.38f,.18f),16);
        } else {
            DemoArt.Part(turret,"Barrel",DemoArt.Square,new Color(.19f,.23f,.28f),new Vector2(.35f,0),new Vector2(.8f,kind==TowerKind.Mortar?.37f:.24f),15);
            DemoArt.Part(turret,"Muzzle",DemoArt.Square,accent,new Vector2(.66f,0),new Vector2(.15f,.4f),16);
        }
    }
    public void LevelUp() {
        if(level>=3) return;
        invested+=UpgradeCost; level++; damage+=kind==TowerKind.Frost?6:kind==TowerKind.Mortar?24:18; range+=.35f; interval*=.88f;
        if(stone) stone.color=level==3?new Color(.83f,.66f,.35f):new Color(.5f,.66f,.72f);
        DemoArt.Burst(transform.position,Color.yellow); game?.Sound(Cue.Upgrade);
    }
    public void ShowRange(bool visible) {
        if(!rangeRing) return; rangeRing.enabled=visible;
        if(!visible) return;
        for(int i=0;i<64;i++) {float a=i*Mathf.PI*2/64; rangeRing.SetPosition(i,transform.position+new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*range);}
    }
    void Update() {
        if(!game || game.finished || game.paused) {beam.enabled=false; return;}
        flash-=Time.deltaTime; beam.enabled=flash>0;
        cooldown-=Time.deltaTime; if(cooldown>0) return;
        Enemy target=null; float best=range*range;
        foreach(var enemy in game.enemies) {
            if(!enemy || !enemy.gameObject.activeSelf) continue;
            float d=(enemy.transform.position-transform.position).sqrMagnitude;
            if(d<=best) {best=d; target=enemy;}
        }
        if(!target) return;
        FireAt(target);
    }
    public void FireAt(Enemy target) {
        if(!target || !game || game.finished || game.paused) return;
        Vector3 impact=target.transform.position, direction=impact-transform.position;
        if(turret) turret.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);
        Color shot=kind==TowerKind.Frost?Color.cyan:kind==TowerKind.Mortar?new Color(1,.5f,.1f):Color.yellow;
        beam.startColor=beam.endColor=shot;
        beam.SetPosition(0,transform.position); beam.SetPosition(1,impact);
        flash=.1f; beam.enabled=true; cooldown=interval;
        if(kind==TowerKind.Mortar) {
            foreach(var enemy in game.enemies.ToArray()) if(enemy && (enemy.transform.position-impact).sqrMagnitude<=1) enemy.Hit(damage);
            DemoArt.Burst(impact,shot,10); game.Sound(Cue.Blast);
        } else {if(kind==TowerKind.Frost) target.Slow(.55f,1.8f); target.Hit(damage); DemoArt.Burst(impact,shot,3); game.Sound(kind==TowerKind.Frost?Cue.Ice:Cue.Shot);}
    }
    void OnDestroy() {if(lineMaterial) Destroy(lineMaterial);}
    void OnDrawGizmosSelected() {Gizmos.color=Color.cyan; Gizmos.DrawWireSphere(transform.position,range);}
}
}

