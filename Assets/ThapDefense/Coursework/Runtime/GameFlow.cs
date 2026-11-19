using UnityEngine;
namespace ThapDefense.Coursework {
public enum GameState { Menu, Ready, Combat, Paused, Victory, Defeat }
public class GameFlow : MonoBehaviour {
    public GameState State {get;private set;}=GameState.Menu;
    public GameState BeforePause {get;private set;}
    public float Speed {get;private set;}=1;
    public bool CanBuild=>State==GameState.Ready || State==GameState.Combat;
    public bool IsTerminal=>State==GameState.Victory || State==GameState.Defeat;
    public void Set(GameState state) {State=state; Time.timeScale=state==GameState.Paused?0:Speed;}
    public void Pause() {if(!CanBuild) return; BeforePause=State; Set(GameState.Paused);}
    public void Resume() {if(State==GameState.Paused) Set(BeforePause);}
    public void ToggleSpeed() {Speed=Speed==1?2:1; if(State!=GameState.Paused) Time.timeScale=Speed;}
    public void ResetTo(GameState state) {Speed=1; Set(state);}
    void OnDisable() {Time.timeScale=1;}
}
}

