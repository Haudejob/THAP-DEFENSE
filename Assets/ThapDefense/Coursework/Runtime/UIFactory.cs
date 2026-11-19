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
    public static GameUI Build(GameManager game) {
        var canvasRoot=new GameObject("Coursework UI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster),typeof(GameUI));
        var canvas=canvasRoot.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=50;
        var scaler=canvasRoot.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(1920,1080); scaler.matchWidthOrHeight=.5f;
        var safe=Stretch(canvasRoot.transform,"Safe Area"); safe.gameObject.AddComponent<SafeAreaPanel>();
        var ui=canvasRoot.GetComponent<GameUI>(); ui.safeRoot=safe;
        ui.world=Stretch(safe,"World Overlay");
        var hud=Stretch(safe,"HUD"); ui.hud=hud.gameObject;
        var bar=Rect(hud,"Top Bar",new Vector2(.5f,1),new Vector2(0,-16),new Vector2(1872,128)); bar.anchorMin=new Vector2(0,1); bar.anchorMax=new Vector2(1,1); bar.sizeDelta=new Vector2(-48,128); Panel(bar,Dark,false);
        ui.title=Label(bar,"Title",new Vector2(0,1),new Vector2(24,-14),new Vector2(1120,42),"THAP DEFENSE",32); ui.title.color=Gold; ui.title.fontStyle=FontStyle.Bold;
        ui.status=Label(bar,"Stats",new Vector2(0,1),new Vector2(24,-68),new Vector2(1120,42),"",29);
        ui.pause=Button(bar,"Pause",new Vector2(1,1),new Vector2(-510,-22),new Vector2(150,76),"TẠM DỪNG",23);
        ui.speed=Button(bar,"Speed",new Vector2(1,1),new Vector2(-410,-22),new Vector2(90,76),"1x");
        ui.settings=Button(bar,"Settings",new Vector2(1,1),new Vector2(-210,-22),new Vector2(190,76),"CÀI ĐẶT",25);
        ui.home=Button(bar,"Home",new Vector2(1,1),new Vector2(-20,-22),new Vector2(180,76),"MENU",25);
        var picker=Rect(hud,"Tower Selector",new Vector2(.5f,0),new Vector2(0,22),new Vector2(1000,100)); Panel(picker,Dark,false);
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
        var menu=Stretch(safe,"Main Menu"); Panel(menu,new Color(.025f,.055f,.09f,.86f)); ui.menu=menu.gameObject;
        var menuCard=Rect(menu,"Menu Card",new Vector2(.5f,.5f),Vector2.zero,new Vector2(920,820)); Panel(menuCard,Dark);
        Label(menuCard,"Game Title",new Vector2(.5f,1),new Vector2(0,-36),new Vector2(840,90),"THAP DEFENSE",60,TextAnchor.MiddleCenter).color=Gold;
        Label(menuCard,"Instructions",new Vector2(.5f,1),new Vector2(0,-148),new Vector2(800,180),"BẢO VỆ LÂU ĐÀI\nChọn loại tháp rồi chạm ô xanh để xây.\nChạm tháp để nâng cấp hoặc bán.\nBắt đầu từng đợt khi đã sẵn sàng.",31,TextAnchor.MiddleCenter);
        ui.play=Button(menuCard,"Play",new Vector2(.5f,1),new Vector2(0,-352),new Vector2(720,84),"CHƠI");
        ui.levels=Button(menuCard,"Levels",new Vector2(.5f,1),new Vector2(0,-450),new Vector2(720,84),"CHỌN MÀN");
        ui.menuSettings=Button(menuCard,"Settings",new Vector2(.5f,1),new Vector2(0,-548),new Vector2(720,84),"CÀI ĐẶT");
        ui.exit=Button(menuCard,"Exit",new Vector2(.5f,1),new Vector2(0,-646),new Vector2(720,84),"THOÁT");
        ui.modal=Stretch(safe,"Modal"); Panel(ui.modal,new Color(0,0,0,.65f));
        var card=Rect(ui.modal,"Card",new Vector2(.5f,.5f),Vector2.zero,new Vector2(920,640)); Panel(card,Dark); ui.modalCard=card;
        ui.modalTitle=Label(card,"Heading",new Vector2(.5f,1),new Vector2(0,-28),new Vector2(840,66),"",44,TextAnchor.MiddleCenter); ui.modalTitle.color=Gold;
        ui.modalMessage=Label(card,"Message",new Vector2(.5f,1),new Vector2(0,-108),new Vector2(800,136),"",29,TextAnchor.MiddleCenter);
        ui.resume=Button(card,"Resume",new Vector2(.5f,1),new Vector2(0,-278),new Vector2(720,76),"TIẾP TỤC");
        ui.retry=Button(card,"Retry",new Vector2(.5f,1),new Vector2(0,-366),new Vector2(720,76),"CHƠI LẠI");
        ui.modalHome=Button(card,"Home",new Vector2(.5f,1),new Vector2(0,-454),new Vector2(720,76),"VỀ MENU");
        ui.close=Button(card,"Close",new Vector2(.5f,0),new Vector2(0,30),new Vector2(720,70),"ĐÓNG");
        ui.mute=Button(card,"Mute",new Vector2(.5f,1),new Vector2(0,-260),new Vector2(720,70),"ÂM THANH");
        var sliderRect=Rect(card,"Volume",new Vector2(.5f,1),new Vector2(0,-368),new Vector2(720,70)); var slider=sliderRect.gameObject.AddComponent<Slider>();
        Panel(sliderRect,new Color(.18f,.25f,.3f));
        var handle=Rect(sliderRect,"Handle",new Vector2(.5f,.5f),Vector2.zero,new Vector2(40,-20)); var handleImage=Panel(handle,Gold); slider.handleRect=handle; slider.targetGraphic=handleImage; slider.direction=Slider.Direction.LeftToRight; slider.minValue=0; slider.maxValue=1; ui.volume=slider;
        ui.volumeText=Label(card,"Volume Value",new Vector2(.5f,1),new Vector2(0,-336),new Vector2(720,38),"",26,TextAnchor.MiddleCenter);
        ui.levelButtons=new Button[game.database.levels.Length];
        for(int i=0;i<ui.levelButtons.Length;i++) ui.levelButtons[i]=Button(card,"Level "+i,new Vector2(.5f,1),new Vector2(0,-264-i*100),new Vector2(760,82),game.database.levels[i].title,27);
        ui.modal.gameObject.SetActive(false); hud.gameObject.SetActive(false); ui.world.gameObject.SetActive(false);
        return ui;
    }
}
}



