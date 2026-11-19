using System;
using System.Collections;
using System.IO;
using UnityEngine;
namespace ThapDefense {
// Invoked only by the explicit --td-smoke launch argument.
public class PlayerSmoke : MonoBehaviour {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install() {
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"--td-smoke")<0) return;
        new GameObject("Standalone Validation").AddComponent<PlayerSmoke>();
    }
    IEnumerator Start() {
        var game=FindAnyObjectByType<DefenseGame>();
        if(!game) {Debug.LogError("PLAYER_SMOKE_FAIL missing game"); Application.Quit(1); yield break;}
        game.AutoTest=true;
        yield return null;
        foreach(var pad in game.GetComponentsInChildren<BuildPad>()) game.Build(pad);
        Time.timeScale=15;
        float start=Time.realtimeSinceStartup; bool captured=false;
        while(!game.finished && Time.realtimeSinceStartup-start<100) {
            if(!captured && game.wave>=2 && game.enemies.Count>2) {
                captured=true;
                ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(Application.dataPath),"DemoPreview.png"));
            }
            yield return null;
        }
        bool pass=game.finished && game.wave==5 && game.lives>0 && game.kills+game.escaped==55;
        string result=(pass?"PASS":"FAIL")+$" standalone wave={game.wave} lives={game.lives} kills={game.kills} escaped={game.escaped}";
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(Application.dataPath),"PlayerSmoke.txt"),result);
        Debug.Log("THAP_DEFENSE_PLAYER "+result);
        yield return new WaitForSecondsRealtime(.5f);
        Application.Quit(pass?0:1);
    }
}
}

