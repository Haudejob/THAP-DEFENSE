using System.Collections.Generic;
using System.Text;
using UnityEngine;
namespace ThapDefense.Coursework {
public static class SpriteLibrary {
    static readonly Dictionary<string,Sprite> cache=new Dictionary<string,Sprite>();
    static bool loaded;
    static string Normalize(string value) {var text=new StringBuilder(); foreach(char c in value) if(char.IsLetterOrDigit(c)) text.Append(char.ToLowerInvariant(c)); return text.ToString();}
    public static Sprite Find(string key) {
        if(string.IsNullOrEmpty(key)) return null;
        if(!loaded) {loaded=true; foreach(var sprite in Resources.LoadAll<Sprite>("DemoAssets")) {string name=Normalize(sprite.name); if(!cache.ContainsKey(name)) cache[name]=sprite;}}
        if(cache.TryGetValue(Normalize(key),out var found) && found) return found;
        string[] aliases;
        switch(key) {
            case "tower_archer": aliases=new[]{"ArcherTower","TowerArcher"}; break;
            case "tower_cannon": aliases=new[]{"CannonTower","TowerCannon","tower_mortar"}; break;
            case "tower_magic": aliases=new[]{"MagicTower","TowerMagic"}; break;
            case "tower_ice": aliases=new[]{"IceTower","TowerIce","tower_frost"}; break;
            case "enemy_goblin": aliases=new[]{"Goblin","EnemyGoblin"}; break;
            case "enemy_skeleton": aliases=new[]{"Skeleton","EnemySkeleton"}; break;
            case "enemy_orc": aliases=new[]{"Orc","EnemyOrc","enemy_armored"}; break;
            case "enemy_orc_boss": aliases=new[]{"OrcBoss","EnemyOrcBoss","enemy_boss"}; break;
            default: aliases=new[]{key}; break;
        }
        foreach(string alias in aliases) if(cache.TryGetValue(Normalize(alias),out found) && found) return found;
        return null;
    }
    public static void ClearCache() {cache.Clear(); loaded=false;}
    public static SpriteRenderer Part(Transform parent,string name,Sprite sprite,Color color,Vector2 pos,Vector2 size,int order=12) {
        var renderer=DemoArt.Part(parent,name,sprite,color,pos,size,order);
        if(sprite) {float extent=Mathf.Max(sprite.bounds.size.x,sprite.bounds.size.y); if(extent>0) renderer.transform.localScale=new Vector3(size.x/extent,size.y/extent,1);}
        return renderer;
    }
}
}

