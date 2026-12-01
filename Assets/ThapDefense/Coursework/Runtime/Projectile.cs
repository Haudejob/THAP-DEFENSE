using UnityEngine;
namespace ThapDefense.Coursework {
public class Projectile : MonoBehaviour {
    GameManager game;
    EnemyAgent target;
    TowerDefinition definition;
    float damage,slowFactor,slowDuration,lifetime;
    Vector3 lastPosition;
    SpriteRenderer trail;
    Sprite[] flightSprites;
    float flightTime;
    public bool Flying {get;private set;}
    public void Launch(GameManager owner,EnemyAgent enemy,TowerDefinition tower,TowerLevel stats, int towerLevel = 1) {
        game=owner; target=enemy; definition=tower; damage=stats.damage; slowFactor=stats.slowFactor; slowDuration=stats.slowDuration;
        lastPosition=enemy.transform.position; lifetime=6; Flying=true;
        var renderer=GetComponent<SpriteRenderer>(); renderer.sprite=tower.type==TowerType.Archer?DemoArt.Diamond:DemoArt.Disc; renderer.color=tower.color; renderer.sortingOrder=22;
        transform.localScale=tower.type==TowerType.Archer?new Vector3(.3f,.08f,1):Vector3.one*(tower.type==TowerType.Cannon?.19f:.15f);
        if (!owner.UseTowerSheets) return;
        flightSprites = ProjectileSheetArt.Load(tower.type, towerLevel);
        if (flightSprites == null || flightSprites.Length == 0 || !flightSprites[0]) return;

        transform.localScale = Vector3.one;
        renderer.sprite = flightSprites[0];
        renderer.color = Color.white;
        if (flightSprites.Length < 2) return;
        var wake = new GameObject("Flight Trail");
        wake.transform.SetParent(transform, false);
        wake.transform.localPosition = Vector3.left * flightSprites[0].bounds.size.x * .33f;
        trail = wake.AddComponent<SpriteRenderer>();
        trail.sprite = flightSprites[1];
        trail.sortingOrder = renderer.sortingOrder - 1;
        var initialDirection = lastPosition - transform.position;
        transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(initialDirection.y, initialDirection.x) * Mathf.Rad2Deg);
    }
    void Update() {
        if(!Flying || !game) return;
        if(game.Flow.IsTerminal || game.Flow.State==GameState.Menu) {Recycle(); return;}
        if(game.Flow.State==GameState.Paused) return;
        lifetime-=Time.deltaTime; if(lifetime<=0) {Recycle(); return;}
        if(target && target.IsAlive) lastPosition=target.transform.position;
        else if(definition.splashRadius<=0) {Recycle(); return;}
        var direction=lastPosition-transform.position;
        if(direction.sqrMagnitude>0) transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);
        if (trail) {
            flightTime += Time.deltaTime;
            int frame = Mathf.FloorToInt(flightTime / .065f) % (flightSprites.Length - 1);
            trail.sprite = flightSprites[frame + 1];
        }
        transform.position=Vector3.MoveTowards(transform.position,lastPosition,definition.projectileSpeed*Time.deltaTime);
        if((transform.position-lastPosition).sqrMagnitude<=.015f) Impact();
    }
    public void Impact() {
        if(!Flying) return;
        Flying=false;
        if(game && !game.Flow.IsTerminal) {
            if(definition.splashRadius>0) {
                // Reverse iteration remains valid when a killed enemy removes itself from the list.
                for(int i=game.Enemies.Count-1;i>=0;i--) {var enemy=game.Enemies[i]; if(enemy && enemy.IsAlive && (enemy.transform.position-lastPosition).sqrMagnitude<=definition.splashRadius*definition.splashRadius) enemy.ReceiveDamage(damage,definition.damageType,definition.penetration);}
            } else if(target && target.IsAlive) {if(slowFactor<1) target.ApplySlow(slowFactor,slowDuration); target.ReceiveDamage(damage,definition.damageType,definition.penetration);}
            game.Effect(lastPosition,definition.color);
        }
        Recycle();
    }
    void Recycle() {Flying=false; gameObject.SetActive(false); Destroy(gameObject);}
}
}

