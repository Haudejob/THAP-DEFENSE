using System;
using UnityEngine;
namespace ThapDefense {
public enum Cue { Shot, Ice, Blast, Build, Upgrade, Sell, HitBase, Wave, Win, Lose }
public class DefenseAudio : MonoBehaviour {
    AudioSource source;
    AudioClip[] clips;
    DefenseGame game;
    float nextShot;
    public float Volume {get;private set;}
    void Awake() {
        game=GetComponent<DefenseGame>(); source=gameObject.AddComponent<AudioSource>(); source.spatialBlend=0;
        Volume=Mathf.Clamp01(PlayerPrefs.GetFloat("TD.Volume",.35f)); source.volume=Volume;
        clips=new AudioClip[10];
        for(int i=0;i<clips.Length;i++) clips[i]=Tone((Cue)i);
    }
    public void SetVolume(float value) {Volume=Mathf.Clamp01(value); source.volume=Volume; PlayerPrefs.SetFloat("TD.Volume",Volume);}
    public void Play(Cue cue) {
        if(!source || (game && game.AutoTest)) return;
        if(cue==Cue.Shot || cue==Cue.Ice || cue==Cue.Blast) {if(Time.unscaledTime<nextShot) return; nextShot=Time.unscaledTime+.08f;}
        source.PlayOneShot(clips[(int)cue],cue==Cue.Shot?.25f:.55f);
    }
    static AudioClip Tone(Cue cue) {
        const int rate=22050;
        float duration=cue==Cue.Win || cue==Cue.Lose?.65f:cue==Cue.Blast?.2f:.12f;
        var samples=new float[(int)(duration*rate)]; var random=new System.Random((int)cue+17);
        for(int i=0;i<samples.Length;i++) {
            float t=(float)i/rate, progress=t/duration, frequency=400;
            switch(cue) {
                case Cue.Shot: frequency=Mathf.Lerp(180,65,progress); break;
                case Cue.Ice: frequency=Mathf.Lerp(1100,550,progress); break;
                case Cue.Blast: frequency=75; break;
                case Cue.Build: frequency=440+220*Mathf.Floor(progress*3); break;
                case Cue.Upgrade: frequency=600+400*progress; break;
                case Cue.Sell: frequency=750-350*progress; break;
                case Cue.HitBase: frequency=130; break;
                case Cue.Wave: frequency=330+165*Mathf.Floor(progress*2); break;
                case Cue.Win: frequency=440*Mathf.Pow(2,Mathf.Floor(progress*4)*3/12f); break;
                case Cue.Lose: frequency=330-190*progress; break;
            }
            float noise=cue==Cue.Shot || cue==Cue.Blast?(float)(random.NextDouble()*2-1)*.25f:0;
            samples[i]=(Mathf.Sin(2*Mathf.PI*frequency*t)*.45f+noise)*Mathf.Sin(Mathf.PI*progress)*(1-progress);
        }
        var clip=AudioClip.Create("TD_"+cue,samples.Length,1,rate,false); clip.SetData(samples,0); return clip;
    }
    void OnDestroy() {if(clips!=null) foreach(var clip in clips) if(clip) Destroy(clip); PlayerPrefs.Save();}
}
}
