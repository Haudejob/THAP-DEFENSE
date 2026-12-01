using System;
using UnityEngine;
using UnityEngine.UI;
namespace ThapDefense.Coursework {
public static class UIFactory {
    public static readonly Color Dark=new Color(.045f,.075f,.12f,1),Blue=new Color(.12f,.24f,.34f),Gold=new Color(1,.86f,.5f);
    static Font font;
    public static RectTransform Rect(Transform parent,string name,Vector2 anchor,Vector2 position,Vector2 size) {
        var go=new GameObject(name,typeof(RectTransform)); var r=(RectTransform)go.transform; r.SetParent(parent,false); r.anchorMin=r.anchorMax=anchor; r.pivot=anchor; r.anchoredPosition=position; r.sizeDelta=size; return r;
    }
    public static RectTransform Stretch(Transform parent,string name) {
        var r=Rect(parent,name,new Vector2(.5f,.5f),Vector2.zero,Vector2.zero); r.anchorMin=Vector2.zero; r.anchorMax=Vector2.one; r.offsetMin=r.offsetMax=Vector2.zero; return r;
    }
    public static Image Panel(RectTransform rect,Color color,bool block=true) {var image=rect.gameObject.AddComponent<Image>(); image.color=color; image.raycastTarget=block; return image;}
    public static Text Label(Transform parent,string name,Vector2 anchor,Vector2 pos,Vector2 size,string content,int fontSize=28,TextAnchor align=TextAnchor.MiddleLeft) {
        var r=Rect(parent,name,anchor,pos,size); var text=r.gameObject.AddComponent<Text>();
        if(!font) font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.font=font; text.fontSize=fontSize; text.color=Color.white; text.text=content; text.alignment=align; text.raycastTarget=false; text.supportRichText=false; text.horizontalOverflow=HorizontalWrapMode.Wrap; return text;
    }
    public static Button Button(Transform parent,string name,Vector2 anchor,Vector2 pos,Vector2 size,string content,int fontSize=27) {
        var r=Rect(parent,name,anchor,pos,size); var image=Panel(r,Blue); var button=r.gameObject.AddComponent<Button>(); button.targetGraphic=image;
        var colors=button.colors; colors.highlightedColor=new Color(.7f,.95f,1); colors.pressedColor=new Color(.5f,.8f,.9f); colors.disabledColor=new Color(.5f,.5f,.5f,.7f); button.colors=colors;
        var text=Label(r,"Label",new Vector2(.5f,.5f),Vector2.zero,size-new Vector2(12,8),content,fontSize,TextAnchor.MiddleCenter); text.fontStyle=FontStyle.Bold;
        var navigation=button.navigation; navigation.mode=Navigation.Mode.None; button.navigation=navigation; return button;
    }
    static readonly Color Ivory = new Color(1f, .9f, .7f);
    static readonly Color Bronze = new Color(.72f, .48f, .24f);
    static readonly Color Green = new Color(.32f, .56f, .13f);

    static void BuildAudioSettings(GameUI ui) {
        var center = Vector2.one * .5f;
        var card = Rect(ui.modal, "Audio Settings", center, Vector2.zero, new Vector2(960, 710));
        ui.audioCard = card;
        Panel(card, Color.clear);
        var backing = Stretch(card, "Opaque Wood Backing");
        backing.offsetMin = new Vector2(12, 12);
        backing.offsetMax = new Vector2(-12, -12);
        Panel(backing, new Color(.13f, .077f, .043f), false);
        Panel(Stretch(card, "Wood Frame"), new Color(.16f, .085f, .045f), false);
        var heading = Label(card, "Heading", center, new Vector2(0, 286),
            new Vector2(850, 70), "CÀI ĐẶT ÂM THANH", 49, TextAnchor.MiddleCenter);
        heading.color = Ivory;
        heading.fontStyle = FontStyle.Bold;
        Label(card, "Effects", center, new Vector2(-103, 173),
            new Vector2(500, 55), "Hiệu ứng", 34).color = Ivory;
        ui.mute = Button(card, "Effects Toggle", center, new Vector2(321, 173),
            new Vector2(168, 58), "", 28);
        var toggleLabel = ui.mute.GetComponentInChildren<Text>();
        toggleLabel.rectTransform.sizeDelta = new Vector2(84, 52);
        toggleLabel.color = Ivory;
        var knob = Panel(Rect(ui.mute.transform, "Toggle Knob", center,
            new Vector2(49, 0), new Vector2(31, 31)), Gold, false);
        knob.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        ui.effectsKnob = knob.rectTransform;
        Label(card, "Speaker", center, new Vector2(-380, 173),
            new Vector2(55, 55), "◖))", 30, TextAnchor.MiddleCenter).color = Gold;
        ui.volume = AudioSlider(card, "Âm lượng hiệu ứng", "◖))", 50, out ui.volumeText);
        ui.audioClose = Button(card, "Close Audio Settings", center, new Vector2(0, -268),
            new Vector2(440, 76), "ĐÓNG", 34);
        ui.audioClose.GetComponentInChildren<Text>().color = Ivory;
        card.gameObject.SetActive(false);
    }

