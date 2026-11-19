using UnityEngine;
namespace ThapDefense.Coursework {
public class AudioManager : MonoBehaviour {
    DefenseAudio effects;
    GameManager game;
    public bool Muted {get;private set;}
    public float Volume=>effects?effects.Volume:.35f;
    public void Initialize(GameManager owner) {game=owner; effects=GetComponent<DefenseAudio>(); if(!effects) effects=gameObject.AddComponent<DefenseAudio>(); Muted=PlayerPrefs.GetInt("THAP.Muted",0)==1;}
    public void SetVolume(float value) {if(effects) effects.SetVolume(value);}
    public void ToggleMute() {Muted=!Muted; PlayerPrefs.SetInt("THAP.Muted",Muted?1:0); PlayerPrefs.Save();}
    public void Play(Cue cue) {if(!Muted && effects && (!game || !game.TestMode)) effects.Play(cue);}
}
}
