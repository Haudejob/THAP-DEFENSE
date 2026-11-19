using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ThapDefense {
public class DefenseGame : MonoBehaviour {
    public Transform[] waypoints;
    public Enemy enemyPrefab;
    public Tower towerPrefab;
    public int gold=180, lives=15, wave, kills, escaped;
    public bool finished, spawning, waiting, paused;
    public bool AutoTest;
    public readonly List<Enemy> enemies=new List<Enemy>();
    public readonly List<BuildPad> pads=new List<BuildPad>();
    public const int TowerCost=60;
    public float PlaySpeed { get; private set; }=1;
    bool waveRequested, hasStarted, settingsOpen, resumeAfterSettings;
    public TowerKind BuildKind {get;private set;}
    DefenseAudio audioFx;
    Texture2D panelTexture, buttonTexture, hoverTexture;
    public static int Cost(TowerKind type)=>type==TowerKind.Frost?75:type==TowerKind.Mortar?100:60;
    public void Sound(Cue cue) {if(audioFx) audioFx.Play(cue);}
    void Awake() {audioFx=gameObject.AddComponent<DefenseAudio>(); CreateBase();}
    public void Begin() {hasStarted=true;}
    public void ChooseTower(TowerKind type) {BuildKind=type;}
    void CreateBase() {
        if(waypoints==null || waypoints.Length==0) return;
        var fortress=new GameObject("Base").transform; fortress.SetParent(transform,false); fortress.position=waypoints[waypoints.Length-1].position+Vector3.left*.2f;
        DemoArt.Part(fortress,"Wall",DemoArt.Square,new Color(.35f,.42f,.48f),Vector2.zero,new Vector2(.55f,1.2f),5);
        for(int y=-1;y<=1;y++) DemoArt.Part(fortress,"Battlement",DemoArt.Square,new Color(.7f,.76f,.8f),new Vector2(-.3f,y*.48f),new Vector2(.25f,.25f),6);
        DemoArt.Part(fortress,"Flag",DemoArt.Square,new Color(.3f,.7f,1),new Vector2(0,.85f),new Vector2(.5f,.3f),7);
    }
    Tower selected;
    GUIStyle heading, text, button;
    IEnumerator Start() {
        Application.runInBackground=true;
        if (waypoints==null || waypoints.Length<2 || !enemyPrefab || !towerPrefab) { Debug.LogError("THAP_DEFENSE: Missing references."); yield break; }
        foreach (var pad in GetComponentsInChildren<BuildPad>()) { pad.game=this; pads.Add(pad); }
        while(!hasStarted && !AutoTest) yield return null;
        for (int number=1; number<=5 && lives>0; number++) {
            waiting=true;
            while (!waveRequested && !AutoTest) yield return null;
            waveRequested=false; waiting=false; wave=number; spawning=true; Sound(Cue.Wave);
            for (int i=0; i<5+wave*2 && lives>0; i++) {
                var enemy=Instantiate(enemyPrefab,waypoints[0].position,Quaternion.identity,transform);
                // A heavy enemy closes each wave; the last wave ends with a boss.
                int kind=i==4+wave*2 ? (wave==5 ? 2 : 1) : 0;
                enemy.Init(this,(35+wave*10)*(kind==2?4:kind==1?2:1),(1.25f+wave*.08f)*(kind==0?1:.65f),kind);
                enemies.Add(enemy);
                yield return new WaitForSeconds(.8f);
            }
            spawning=false;
            while (enemies.Count>0 && lives>0) yield return null;
            if(lives<=0) break;
            gold+=30;
        }
        waiting=false; finished=true; Sound(lives>0?Cue.Win:Cue.Lose);
        Debug.Log($"THAP_DEFENSE_RESULT wave={wave} lives={lives} kills={kills} escaped={escaped}");
    }
    public void RequestWave() { if(waiting && !paused && !finished) waveRequested=true; }
    public void TogglePause() { if(finished) return; paused=!paused; Time.timeScale=paused?0:PlaySpeed; }
    public void ToggleSpeed() { if(finished) return; PlaySpeed=PlaySpeed==1?2:1; if(!paused) Time.timeScale=PlaySpeed; }
    public void Build(BuildPad pad) {
        if(!pad || !pad.transform.IsChildOf(transform) || finished || paused || pad.built || gold<Cost(BuildKind)) return;
        gold-=Cost(BuildKind); pad.built=true;
        var tower=Instantiate(towerPrefab,pad.transform.position,Quaternion.identity,transform);
        tower.game=this; tower.pad=pad; pad.tower=tower; tower.Configure(BuildKind);
        DemoArt.Burst(pad.transform.position,Color.cyan); Sound(Cue.Build);
        pad.GetComponent<SpriteRenderer>().enabled=false;
    }
    public bool Upgrade(Tower tower) {
        if(!tower || tower.game!=this || tower.level>=3 || finished || paused || gold<tower.UpgradeCost) return false;
        gold-=tower.UpgradeCost; tower.LevelUp(); return true;
    }
    public bool Sell(Tower tower) {
        if(!tower || tower.game!=this || !tower.pad || tower.pad.tower!=tower || finished || paused) return false;
        gold+=tower.SellValue; Sound(Cue.Sell);
        tower.pad.tower=null; tower.pad.built=false; tower.pad.GetComponent<SpriteRenderer>().enabled=true;
        if(selected==tower) selected=null;
        tower.game=null; tower.gameObject.SetActive(false); Destroy(tower.gameObject); return true;
    }
    public void Resolve(Enemy enemy,bool killed) {
        if(!enemies.Remove(enemy)) return;
        if(killed) {gold+=15; kills++; DemoArt.Burst(enemy.transform.position,new Color(.95f,.72f,.2f));} else {lives=Mathf.Max(0,lives-1); escaped++; Sound(Cue.HitBase);}
        enemy.gameObject.SetActive(false); Destroy(enemy.gameObject);
    }
    public void Restart() {
        StopAllCoroutines();
        foreach(var enemy in enemies.ToArray()) if(enemy) {enemy.gameObject.SetActive(false); Destroy(enemy.gameObject);}
        enemies.Clear();
        foreach(var tower in GetComponentsInChildren<Tower>()) {tower.gameObject.SetActive(false); Destroy(tower.gameObject);}
        foreach(var pad in GetComponentsInChildren<BuildPad>()) {pad.built=false; pad.tower=null; pad.GetComponent<SpriteRenderer>().enabled=true;}
        pads.Clear(); gold=180; lives=15; wave=kills=escaped=0;
        selected=null; BuildKind=TowerKind.Cannon; hasStarted=true; settingsOpen=false;
        finished=spawning=waiting=paused=waveRequested=false;
        PlaySpeed=1; Time.timeScale=1; StartCoroutine(Start());
    }
    void OnDisable() { Time.timeScale=1; }
    void SetSettings(bool open) {
        settingsOpen=open;
        if(open) {resumeAfterSettings=!paused; if(!paused && hasStarted && !finished) TogglePause();}
        else if(resumeAfterSettings && paused) TogglePause();
    }
    Texture2D Fill(Color color) {var tex=new Texture2D(1,1); tex.SetPixel(0,0,color); tex.Apply(); return tex;}
    void InitStyles() {
        panelTexture=Fill(new Color(.055f,.09f,.14f,.96f));
        buttonTexture=Fill(new Color(.15f,.26f,.35f)); hoverTexture=Fill(new Color(.23f,.4f,.5f));
        heading=new GUIStyle(GUI.skin.label){fontSize=22,fontStyle=FontStyle.Bold}; heading.normal.textColor=new Color(1,.89f,.67f);
        text=new GUIStyle(GUI.skin.label){fontSize=15,wordWrap=true}; text.normal.textColor=new Color(.88f,.93f,.96f);
        button=new GUIStyle(GUI.skin.button){fontSize=15,fontStyle=FontStyle.Bold};
        button.normal.background=buttonTexture; button.hover.background=hoverTexture; button.active.background=hoverTexture;
        button.normal.textColor=button.hover.textColor=button.active.textColor=Color.white;
    }
    void Panel(Rect rect) {GUI.DrawTexture(rect,panelTexture);}
    void OnGUI() {
        float scale=Mathf.Max(.35f,Mathf.Min(Screen.width/1100f,Screen.height/620f));
        float width=Screen.width/scale,height=Screen.height/scale;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        if(heading==null) InitStyles();
        if(!hasStarted && !AutoTest) {
            Panel(new Rect(width/2-280,height/2-205,560,410));
            GUI.Label(new Rect(width/2-245,height/2-180,500,40),"THÁP PHÒNG THỦ",new GUIStyle(heading){fontSize=32});
            GUI.Label(new Rect(width/2-245,height/2-125,490,150),"Bảo vệ căn cứ qua 5 đợt quái!\n\n1. Chọn loại tháp, bấm ô xanh để xây.\n2. Chọn tháp đã xây để nâng cấp hoặc bán.\n3. Bấm BẮT ĐẦU ĐỢT khi đã sẵn sàng.\n\nPháo: bắn nhanh • Băng: làm chậm • Cối: nổ lan.",text);
            GUI.enabled=!settingsOpen;
            if(GUI.Button(new Rect(width/2-245,height/2+55,490,48),"VÀO TRẬN",button)) Begin();
            if(GUI.Button(new Rect(width/2-245,height/2+115,235,42),"ÂM THANH",button)) SetSettings(true);
            if(GUI.Button(new Rect(width/2+10,height/2+115,235,42),"THOÁT",button)) {if(!Application.isEditor) Application.Quit();}
            GUI.enabled=true;
            if(settingsOpen) DrawSettings(width,height);
            return;
        }
        Panel(new Rect(14,14,width-28,117));
        GUI.Label(new Rect(28,23,655,32),$"THÁP PHÒNG THỦ    MÁU {lives}    VÀNG {gold}    ĐỢT {wave}/5",new GUIStyle(heading){fontSize=20});
        GUI.Label(new Rect(28,57,630,25),waiting?$"Chuẩn bị phòng thủ • Đợt kế: {wave+1} • Hạ quái +15 vàng":$"Đã hạ: {kills}   •   Đang tới: {enemies.Count}   •   Giữ vững căn cứ!",text);
        GUI.enabled=!finished && !settingsOpen;
        if(GUI.Button(new Rect(width-438,27,110,35),paused?"TIẾP TỤC":"TẠM DỪNG",button)) TogglePause();
        if(GUI.Button(new Rect(width-318,27,60,35),$"{PlaySpeed:0}x",button)) ToggleSpeed();
        if(GUI.Button(new Rect(width-248,27,105,35),"CHƠI LẠI",button)) Restart();
        GUI.enabled=!settingsOpen;
        if(GUI.Button(new Rect(width-133,27,105,35),"ÂM THANH",button)) SetSettings(true);
        GUI.enabled=!finished && !paused && !settingsOpen;
        TowerChoice(new Rect(28,88,150,30),TowerKind.Cannon,"PHÁO · 60");
        TowerChoice(new Rect(188,88,150,30),TowerKind.Frost,"BĂNG · 75");
        TowerChoice(new Rect(348,88,150,30),TowerKind.Mortar,"CỐI · 100");
        GUI.enabled=true;
        GUI.Label(new Rect(515,91,550,25),BuildKind==TowerKind.Frost?"Làm chậm 45% trong 1,8 giây":BuildKind==TowerKind.Mortar?"Sát thương lan quanh điểm trúng":"Bắn nhanh, sát thương đơn mục tiêu",text);
        var camera=Camera.main;
        if(camera && !finished) foreach(var pad in pads) {
            if(!pad) continue;
            var p=camera.WorldToScreenPoint(pad.transform.position); if(p.z<0) continue;
            GUI.enabled=!paused && !settingsOpen && (pad.built || gold>=Cost(BuildKind));
            float px=p.x/scale,py=(Screen.height-p.y)/scale;
            bool picked=GUI.Button(new Rect(px-32,py+(pad.built?32:-19),64,pad.built?24:38),pad.built?$"Cấp {pad.tower.level}":$"+ {Cost(BuildKind)}",pad.built?new GUIStyle(button){fontSize=12}:button);
            if(pad.built) picked |= GUI.Button(new Rect(px-28,py-28,56,56),GUIContent.none,GUIStyle.none);
            if(picked) {
                if(pad.built) selected=selected==pad.tower?null:pad.tower; else Build(pad);
            }
        }
        GUI.enabled=true;
        if(camera) foreach(var enemy in enemies) {
            if(!enemy) continue;
            var p=camera.WorldToScreenPoint(enemy.transform.position+Vector3.up*(enemy.Kind==2?.65f:.45f));
            var rect=new Rect(p.x/scale-20,(Screen.height-p.y)/scale,40,5);
            GUI.color=new Color(.12f,.16f,.2f); GUI.DrawTexture(rect,Texture2D.whiteTexture);
            GUI.color=enemy.Kind==2?new Color(1,.5f,.1f):new Color(.35f,.95f,.5f);
            rect.width*=enemy.HealthFraction; GUI.DrawTexture(rect,Texture2D.whiteTexture); GUI.color=Color.white;
        }
        foreach(var pad in pads) if(pad && pad.tower) pad.tower.ShowRange(pad.tower==selected && !settingsOpen);
        if(selected && !finished) {
            Panel(new Rect(14,height-154,370,140));
            GUI.Label(new Rect(28,height-145,340,28),$"{selected.DisplayName}  {selected.level}/3",heading);
            GUI.Label(new Rect(28,height-112,340,25),$"Sát thương {selected.damage:0}  •  Tầm {selected.range:0.0}  •  Bán {selected.SellValue}",text);
            GUI.enabled=!paused && !settingsOpen && selected.level<3 && gold>=selected.UpgradeCost;
            if(GUI.Button(new Rect(28,height-74,195,40),selected.level==3?"CẤP TỐI ĐA":$"NÂNG CẤP {selected.UpgradeCost}",button)) Upgrade(selected);
            GUI.enabled=!paused && !settingsOpen;
            if(GUI.Button(new Rect(233,height-74,135,40),"BÁN THÁP",button)) Sell(selected);
            GUI.enabled=true;
        }
        if(waiting && !finished) {
            GUI.enabled=!paused && !settingsOpen;
            if(GUI.Button(new Rect(width/2-125,height-68,250,46),$"BẮT ĐẦU ĐỢT {wave+1}",button)) RequestWave();
            GUI.enabled=true;
        }
        if((paused || finished) && !settingsOpen) {
            float x=width/2-205,y=height/2-85;
            Panel(new Rect(x,y,410,175));
            GUI.Label(new Rect(x+25,y+18,365,32),paused?"TẠM DỪNG":lives>0?"CHIẾN THẮNG!":"CĂN CỨ ĐÃ THẤT THỦ",heading);
            GUI.Label(new Rect(x+25,y+57,365,30),paused?"Sẵn sàng trở lại trận chiến?":$"Hạ {kills} quái • Còn {lives} máu • Đợt {wave}/5",text);
            if(GUI.Button(new Rect(x+75,y+108,260,44),paused?"TIẾP TỤC":"CHƠI LẠI",button)) {if(paused) TogglePause(); else Restart();}
        }
        if(settingsOpen) DrawSettings(width,height);
        GUI.color=Color.white; GUI.enabled=true;
    }
    void TowerChoice(Rect rect,TowerKind type,string label) {
        var old=GUI.backgroundColor; GUI.backgroundColor=BuildKind==type?new Color(.5f,1,.65f):Color.white;
        if(GUI.Button(rect,label,button)) ChooseTower(type); GUI.backgroundColor=old;
    }
    void DrawSettings(float width,float height) {
        float x=width/2-230,y=height/2-100;
        Panel(new Rect(x,y,460,220));
        GUI.Label(new Rect(x+24,y+18,400,35),"ÂM THANH",heading);
        GUI.Label(new Rect(x+24,y+64,400,30),$"Âm lượng hiệu ứng: {audioFx.Volume*100:0}%",text);
        audioFx.SetVolume(GUI.HorizontalSlider(new Rect(x+24,y+110,410,25),audioFx.Volume,0,1));
        if(GUI.Button(new Rect(x+24,y+155,410,42),"ĐÓNG",button)) SetSettings(false);
    }
    void OnDestroy() {if(panelTexture) Destroy(panelTexture); if(buttonTexture) Destroy(buttonTexture); if(hoverTexture) Destroy(hoverTexture);}
}
}