    public static Slider AudioSlider(Transform parent, string caption, string symbol, float y, out Text value) {
        var center = Vector2.one * .5f;
        var row = Rect(parent, caption, center, new Vector2(0, y), new Vector2(810, 120));
        Panel(Rect(row, "Divider", center, new Vector2(0, 60), new Vector2(810, 2)), Bronze, false);
        Label(row, "Icon", center, new Vector2(-380, 19), new Vector2(55, 50),
            symbol, 32, TextAnchor.MiddleCenter).color = Gold;
        Label(row, "Label", center, new Vector2(-103, 19), new Vector2(500, 50),
            caption, 34).color = Ivory;
        value = Label(row, "Percent", center, new Vector2(339, 19),
            new Vector2(130, 50), "", 34, TextAnchor.MiddleRight);
        value.color = Ivory;

        var control = Rect(row, "Slider", center, new Vector2(0, -32), new Vector2(750, 54));
        Panel(control, Color.clear);
        var slider = control.gameObject.AddComponent<Slider>();
        Panel(Rect(control, "Track Border", center, Vector2.zero, new Vector2(750, 28)), Bronze, false);
        Panel(Rect(control, "Track", center, Vector2.zero, new Vector2(744, 22)),
            new Color(.075f, .06f, .05f), false);
        var travel = Stretch(control, "Travel");
        travel.offsetMin = new Vector2(14, 0);
        travel.offsetMax = new Vector2(-14, 0);
        var fill = Stretch(travel, "Fill");
        fill.offsetMin = new Vector2(0, 18);
        fill.offsetMax = new Vector2(0, -18);
        Panel(fill, Green, false);
        var handle = Rect(travel, "Handle", center, Vector2.zero, new Vector2(38, 0));
        var diamond = Rect(handle, "Bronze Knob", center, Vector2.zero, new Vector2(28, 28));
        diamond.localRotation = Quaternion.Euler(0, 0, 45);
        Panel(diamond, Bronze, false);
        var face = Rect(diamond, "Gold Face", center, Vector2.zero, new Vector2(20, 20));
        slider.targetGraphic = Panel(face, Gold, false);
        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.navigation = new Navigation { mode = Navigation.Mode.None };
        return slider;
    }

