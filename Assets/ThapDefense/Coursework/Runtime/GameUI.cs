using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace ThapDefense.Coursework {
public class GameUI : MonoBehaviour {
    public RectTransform safeRoot,world,modal,modalCard;
    public GameObject hud,menu,inspector,bossPanel;
    public Text title,status,waveInfo,towerInfo,bossText,modalTitle,modalMessage,volumeText;
    public Button play,levels,menuSettings,exit,pause,speed,settings,home,startWave,upgrade,sell,target,resume,retry,modalHome,close,mute;
    public Button[] towerButtons,levelButtons;
    public Text[] hudStats, victoryStats;
    public Text victoryLevel;
    public GameObject victoryResults;
    public bool sceneLevelPicker;
    public Slider volume;
    public GameObject musicSettings;
    public RectTransform audioCard, effectsKnob;
    public Button audioClose;
    public Image bossFill;
    GameManager game;
    Button[] siteButtons;
    readonly List<EnemyBar> bars=new List<EnemyBar>();
    float nextRefresh;
    bool resumeAfterModal;
    string modalMode;
    static string selectedSceneToPlay;
    bool returnToPause;
    struct EnemyBar {public EnemyAgent enemy; public RectTransform root; public Image fill;}
    public void Initialize(GameManager manager) {
        game=manager;
        play.onClick.AddListener(()=>game.Begin(0)); levels.onClick.AddListener(ShowLevels);
        menuSettings.onClick.AddListener(ShowSettings); settings.onClick.AddListener(ShowSettings);
        exit.gameObject.SetActive(!Application.isMobilePlatform && !Application.isEditor);
        exit.onClick.AddListener(Application.Quit);
        home.onClick.AddListener(ConfirmMenu);
        modalHome.onClick.AddListener(() => {
            if (modalMode == "pause") ConfirmMenu();
            else game.ReturnToMenu();
        });
        pause.onClick.AddListener(()=>{game.Flow.Pause(); ShowModal("pause");});
        speed.onClick.AddListener(game.Flow.ToggleSpeed); startWave.onClick.AddListener(()=>game.waves.StartNext());
        upgrade.onClick.AddListener(()=>game.Upgrade(game.SelectedTower)); sell.onClick.AddListener(()=>game.Sell(game.SelectedTower));
        target.onClick.AddListener(()=>{if(game.Flow.CanBuild && game.SelectedTower) game.SelectedTower.CycleTarget();});
        resume.onClick.AddListener(()=>{game.Flow.Resume(); HideModal();});
        retry.onClick.AddListener(game.Restart); close.onClick.AddListener(CloseModal);
        if (audioClose) audioClose.onClick.AddListener(CloseModal);
        mute.onClick.AddListener(() => {
            game.audioManager.ToggleMute();
            RefreshAudioSettings();
        });
        volume.SetValueWithoutNotify(game.audioManager.Volume); volume.onValueChanged.AddListener(game.audioManager.SetVolume);
        for(int i=0;i<towerButtons.Length;i++) {int index=i; towerButtons[i].onClick.AddListener(()=>game.ChooseTower((TowerType)index)); var d=game.database.Tower((TowerType)i); SetText(towerButtons[i],d.displayName+"\n"+d.price+" vàng");}
        for(int i=0;i<levelButtons.Length;i++) {int index=i; levelButtons[i].onClick.AddListener(()=>SelectLevel(index));}
        siteButtons=new Button[game.sites.Length];
        for(int i=0;i<siteButtons.Length;i++) {
            int index=i; var button=UIFactory.Button(world,"Site "+i,new Vector2(.5f,.5f),Vector2.zero,new Vector2(104,88),"+",25); siteButtons[i]=button;
            if (game.UseTowerSheets) LevelFrameSkin.StyleSite(button);
            button.onClick.AddListener(()=>{var site=game.sites[index]; if(site.Occupied) game.Select(site.Tower); else game.Build(site);});
        }
    }
    public void ShowMenu() {menu.SetActive(true); hud.SetActive(false); world.gameObject.SetActive(false); HideModal(); ClearBars();}
    public void ShowGameplay() {menu.SetActive(false); hud.SetActive(true); world.gameObject.SetActive(true); HideModal(); ClearBars(); nextRefresh=0;}
    void ClearBars() {foreach(var bar in bars) if(bar.root) Destroy(bar.root.gameObject); bars.Clear();}
    void SelectLevel(int index) {
        if (!sceneLevelPicker) {
            game.Begin(index);
            return;
        }
        string scene = $"Level_{index + 1:00}";
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == scene) game.Begin(0);
        else {
            selectedSceneToPlay = scene;
            UnityEngine.SceneManagement.SceneManager.LoadScene(scene);
        }
    }
    internal bool ConsumeSelectedScene() {
        if (!sceneLevelPicker || selectedSceneToPlay != game.gameObject.scene.name) return false;
        selectedSceneToPlay = null;
        return true;
    }

    void ConfirmMenu() {
        returnToPause = modalMode == "pause";
        resumeAfterModal = game.Flow.CanBuild;
        if (resumeAfterModal) game.Flow.Pause();
        ShowModal("confirmMenu");
    }

    public void ShowLevels() {resumeAfterModal=false; ShowModal("levels");}
    public void ShowSettings() {resumeAfterModal=game.Flow.CanBuild; if(resumeAfterModal) game.Flow.Pause(); ShowModal("settings");}
    public void CloseModal() {
        if (modalMode == "confirmMenu" && returnToPause) {
            returnToPause = false;
            ShowModal("pause");
            return;
        }
        if (resumeAfterModal) game.Flow.Resume();
        HideModal();
    }
    void HideModal() {modal.gameObject.SetActive(false); modalMode=null; resumeAfterModal=false; returnToPause=false;}
    void ShowModal(string mode) {
        modalMode=mode; modal.gameObject.SetActive(true);
        bool showResults = victoryResults && mode == "end" && game.Flow.State == GameState.Victory;
        if (victoryResults) victoryResults.SetActive(showResults);
        modalMessage.gameObject.SetActive(!showResults);
        if (showResults) {
            victoryLevel.text = game.database.levels[game.LevelIndex].title.Replace('_', ' ');
            victoryStats[0].text = game.Kills.ToString();
            victoryStats[1].text = $"{game.waves.Current}/{game.database.waves.Length}";
            victoryStats[2].text = $"{game.Castle.HP}/{game.Castle.MaxHP}";
        }
        resume.gameObject.SetActive(mode=="pause"); retry.gameObject.SetActive(mode=="pause" || mode=="end"); modalHome.gameObject.SetActive(mode=="pause" || mode=="end" || mode=="confirmMenu");
        close.gameObject.SetActive(mode=="settings" || mode=="levels" || mode=="confirmMenu");
        if (close.gameObject.activeSelf) SetText(close, mode == "confirmMenu" ? "HỦY" : "ĐÓNG"); mute.gameObject.SetActive(mode=="settings"); volume.gameObject.SetActive(mode=="settings"); volumeText.gameObject.SetActive(mode=="settings");
        if (audioCard) {
            modalCard.gameObject.SetActive(mode != "settings");
            audioCard.gameObject.SetActive(mode == "settings");
        }
        if (musicSettings) musicSettings.SetActive(mode == "settings");
        if (mode == "settings") RefreshAudioSettings();
        foreach(var level in levelButtons) level.gameObject.SetActive(mode=="levels");
        modalTitle.text=mode=="confirmMenu"?"VỀ MENU?":mode=="pause"?"TẠM DỪNG":mode=="settings"?"CÀI ĐẶT ÂM THANH":mode=="levels"?"CHỌN MÀN":game.Flow.State==GameState.Victory?"CHIẾN THẮNG!":"LÂU ĐÀI ĐÃ THẤT THỦ";
        modalMessage.text=mode=="confirmMenu"?"Bạn có muốn về menu? Tiến trình trận hiện tại sẽ bị mất.":mode=="pause"?"Trận đấu đã dừng. Sẵn sàng tiếp tục?":mode=="settings"?"Bật/tắt tiếng hoặc chỉnh âm lượng hiệu ứng.":mode=="levels" && sceneLevelPicker?"Chọn chiến trường.":mode=="levels"?"Thảo nguyên: 5 đợt quái.\nThắng màn thường để mở bản thử thách trên cùng bản đồ.":$"Hạ {game.Kills} quái • Đợt {game.waves.Current}/{game.database.waves.Length}\nLâu đài còn {game.Castle.HP}/{game.Castle.MaxHP} máu";
    }
    void RefreshAudioSettings() {
        bool muted = game.audioManager.Muted;
        if (!effectsKnob) {
            SetText(mute, muted ? "HIỆU ỨNG: TẮT" : "HIỆU ỨNG: BẬT");
            volumeText.text = $"Âm lượng hiệu ứng: {game.audioManager.Volume * 100:0}%";
            return;
        }
        SetText(mute, muted ? "TẮT" : "BẬT");
        var label = mute.GetComponentInChildren<Text>();
        float side = muted ? -1 : 1;
        label.rectTransform.anchoredPosition = new Vector2(-side * 22, 0);
        effectsKnob.anchoredPosition = new Vector2(side * 49, 0);
        mute.targetGraphic.color = muted ? new Color(.57f, .50f, .44f) : new Color(.52f, .77f, .36f);
        volumeText.text = $"{game.audioManager.Volume * 100:0}%";
    }

    public void RegisterEnemy(EnemyAgent enemy) {
        var root=UIFactory.Rect(world,"Enemy Health",new Vector2(.5f,.5f),Vector2.zero,new Vector2(enemy.Definition.type==EnemyType.Boss?110:64,8)); UIFactory.Panel(root,new Color(.12f,.14f,.17f),false);
        var fill=UIFactory.Panel(UIFactory.Stretch(root,"Fill"),enemy.Definition.type==EnemyType.Boss?new Color(.9f,.2f,.3f):new Color(.35f,.9f,.4f),false); bars.Add(new EnemyBar{enemy=enemy,root=root,fill=fill});
    }
    void Update() {
        if(!game || !game.Initialized) return;
        if(game.Flow.IsTerminal && modalMode!="end") ShowModal("end");
        if(Time.unscaledTime<nextRefresh) return; nextRefresh=Time.unscaledTime+.1f;
        bool active=game.Flow.CanBuild;
        if (hudStats != null && hudStats.Length == 4) {
            hudStats[0].text = $"MÁU {game.Castle.HP}/{game.Castle.MaxHP}";
            hudStats[1].text = $"VÀNG {game.Economy.Gold}";
            hudStats[2].text = $"ĐỢT {game.waves.Current}/{game.database.waves.Length}";
            hudStats[3].text = $"ĐÃ HẠ {game.Kills}";
        } else if (status) {
            status.text=$"MÁU {game.Castle.HP}/{game.Castle.MaxHP}    •    VÀNG {game.Economy.Gold}    •    ĐỢT {game.waves.Current}/{game.database.waves.Length}    •    ĐÃ HẠ {game.Kills}";
        }
        title.text = game.database.levels[game.LevelIndex].title.Replace('_', ' ');
        SetText(speed,game.Flow.Speed.ToString("0")+"x"); pause.interactable=active; speed.interactable=active;
        bool canStart=game.Flow.State==GameState.Ready && game.waves.Waiting;
        startWave.gameObject.SetActive(canStart); startWave.interactable=canStart;
        SetText(startWave,$"BẮT ĐẦU ĐỢT {game.waves.Current+1}");
        waveInfo.text=game.waves.RestRemaining>0?$"Nghỉ giữa đợt: {game.waves.RestRemaining:0.0}s":canStart?"Xây/nâng cấp rồi bắt đầu đợt kế tiếp":game.waves.Current>0?game.database.waves[game.waves.Current-1].title:"Chọn tháp để xây";
        for(int i=0;i<towerButtons.Length;i++) {towerButtons[i].interactable=active; if (!game.UseTowerSheets || !LevelFrameSkin.StyleTower(towerButtons[i], game.ChosenTower == (TowerType)i)) towerButtons[i].GetComponent<Image>().color=game.ChosenTower==(TowerType)i?new Color(.16f,.43f,.34f):UIFactory.Blue;}
        var selected=game.SelectedTower; inspector.SetActive(selected && !game.Flow.IsTerminal);
        if(selected) {
            var s=selected.Stats;
            towerInfo.text=$"{selected.Definition.displayName} • CẤP {selected.Level}/3\nSát thương {s.damage:0} • Tầm {s.range:0.0}\nTốc độ {1/s.interval:0.0} phát/giây\n{selected.Definition.description}";
            SetText(upgrade,selected.Level==3?"ĐÃ ĐẠT CẤP TỐI ĐA":$"NÂNG CẤP • {selected.UpgradeCost} VÀNG");
            upgrade.interactable=active && selected.Level<3 && game.Economy.Gold>=selected.UpgradeCost;
            SetText(sell,$"BÁN • {selected.SellValue}"); sell.interactable=target.interactable=active;
            SetText(target,selected.Targeting==TargetMode.First?"ĐI ĐẦU":selected.Targeting==TargetMode.Nearest?"GẦN NHẤT":"MẠNH NHẤT");
        }
        bool hasBoss=game.Boss && game.Boss.IsAlive; bossPanel.SetActive(hasBoss);
        if(hasBoss) {bossText.text=$"{game.Boss.Definition.displayName} • {game.Boss.HP:0}/{game.Boss.MaxHP:0}"; SetFill(bossFill,game.Boss.HealthFraction);}
        if (modalMode == "settings") RefreshAudioSettings();
        if(modalMode=="levels" && !sceneLevelPicker) for(int i=0;i<levelButtons.Length;i++) {levelButtons[i].interactable=i==0 || game.ChallengeUnlocked; SetText(levelButtons[i],game.database.levels[i].title+(i>0 && !game.ChallengeUnlocked?"  [KHÓA]":""));}
    }
    void LateUpdate() {
        if(!game || !game.Initialized || !world.gameObject.activeSelf || !Camera.main) return;
        var camera=Camera.main;
        for(int i=0;i<siteButtons.Length;i++) {
            var site=game.sites[i]; var button=siteButtons[i];
            RectTransformUtility.ScreenPointToLocalPointInRectangle(world,camera.WorldToScreenPoint(site.transform.position),null,out var position);
            ((RectTransform)button.transform).anchoredPosition=position+(site.Occupied?new Vector2(0,-64):Vector2.zero);
            ((RectTransform)button.transform).sizeDelta=site.Occupied ? new Vector2(104,42) : game.UseTowerSheets ? new Vector2(112,52) : new Vector2(104,88);
            SetText(button,site.Occupied?$"Cấp {site.Tower.Level}":$"+{game.database.Tower(game.ChosenTower).price}");
            button.interactable=game.Flow.CanBuild && (site.Occupied || game.Economy.Gold>=game.database.Tower(game.ChosenTower).price);
        }
        for(int i=bars.Count-1;i>=0;i--) {
            var bar=bars[i]; if(!bar.enemy || !bar.enemy.IsAlive) {if(bar.root) Destroy(bar.root.gameObject); bars.RemoveAt(i); continue;}
            bool show=bar.enemy.HealthFraction<.999f || bar.enemy.Definition.type==EnemyType.Boss; bar.root.gameObject.SetActive(show);
            if(!show) continue;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(world,camera.WorldToScreenPoint(bar.enemy.transform.position+Vector3.up*(bar.enemy.Definition.size*.7f)),null,out var position);
            bar.root.anchoredPosition=position; SetFill(bar.fill,bar.enemy.HealthFraction);
        }
    }
    static void SetFill(Image image,float value) {var r=image.rectTransform; r.anchorMax=new Vector2(Mathf.Clamp01(value),1); r.offsetMin=r.offsetMax=Vector2.zero;}
    static void SetText(Button button,string value) {var label=button.GetComponentInChildren<Text>(); if(label.text!=value) label.text=value;}
}
}




