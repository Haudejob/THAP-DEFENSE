using UnityEngine;
using UnityEngine.EventSystems;
namespace ThapDefense.Coursework {
public class TowerAgent : MonoBehaviour, IPointerClickHandler {
    public int SiegeHits { get; internal set; }
    public void OnPointerClick(PointerEventData data) {if(Owner) Owner.Select(this);}
    public GameManager Owner {get;private set;}
    public BuildSite Site {get;private set;}
    public TowerDefinition Definition {get;private set;}
    public int Level {get;private set;}=1;
    public TargetMode Targeting {get;private set;}
    public TowerLevel Stats=>Definition.levels[Level-1];
    public int UpgradeCost=>Level<3?Definition.levels[Level].upgradeCost:0;
    public int SellValue=>Mathf.FloorToInt(invested*.75f);
    int invested;
    float cooldown;
    Transform turret,decor;
    TowerSheetVisual sheetVisual;
    LineRenderer ring;
    Material ringMaterial;
    public void Initialize(GameManager game,BuildSite site,TowerDefinition definition) {
        Owner=game; Site=site; Definition=definition; invested=definition.price; Level=1;
        var renderer=GetComponent<SpriteRenderer>(); if(renderer) renderer.enabled=false;
        MakeArt();
        var range=new GameObject("Range"); range.transform.SetParent(transform,false); ring=range.AddComponent<LineRenderer>();
        ringMaterial=new Material(Shader.Find("Sprites/Default")); ring.sharedMaterial=ringMaterial; ring.loop=true; ring.positionCount=64;
        ring.startWidth=ring.endWidth=.025f; ring.startColor=ring.endColor=new Color(.35f,.85f,1,.55f); ring.sortingOrder=2; ring.enabled=false;
    }
    void MakeArt() {
        var root=new GameObject("Tower Art").transform; root.SetParent(transform,false);
        decor=new GameObject("Upgrade Stars").transform; decor.SetParent(root,false);
        turret=new GameObject("Aiming").transform; turret.SetParent(root,false);
        var imported=SpriteLibrary.Find(Definition.spriteKey);
        if (Owner.UseTowerSheets && TowerSheetVisual.TryAttach(Definition.type, root, turret, out sheetVisual)) {
            UpdateDecor();
            return;
        }
        if(imported) SpriteLibrary.Part(turret,"PNG",imported,Color.white,Vector2.zero,Vector2.one*1.1f);
        else {
            SpriteLibrary.Part(root,"Shadow",DemoArt.Disc,new Color(0,0,0,.25f),new Vector2(.06f,-.07f),new Vector2(1.05f,.8f),9);
            SpriteLibrary.Part(root,"Stone",DemoArt.Square,new Color(.31f,.38f,.43f),Vector2.zero,Vector2.one*.85f,11);
            SpriteLibrary.Part(root,"Roof",Definition.type==TowerType.Archer?DemoArt.Diamond:DemoArt.Square,Definition.color,Vector2.zero,Vector2.one*.64f,12);
            if(Definition.type==TowerType.Magic || Definition.type==TowerType.Ice) {
                SpriteLibrary.Part(turret,"Crystal",DemoArt.Diamond,Definition.color,Vector2.zero,new Vector2(.7f,.4f),14);
                SpriteLibrary.Part(turret,"Core",DemoArt.Diamond,Color.white,Vector2.zero,new Vector2(.3f,.14f),15);
            } else {
                SpriteLibrary.Part(turret,"Mount",DemoArt.Disc,new Color(.15f,.2f,.24f),Vector2.zero,Vector2.one*.5f,13);
                SpriteLibrary.Part(turret,"Barrel",DemoArt.Square,Definition.type==TowerType.Archer?new Color(.55f,.32f,.14f):new Color(.2f,.23f,.27f),new Vector2(.25f,0),new Vector2(.65f,Definition.type==TowerType.Archer?.13f:.28f),14);
                if(Definition.type==TowerType.Archer) SpriteLibrary.Part(turret,"Bow",DemoArt.Square,new Color(.85f,.7f,.4f),new Vector2(.35f,0),new Vector2(.08f,.6f),15);
            }
        }
        UpdateDecor();
    }
    void UpdateDecor() {
        for(int i=decor.childCount-1;i>=0;i--) {decor.GetChild(i).gameObject.SetActive(false); Destroy(decor.GetChild(i).gameObject);}
        for(int i=0;i<Level;i++) SpriteLibrary.Part(decor,"Level Star",DemoArt.Diamond,new Color(1,.84f,.25f),new Vector2((i-(Level-1)*.5f)*.18f,-.35f),Vector2.one*.13f,18);
    }
    public void LevelUp() {if(Level>=3) return; invested+=UpgradeCost; Level++; if (sheetVisual) sheetVisual.SetLevel(Level); UpdateDecor(); Owner.Effect(transform.position,Color.yellow);}
    public void CycleTarget() {Targeting=(TargetMode)(((int)Targeting+1)%3);}
    public EnemyAgent AcquireTarget() {
        EnemyAgent best=null; float bestValue=float.NegativeInfinity;
        foreach(var enemy in Owner.Enemies) {
            if(!enemy || !enemy.IsAlive) continue;
            float squared=(enemy.transform.position-transform.position).sqrMagnitude; if(squared>Stats.range*Stats.range) continue;
            float score=Targeting==TargetMode.First?enemy.DistanceTravelled:Targeting==TargetMode.Strongest?enemy.HP:-squared;
            if(score>bestValue) {bestValue=score; best=enemy;}
        }
        return best;
    }
    public Projectile FireAt(EnemyAgent target) {
        if(!Owner || !Owner.Flow.CanBuild || !target || !target.IsAlive) return null;
        var direction=target.transform.position-transform.position;
        turret.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);
        var projectile=Instantiate(Owner.projectilePrefab,transform.position+direction.normalized*.3f,Quaternion.identity,Owner.RuntimeRoot);
        projectile.Launch(Owner,target,Definition,Stats,Level);
        if (sheetVisual) sheetVisual.PlayShot();
        Owner.Sound(Definition.type==TowerType.Cannon?Cue.Blast:Definition.type==TowerType.Ice?Cue.Ice:Cue.Shot);
        return projectile;
    }
    void Update() {
        if(!Owner || !Owner.Flow.CanBuild) return;
        bool selected=Owner.SelectedTower==this; ring.enabled=selected;
        if(selected) for(int i=0;i<64;i++) {float angle=i*Mathf.PI*2/64; ring.SetPosition(i,transform.position+new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0)*Stats.range);}
        cooldown-=Time.deltaTime; if(cooldown>0) return;
        var target=AcquireTarget(); if(target) {FireAt(target); cooldown=Stats.interval;}
    }
    void OnDestroy() {if(ringMaterial) Destroy(ringMaterial);}
}
}