    public static GameUI Build(GameManager game, bool sceneLevelPicker = false, bool singleRowHud = false) {
        var canvasRoot=new GameObject("Coursework UI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster),typeof(GameUI));
        var canvas=canvasRoot.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=50;
        var scaler=canvasRoot.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(1920,1080); scaler.matchWidthOrHeight=.5f;
        var safe=Stretch(canvasRoot.transform,"Safe Area"); safe.gameObject.AddComponent<SafeAreaPanel>();
        var ui=canvasRoot.GetComponent<GameUI>(); ui.safeRoot=safe;
        ui.world=Stretch(safe,"World Overlay");
        var hud=Stretch(safe,"HUD"); ui.hud=hud.gameObject;
        var bar=Rect(hud,"Top Bar",new Vector2(.5f,1),new Vector2(0,-16),new Vector2(1872,128)); bar.anchorMin=new Vector2(0,1); bar.anchorMax=new Vector2(1,1); bar.sizeDelta=new Vector2(-48,128);
        float hudRowY = singleRowHud ? -4 : -63;
        var levelBadge = Rect(bar, "Level Badge", new Vector2(0, 1),
            new Vector2(8, -4), new Vector2(singleRowHud ? 170 : 196, singleRowHud ? 66 : 49));
        Panel(levelBadge, Dark, false);
        ui.title = Label(levelBadge, "Title", Vector2.one * .5f, Vector2.zero,
            new Vector2(166, 38), "", 28, TextAnchor.MiddleCenter);
        ui.title.color = Gold;
        ui.title.fontStyle = FontStyle.Bold;
        ui.title.resizeTextForBestFit = true;
        ui.title.resizeTextMinSize = 16;
        ui.title.resizeTextMaxSize = 28;
        string[] statIcons = { "heart", "gold", "wave", "kills" };
        string[] statLabels = { "MÁU", "VÀNG", "ĐỢT", "ĐÃ HẠ" };
        ui.hudStats = new Text[statIcons.Length];
        for (int i = 0; i < statIcons.Length; i++) {
            var badge = Rect(bar, statLabels[i] + " Badge", new Vector2(0, 1),
                new Vector2((singleRowHud ? 190 : 8) + i * 212, hudRowY), new Vector2(198, 66));
            Panel(badge, Dark, false);
            var sprite = LevelFrameSkin.HudIcon(statIcons[i]);
            var icon = Panel(Rect(badge, "Icon", new Vector2(0, .5f),
                new Vector2(12, 0), new Vector2(42, 42)), Color.white, false);
            icon.sprite = sprite;
            icon.preserveAspect = true;
            icon.enabled = sprite != null;
            ui.hudStats[i] = Label(badge, "Value", new Vector2(0, .5f),
                new Vector2(59, 0), new Vector2(129, 46), "", 21);
            ui.hudStats[i].color = Ivory;
            ui.hudStats[i].fontStyle = FontStyle.Bold;
        }
        ui.pause=Button(bar,"Pause",new Vector2(1,1),new Vector2(-438,hudRowY),new Vector2(184,66),"TẠM DỪNG",23);
        ui.speed=Button(bar,"Speed",new Vector2(1,1),new Vector2(-330,hudRowY),new Vector2(96,66),"1x");
        ui.settings=Button(bar,"Settings",new Vector2(1,1),new Vector2(-152,hudRowY),new Vector2(166,66),"CÀI ĐẶT",25);
        ui.home=Button(bar,"Home",new Vector2(1,1),new Vector2(-6,hudRowY),new Vector2(134,66),"MENU",25);
        var picker=Rect(hud,"Tower Selector",new Vector2(.5f,0),new Vector2(0,22),new Vector2(1000,100));
        ui.towerButtons=new Button[4];
        for(int i=0;i<4;i++) ui.towerButtons[i]=Button(picker,"Tower "+i,new Vector2(0,.5f),new Vector2(10+i*247,0),new Vector2(237,82),"",25);
        ui.startWave=Button(hud,"Start Wave",new Vector2(1,0),new Vector2(-24,142),new Vector2(350,82),"BẮT ĐẦU ĐỢT",26);
        ui.waveInfo=Label(hud,"Wave Hint",new Vector2(.5f,0),new Vector2(0,132),new Vector2(1000,46),"",26,TextAnchor.MiddleCenter);
        var inspector=Rect(hud,"Tower Inspector",new Vector2(0,0),new Vector2(24,148),new Vector2(420,334)); Panel(inspector,Dark); ui.inspector=inspector.gameObject;
        ui.towerInfo=Label(inspector,"Info",new Vector2(0,1),new Vector2(20,-18),new Vector2(380,135),"",26);
        ui.upgrade=Button(inspector,"Upgrade",new Vector2(.5f,0),new Vector2(0,112),new Vector2(380,66),"NÂNG CẤP",25);
        ui.sell=Button(inspector,"Sell",new Vector2(0,0),new Vector2(20,30),new Vector2(170,66),"BÁN",25);
        ui.target=Button(inspector,"Target",new Vector2(1,0),new Vector2(-20,30),new Vector2(200,66),"ƯU TIÊN",20);
        var boss=Rect(hud,"Boss HP",new Vector2(.5f,1),new Vector2(0,-158),new Vector2(660,76)); Panel(boss,Dark,false); ui.bossPanel=boss.gameObject;
        ui.bossText=Label(boss,"Boss Name",new Vector2(.5f,1),new Vector2(0,-2),new Vector2(620,38),"ORC BOSS",25,TextAnchor.MiddleCenter);
        var bossBack=Rect(boss,"Health",new Vector2(.5f,0),new Vector2(0,12),new Vector2(620,20)); Panel(bossBack,new Color(.2f,.1f,.12f),false);
        ui.bossFill=Panel(Stretch(bossBack,"Fill"),new Color(.8f,.16f,.25f),false);
        var menu = Stretch(safe, "Main Menu");
        Panel(menu, new Color(.025f, .055f, .04f));
        ui.menu = menu.gameObject;
        var viewport = Stretch(menu, "Background Viewport");
        viewport.gameObject.AddComponent<RectMask2D>();
        var media = Stretch(viewport, "Castle Background");
        var image = media.gameObject.AddComponent<RawImage>();
        image.raycastTarget = false;
        var crop = media.gameObject.AddComponent<AspectRatioFitter>();
        crop.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        crop.aspectRatio = 16f / 9f;
        menu.gameObject.AddComponent<MenuBackgroundVideo>().Initialize(image);

        var menuCard = Rect(menu, "Menu Card", new Vector2(.28f, .5f),
            Vector2.zero, new Vector2(684, 676));
        Panel(menuCard, new Color(.08f, .05f, .027f, .94f));
        var heading = Label(menuCard, "Game Title", new Vector2(.5f, 1),
            new Vector2(0, -57), new Vector2(620, 100), "THAP DEFENSE", 66, TextAnchor.MiddleCenter);
        heading.color = Gold;
        heading.fontStyle = FontStyle.Bold;
        Label(menuCard, "Subtitle", new Vector2(.5f, 1),
            new Vector2(0, -160), new Vector2(600, 48), "BẢO VỆ LÂU ĐÀI", 28, TextAnchor.MiddleCenter).color = Ivory;
        ui.play = Button(menuCard, "Play", new Vector2(.5f, 1),
            new Vector2(0, -242), new Vector2(510, 82), "CHƠI", 34);
        ui.levels = Button(menuCard, "Levels", new Vector2(.5f, 1),
            new Vector2(0, -338), new Vector2(510, 72), "CHỌN MÀN", 29);
        ui.menuSettings = Button(menuCard, "Settings", new Vector2(.5f, 1),
            new Vector2(0, -424), new Vector2(510, 72), "CÀI ĐẶT", 29);
        ui.exit = Button(menuCard, "Exit", new Vector2(.5f, 1),
            new Vector2(0, -510), new Vector2(510, 72), "THOÁT", 29);
        ui.modal=Stretch(safe,"Modal"); Panel(ui.modal,new Color(0,0,0,.65f));
        var card=Rect(ui.modal,"Card",new Vector2(.5f,.5f),Vector2.zero,new Vector2(920,640)); Panel(card,Dark); ui.modalCard=card;
        ui.modalTitle=Label(card,"Heading",new Vector2(.5f,1),new Vector2(0,-28),new Vector2(840,66),"",44,TextAnchor.MiddleCenter); ui.modalTitle.color=Gold;
        ui.modalMessage=Label(card,"Message",new Vector2(.5f,1),new Vector2(0,-108),new Vector2(800,136),"",29,TextAnchor.MiddleCenter);
        var results = Rect(card, "Victory Results", new Vector2(.5f, 1),
            new Vector2(0, -109), new Vector2(790, 232));
        ui.victoryResults = results.gameObject;
        ui.victoryLevel = Label(results, "Level", new Vector2(.5f, 1), Vector2.zero,
            new Vector2(770, 38), "", 24, TextAnchor.MiddleCenter);
        ui.victoryLevel.color = Ivory;
        string[] resultLabels = { "ĐÃ HẠ", "ĐỢT HOÀN THÀNH", "MÁU THÀNH" };
        string[] resultIcons = { "kills", "wave", "heart" };
        ui.victoryStats = new Text[3];
        for (int i = 0; i < resultLabels.Length; i++) {
            var tile = Rect(results, "Stat " + i, new Vector2(.5f, 1),
                new Vector2((i - 1) * 245, -55), new Vector2(228, 155));
            Panel(tile, Dark, false);
            var icon = Panel(Rect(tile, "Icon", new Vector2(.5f, 1),
                new Vector2(0, -10), new Vector2(42, 42)), Color.white, false);
            icon.sprite = LevelFrameSkin.HudIcon(resultIcons[i]);
            icon.enabled = icon.sprite != null;
            icon.preserveAspect = true;
            ui.victoryStats[i] = Label(tile, "Value", new Vector2(.5f, 1),
                new Vector2(0, -54), new Vector2(194, 48), "", 38, TextAnchor.MiddleCenter);
            ui.victoryStats[i].fontStyle = FontStyle.Bold;
            ui.victoryStats[i].color = Gold;
            Label(tile, "Caption", new Vector2(.5f, 1), new Vector2(0, -108),
                new Vector2(208, 34), resultLabels[i], 20, TextAnchor.MiddleCenter).color = Ivory;
        }
        results.gameObject.SetActive(false);
        ui.resume=Button(card,"Resume",new Vector2(.5f,1),new Vector2(0,-278),new Vector2(720,76),"TIẾP TỤC");
        ui.retry=Button(card,"Retry",new Vector2(.5f,1),new Vector2(0,-366),new Vector2(720,76),"CHƠI LẠI");
        ui.modalHome=Button(card,"Home",new Vector2(.5f,1),new Vector2(0,-454),new Vector2(720,76),"VỀ MENU");
        ui.close=Button(card,"Close",new Vector2(.5f,0),new Vector2(0,30),new Vector2(720,70),"ĐÓNG");
        BuildAudioSettings(ui);
        ui.sceneLevelPicker = sceneLevelPicker;
        ui.levelButtons=new Button[sceneLevelPicker ? 3 : game.database.levels.Length];
        for(int i=0;i<ui.levelButtons.Length;i++) ui.levelButtons[i]=Button(card,"Level "+i,new Vector2(.5f,1),new Vector2(0,-250-i*88),new Vector2(760,82),sceneLevelPicker ? $"Level {i + 1:00}" : game.database.levels[i].title,27);
        ui.modal.gameObject.SetActive(false); hud.gameObject.SetActive(false); ui.world.gameObject.SetActive(false);
        return ui;
    }
}
}



