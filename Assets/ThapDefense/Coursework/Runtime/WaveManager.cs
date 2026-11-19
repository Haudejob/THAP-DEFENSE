using System.Collections;
using UnityEngine;
namespace ThapDefense.Coursework {
public class WaveManager : MonoBehaviour {
    GameManager game;
    Coroutine running;
    public int FormationSize { get; set; } = 1;
    public int Current {get;private set;}
    public bool Spawning {get;private set;}
    public bool Waiting {get;private set;}
    public float RestRemaining {get;private set;}
    public void Initialize(GameManager manager) {game=manager;}
    public void ResetWaves() {StopWaves(); Current=0; Waiting=true; RestRemaining=0;}
    public bool StartNext() {
        if(!game || game.Flow.State!=GameState.Ready || !Waiting || RestRemaining>0 || Current>=game.database.waves.Length) return false;
        Waiting=false; Current++; game.Flow.Set(GameState.Combat); running=StartCoroutine(RunWave(game.database.waves[Current-1])); return true;
    }
    IEnumerator RunWave(WaveDefinition definition) {
        Spawning=true; game.Sound(Cue.Wave);
        foreach(var group in definition.groups) for(int i=0;i<group.count;) {
            if(game.Flow.IsTerminal) yield break;
            int batch = Mathf.Min(Mathf.Max(1, FormationSize), group.count - i);
            for (int slot = 0; slot < batch; slot++) {
                float offset = (slot - (batch - 1) * .5f) * .34f;
                game.Spawn(group.enemy, definition.healthMultiplier * game.database.levels[game.LevelIndex].healthMultiplier, offset);
            }
            i += batch;
            yield return new WaitForSeconds(group.interval * batch);
        }
        Spawning=false;
        while(game.Enemies.Count>0 && !game.Flow.IsTerminal) yield return null;
        if(game.Flow.IsTerminal) yield break;
        game.Economy.Reward(definition.bonusGold);
        if(Current==game.database.waves.Length) {running=null; game.End(true); yield break;}
        RestRemaining=definition.restSeconds;
        while(RestRemaining>0) {RestRemaining=Mathf.Max(0,RestRemaining-Time.deltaTime); yield return null;}
        game.Flow.Set(GameState.Ready); Waiting=true; running=null;
    }
    public void StopWaves() {if(running!=null) StopCoroutine(running); running=null; Spawning=Waiting=false; RestRemaining=0;}
}
}


