using System;
using UnityEngine;
namespace ThapDefense.Coursework {
public enum TowerType { Archer, Cannon, Magic, Ice }
public enum EnemyType { Goblin, Skeleton, Orc, Boss }
public enum DamageType { Physical, Magic }
public enum TargetMode { First, Nearest, Strongest }
[Serializable] public class TowerLevel {
    public int upgradeCost;
    public float damage, range, interval;
    public float slowFactor=1,slowDuration;
    public TowerLevel(int cost,float power,float reach,float delay,float slow=1,float duration=0) {upgradeCost=cost; damage=power; range=reach; interval=delay; slowFactor=slow; slowDuration=duration;}
}
[Serializable] public class TowerDefinition {
    public TowerType type;
    public string displayName,description,spriteKey;
    public int price;
    public DamageType damageType;
    [Range(0,1)] public float penetration;
    public float splashRadius,projectileSpeed=9;
    public Color color=Color.white;
    public TowerLevel[] levels;
}
[Serializable] public class EnemyDefinition {
    public EnemyType type;
    public string displayName,spriteKey;
    public float hp,speed,size;
    [Range(0,.9f)] public float armor,magicResistance;
    public int reward,castleDamage;
    public Color color=Color.white;
}
[Serializable] public class SpawnGroup {
    public EnemyType enemy;
    public int count=1;
    public float interval=.8f;
    public SpawnGroup(EnemyType type,int amount,float delay=.8f) {enemy=type; count=amount; interval=delay;}
}
[Serializable] public class WaveDefinition {
    public string title;
    public float healthMultiplier=1,restSeconds=3;
    public int bonusGold=30;
    public SpawnGroup[] groups;
    public int Count {get {int n=0; if(groups!=null) foreach(var g in groups) n+=Mathf.Max(0,g.count); return n;}}
}
[Serializable] public class LevelDefinition {
    public string title,description;
    public int startingGold=180,castleHP=20;
    public float healthMultiplier=1;
}
[CreateAssetMenu(menuName="THAP DEFENSE/Game Database")]
public class GameDatabase : ScriptableObject {
    public TowerDefinition[] towers;
    public EnemyDefinition[] enemies;
    public WaveDefinition[] waves;
    public LevelDefinition[] levels;
    public TowerDefinition Tower(TowerType type)=>Array.Find(towers,x=>x.type==type);
    public EnemyDefinition Enemy(EnemyType type)=>Array.Find(enemies,x=>x.type==type);
    public int EnemyCount {get {int n=0; foreach(var w in waves) n+=w.Count; return n;}}
    public string ValidateData() {
        if(towers==null || towers.Length!=4 || enemies==null || enemies.Length!=4 || waves==null || waves.Length<5 || levels==null || levels.Length==0) return "Thiếu cấu hình tháp/quái/wave/màn.";
        foreach(TowerType type in Enum.GetValues(typeof(TowerType))) {
            var t=Tower(type); if(t==null || t.price<=0 || t.levels==null || t.levels.Length!=3) return "Tháp không đủ ba cấp: "+type;
            for(int i=0;i<3;i++) {var l=t.levels[i]; if(l.damage<=0 || l.range<=0 || l.interval<=0 || (i>0 && (l.upgradeCost<=0 || l.damage<=t.levels[i-1].damage || l.range<=t.levels[i-1].range))) return "Chỉ số tháp không hợp lệ: "+type;}
        }
        foreach(EnemyType type in Enum.GetValues(typeof(EnemyType))) {var e=Enemy(type); if(e==null || e.hp<=0 || e.speed<=0 || e.castleDamage<1 || e.reward<0) return "Quái không hợp lệ: "+type;}
        for(int i=0;i<waves.Length;i++) {var w=waves[i]; if(w.Count==0 || w.healthMultiplier<=0 || w.restSeconds<0 || w.bonusGold<0) return "Wave không hợp lệ"; foreach(var g in w.groups) if(g.count<1 || g.interval<=0) return "Nhóm spawn không hợp lệ";}
        bool boss=false; foreach(var g in waves[waves.Length-1].groups) if(g.enemy==EnemyType.Boss) boss=true;
        if(!boss) return "Wave cuối thiếu Boss";
        foreach(var l in levels) if(l.startingGold<0 || l.castleHP<=0 || l.healthMultiplier<=0) return "Màn không hợp lệ";
        return null;
    }
    public void SetDefaults() {
        towers=new[]{
            new TowerDefinition {type=TowerType.Archer,displayName="THÁP CUNG",description="Bắn nhanh • đơn mục tiêu",spriteKey="tower_archer",price=60,damageType=DamageType.Physical,color=new Color(.55f,.85f,.3f),projectileSpeed=10,levels=new[]{new TowerLevel(0,20,3.1f,.6f),new TowerLevel(70,32,3.5f,.5f),new TowerLevel(110,48,3.9f,.42f)}},
            new TowerDefinition {type=TowerType.Cannon,displayName="THÁP PHÁO",description="Sát thương vùng • nổ lan",spriteKey="tower_cannon",price=100,damageType=DamageType.Physical,color=new Color(1,.58f,.2f),splashRadius=1.05f,projectileSpeed=7,levels=new[]{new TowerLevel(0,36,3.3f,1.4f),new TowerLevel(110,58,3.6f,1.25f),new TowerLevel(170,88,3.9f,1.1f)}},
            new TowerDefinition {type=TowerType.Magic,displayName="THÁP PHÉP",description="Phép • xuyên 60% kháng phép",spriteKey="tower_magic",price=90,damageType=DamageType.Magic,penetration=.6f,color=new Color(.8f,.4f,1),projectileSpeed=8,levels=new[]{new TowerLevel(0,26,3.2f,.95f),new TowerLevel(100,44,3.6f,.83f),new TowerLevel(160,70,4,.7f)}},
            new TowerDefinition {type=TowerType.Ice,displayName="THÁP BĂNG",description="Làm chậm • hỗ trợ phòng thủ",spriteKey="tower_ice",price=75,damageType=DamageType.Magic,penetration=.15f,color=Color.cyan,projectileSpeed=8,levels=new[]{new TowerLevel(0,8,2.9f,1,.55f,1.8f),new TowerLevel(85,13,3.2f,.9f,.5f,2),new TowerLevel(130,20,3.5f,.8f,.45f,2.2f)}}
        };
        enemies=new[]{
            new EnemyDefinition{type=EnemyType.Goblin,displayName="Goblin",spriteKey="enemy_goblin",hp=40,speed=1.85f,reward=10,castleDamage=1,size=.5f,color=new Color(.4f,.75f,.25f)},
            new EnemyDefinition{type=EnemyType.Skeleton,displayName="Skeleton",spriteKey="enemy_skeleton",hp=80,speed=1.3f,reward=14,castleDamage=1,size=.55f,armor=.12f,magicResistance=.05f,color=new Color(.86f,.85f,.72f)},
            new EnemyDefinition{type=EnemyType.Orc,displayName="Orc",spriteKey="enemy_orc",hp=190,speed=.9f,reward=25,castleDamage=2,size=.75f,armor=.4f,magicResistance=.18f,color=new Color(.35f,.56f,.32f)},
            new EnemyDefinition{type=EnemyType.Boss,displayName="ORC BOSS",spriteKey="enemy_orc_boss",hp=1200,speed=.65f,reward=120,castleDamage=6,size=1.05f,armor=.5f,magicResistance=.3f,color=new Color(.58f,.25f,.6f)}
        };
        waves=new[]{
            new WaveDefinition{title="Trinh sát Goblin",bonusGold=30,groups=new[]{new SpawnGroup(EnemyType.Goblin,7,.85f)}},
            new WaveDefinition{title="Đội quân xương",healthMultiplier=1.1f,bonusGold=35,groups=new[]{new SpawnGroup(EnemyType.Goblin,5,.75f),new SpawnGroup(EnemyType.Skeleton,4,.75f)}},
            new WaveDefinition{title="Orc giáp thép",healthMultiplier=1.2f,bonusGold=45,groups=new[]{new SpawnGroup(EnemyType.Skeleton,6),new SpawnGroup(EnemyType.Orc,3,.9f)}},
            new WaveDefinition{title="Đại quân tiến công",healthMultiplier=1.3f,bonusGold=60,groups=new[]{new SpawnGroup(EnemyType.Goblin,8,.7f),new SpawnGroup(EnemyType.Skeleton,5,.7f),new SpawnGroup(EnemyType.Orc,4,.8f)}},
            new WaveDefinition{title="Orc chúa xuất trận",healthMultiplier=1.4f,bonusGold=100,groups=new[]{new SpawnGroup(EnemyType.Skeleton,6,.75f),new SpawnGroup(EnemyType.Orc,6,.85f),new SpawnGroup(EnemyType.Boss,1,1)}}
        };
        levels=new[]{new LevelDefinition{title="Thảo nguyên",description="Bảo vệ lâu đài qua 5 đợt quái.",startingGold=180,castleHP=20},new LevelDefinition{title="Thảo nguyên • Thử thách",description="Cùng bản đồ, quái khỏe hơn 25%. Mở sau khi thắng màn thường.",startingGold=200,castleHP=20,healthMultiplier=1.25f}};
    }
}
}
