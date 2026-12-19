using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public static partial class ArenaBuilder
{
    static void CreatePlayer()
    {
        var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Starter Assets/Runtime/FirstPersonController/Prefabs/PlayerCapsule.prefab");
        var root=(GameObject)PrefabUtility.InstantiatePrefab(source);
        root.name="Jogador";
        var originalVisual=root.transform.Find("Capsule").gameObject;
        originalVisual.GetComponent<Renderer>().sharedMaterial=panel;
        originalVisual.SetActive(false);
        root.transform.Find("PlayerCameraRoot").tag="Untagged";
        root.tag="Player";
        root.layer=playerLayer;
        var player=root.AddComponent<ArenaPlayer>();
        var body=root.GetComponent<CharacterController>();
        player.motor=root.GetComponent<StarterAssets.FirstPersonController>();
        player.controls=root.GetComponent<StarterAssets.StarterAssetsInputs>();
        player.input=root.GetComponent<UnityEngine.InputSystem.PlayerInput>();
        player.input.defaultControlScheme="KeyboardMouse";
        player.controls.cursorLocked=false;
        player.motor.RotationSpeed=2.6f;
        player.motor.JumpHeight=1.38f;
        player.motor.GroundedOffset=.12f;
        player.motor.GroundedRadius=.29f;
        player.motor.GroundLayers=(1<<0)|(1<<groundLayer);
        player.motor.enabled=false;
        body.height=1.75f;
        body.radius=.32f;
        body.center=Vector3.up*.875f;
        body.stepOffset=.25f;
        player.body=body;
        player.avatar=Node("Avatar",root.transform).transform;
        Block("Camisola",player.avatar,0,1.06f,0,.63f,.62f,.35f,accents[1],false);
        Block("Cabeça",player.avatar,0,1.57f,0,.42f,.42f,.38f,gold,false);
        Block("Viseira",player.avatar,0,1.61f,.193f,.37f,.12f,.04f,navy,false);
        player.leftLeg=Limb("Perna E",player.avatar,new Vector3(-.17f,.69f,0),.62f,navy);
        player.rightLeg=Limb("Perna D",player.avatar,new Vector3(.17f,.69f,0),.62f,navy);
        Limb("Braço E",player.avatar,new Vector3(-.43f,1.31f,0),.52f,accents[1]);
        player.arm=Limb("Braço D",player.avatar,new Vector3(.43f,1.31f,0),.52f,accents[1]);
        playerPrefab=Save(root,"Jogador");
    }

    static Transform Limb(string name, Transform parent, Vector3 position, float height, Material mat)
    {
        var pivot=Node(name,parent,position).transform;
        Block("Peça",pivot,0,-height/2,0,.19f,height,.21f,mat,false);
        return pivot;
    }

    static void CreateSession()
    {
        var root=Node("GameManager",null);
        var session=root.AddComponent<ArenaSession>();
        session.effects=root.AddComponent<AudioSource>();
        session.effects.playOnAwake=false;
        session.effects.volume=.52f;
        session.music=root.AddComponent<AudioSource>();
        session.music.playOnAwake=false;
        session.music.volume=.14f;
        string[] names={"Recolha","Lançamento","Cesto","Água","Queda","Aviso","Resultado","Impacto","Música"};
        float[] hz={660,222,520,385,172,450,392,102,130.81f};
        for(int i=0;i<names.Length;i++) GenerateAudio(names[i],hz[i],i);
        AssetDatabase.Refresh();
        session.sounds=new AudioClip[8];
        for(int i=0;i<session.sounds.Length;i++) session.sounds[i]=AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"Audio/"+names[i]+".wav");
        session.ambience=AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"Audio/Música.wav");
        sessionPrefab=Save(root,"GameManager");
    }

    static void GenerateAudio(string name,float frequency,int type)
    {
        const int rate=22050;
        const float pi2=2*Mathf.PI;
        float duration=type==8?8:type==6?.6f:.24f;
        int size=Mathf.RoundToInt(rate*duration);
        using var writer=new BinaryWriter(File.Create(Root+"Audio/"+name+".wav"));
        writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(size*2+36);
        writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(rate);
        writer.Write(rate*2);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
        writer.Write(size*2);
        float[] notes={1,1.5f,1.25f,1.5f,1.333f,1.666f,1.25f,1.125f};
        for(int i=0;i<size;i++)
        {
            float t=(float)i/rate;
            float local=type==8?t%.5f:t;
            float end=type==8?.5f:duration;
            float envelope=Mathf.Clamp01(local/.024f)*Mathf.Pow(Mathf.Clamp01(1-local/end),2);
            float pitch=type==8?frequency*notes[(int)(t*2)%8]:frequency*(1+t*(type==1?-1.3f:1.8f));
            float signal=Mathf.Sin(pi2*pitch*local)+.26f*Mathf.Sin(pi2*pitch*2.01f*local);
            writer.Write((short)(signal*envelope*9200));
        }
    }

    static AnimationClip Clip(string name, Type type, string property,float start,float end,float duration,bool loop=false)
    {
        string path=Root+"Animations/"+name+".anim";
        var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip==null) {clip=new AnimationClip();AssetDatabase.CreateAsset(clip,path);}
        var curve=loop?new AnimationCurve(new Keyframe(0,start),new Keyframe(duration/2,end),new Keyframe(duration,start)):
            AnimationCurve.EaseInOut(0,start,duration,end);
        AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",type,property),curve);
        var settings=AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime=loop;
        AnimationUtility.SetAnimationClipSettings(clip,settings);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    static AnimatorController Controller(string name, AnimationClip first, AnimationClip second=null,string forward=null,string back=null)
    {
        string path=Root+"Animations/"+name+".controller";
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if(controller!=null) return controller;
        controller=AnimatorController.CreateAnimatorControllerAtPath(path);
        var machine=controller.layers[0].stateMachine;
        var a=machine.AddState(first.name);
        a.motion=first;
        machine.defaultState=a;
        if(second==null) return controller;
        var b=machine.AddState(second.name);
        b.motion=second;
        Link(a,b,forward);
        Link(b,a,back);
        return controller;

        void Link(AnimatorState from,AnimatorState to,string trigger)
        {
            controller.AddParameter(trigger,AnimatorControllerParameterType.Trigger);
            var transition=from.AddTransition(to);
            transition.hasExitTime=false;
            transition.duration=0;
            transition.AddCondition(AnimatorConditionMode.If,0,trigger);
        }
    }

    static AnimatorController PortalAnimation() => Controller("Portal",Clip("Pulso",typeof(Transform),"m_LocalScale.x",.52f,1.9f,1.7f,true));

    static ArenaChest Chest(Transform parent)
    {
        var root=Node("Baú das fichas",parent,new Vector3(-3,.03f,2.4f));
        var marker=root.AddComponent<ArenaInteract>();
        marker.title="Baú das fichas";
        root.tag="Chest";
        root.layer=interactionLayer;
        Box(root,new Vector3(1.55f,1.2f,.95f),new Vector3(0,.6f,0));
        Block("Caixa",root.transform,0,.35f,0,1.5f,.7f,.92f,panel,false);
        for(int side=-1;side<=1;side+=2)
            Block("Cinta",root.transform,side*.52f,.35f,-.464f,.12f,.7f,.05f,gold,false);
        Block("Fecho",root.transform,0,.71f,-.49f,.22f,.24f,.09f,gold,false);
        var pivot=Node("Pivo_Tampa",root.transform,new Vector3(0,.73f,.44f));
        var lid=Block("Tampa_Visual",pivot.transform,0,.10f,-.44f,1.55f,.25f,.97f,navy,false);
        Block("Detalhe",lid.transform,0,.55f,0,.78f,.08f,.63f,gold,false);
        var chest=root.AddComponent<ArenaChest>();
        chest.lid=pivot.AddComponent<Animator>();
        chest.lid.updateMode=AnimatorUpdateMode.UnscaledTime;
        var idle=Clip("Fechar baú",typeof(Transform),"localEulerAnglesRaw.x",85,0,.45f);
        var open=Clip("Abrir baú",typeof(Transform),"localEulerAnglesRaw.x",0,85,.8f);
        var still=Clip("Baú fechado",typeof(Transform),"localEulerAnglesRaw.x",0,0,.1f);
        var controller=Controller("Tampa",still,open,"Abrir","Fechar");
        var state=controller.layers[0].stateMachine;
        if (state.states.Length==2)
        {
            var closed=state.states[0].state;
            var opened=state.states[1].state;
            var closing=state.AddState("A fechar");
            closing.motion=idle;
            opened.RemoveTransition(opened.transitions[0]);
            var close=opened.AddTransition(closing);
            close.hasExitTime=false;
            close.duration=0;
            close.AddCondition(AnimatorConditionMode.If,0,"Fechar");
            var end=closing.AddTransition(closed);
            end.hasExitTime=true;
            end.exitTime=1;
            end.duration=0;
        }
        chest.lid.runtimeAnimatorController=controller;
        return chest;
    }

    static RectTransform Rect(string name,Transform parent,Vector2 anchor,Vector2 position,Vector2 size)
    {
        var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent,false);
        rect.anchorMin=rect.anchorMax=anchor;
        rect.anchoredPosition=position;
        rect.sizeDelta=size;
        return rect;
    }

    static TMP_Text Text(string name,Transform parent,Vector2 anchor,Vector2 position,Vector2 size,string content,float fontSize,
        TextAlignmentOptions alignment=TextAlignmentOptions.Center)
    {
        var label=Rect(name,parent,anchor,position,size).gameObject.AddComponent<TextMeshProUGUI>();
        label.font=font;
        label.fontSize=fontSize;
        label.color=white.color;
        label.alignment=alignment;
        label.text=content;
        label.raycastTarget=false;
        return label;
    }

    static void Sign(string name,Transform parent,Vector3 position,string content,float size,Color color,bool flat=false)
    {
        var node=Node(name,parent,position);
        if(flat) node.transform.localRotation=Quaternion.Euler(90,0,0);
        var label=node.AddComponent<TextMeshPro>();
        label.font=font;
        label.fontSize=size;
        label.color=color;
        label.alignment=TextAlignmentOptions.Center;
        label.text=content;
        label.rectTransform.sizeDelta=new Vector2(8,4);
    }

    static Canvas CanvasRoot(string name,int order)
    {
        var root=Node(name,null);
        var canvas=root.AddComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder=order;
        var scale=root.AddComponent<CanvasScaler>();
        scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scale.referenceResolution=new Vector2(1600,900);
        scale.matchWidthOrHeight=.35f;
        root.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    static GameObject Modal(string name,Transform parent)
    {
        var rect=Rect(name,parent,new Vector2(.5f,.5f),Vector2.zero,new Vector2(770,390));
        rect.gameObject.AddComponent<Image>().color=new Color(.067f,.093f,.16f,.97f);
        return rect.gameObject;
    }

    static void Button(string label,Transform root,float x,float y,UnityAction action)
    {
        var rect=Rect(label,root,new Vector2(.5f,.5f),new Vector2(x,y),new Vector2(260,64));
        var image=rect.gameObject.AddComponent<Image>();
        image.color=panel.color;
        var button=rect.gameObject.AddComponent<Button>();
        button.targetGraphic=image;
        var colors=button.colors;
        colors.highlightedColor=new Color(.45f,.85f,1);
        colors.selectedColor=new Color(.45f,.85f,1);
        button.colors=colors;
        Text("Legenda",rect,new Vector2(.5f,.5f),Vector2.zero,new Vector2(242,60),label,28);
        UnityEventTools.AddPersistentListener(button.onClick,action);
    }

    static void CreateUI(ArenaGame game,ArenaChest chest)
    {
        var canvas=CanvasRoot("Interface",0).transform;
        var centre=new Vector2(.5f,.5f);
        game.title=Text("Arena",canvas,new Vector2(.5f,1),new Vector2(0,-48),new Vector2(680,56),
            ArenaGame.Symbols[game.mode]+"  "+ArenaGame.Names[game.mode],45);
        game.title.color=accents[game.mode==0?1:game.mode-1].color;
        Icon("Ícone de pontuação",canvas,new Vector2(0,1),new Vector2(30,-54),22,game.mode==4?1:0,gold.color);
        if (game.mode>0)
        {
            Icon("Ícone da arena",canvas,new Vector2(.5f,1),new Vector2(-262,-48),35,game.mode+3,game.title.color);
            Icon("Ícone de tempo",canvas,new Vector2(.5f,1),new Vector2(-64,-110),23,2,white.color);
        }
        if (game.mode==3)
            Icon("Ícone de vidas",canvas,new Vector2(1,1),new Vector2(-307,-54),25,3,accents[4].color);
        game.timer=Text("Tempo",canvas,new Vector2(.5f,1),new Vector2(0,-109),new Vector2(300,55),"",35);
        game.pointsLabel=Text("Pontos",canvas,new Vector2(0,1),new Vector2(154,-54),new Vector2(260,64),"",31,TextAlignmentOptions.Left);
        game.status=Text("Estado",canvas,new Vector2(1,1),new Vector2(-190,-54),new Vector2(340,64),"",29,TextAlignmentOptions.Right);
        game.objective=Text("Objetivo",canvas,new Vector2(.5f,1),new Vector2(0,-176),new Vector2(1120,74),ArenaGame.Rules[game.mode],29);
        Text("Mira",canvas,centre,Vector2.zero,new Vector2(40,40),"+",31);
        game.hint=Text("Interação",canvas,centre,new Vector2(0,-50),new Vector2(680,48),"",28);
        Text("Controlos",canvas,new Vector2(.5f,0),new Vector2(0,35),new Vector2(1250,48),
            "WASD  Mover    Rato  Olhar    Espaço  Saltar    Ctrl  Agachar    E  Interagir    F1  Câmara    Esc  Pausa",26);
        var bar=Rect("Força",canvas,centre,new Vector2(0,-106),new Vector2(280,18));
        bar.gameObject.AddComponent<Image>().color=panel.color;
        game.powerBar=bar.gameObject.AddComponent<Slider>();
        var fill=Rect("Carga",bar,centre,Vector2.zero,Vector2.zero);
        fill.anchorMin=Vector2.zero;
        fill.anchorMax=Vector2.one;
        var meter=fill.gameObject.AddComponent<Image>();
        meter.color=accents[0].color;
        game.powerBar.fillRect=fill;
        game.powerBar.interactable=false;
        bar.gameObject.SetActive(false);
        game.readyPanel=Modal("Preparação",canvas);
        Text("Regras",game.readyPanel.transform,centre,new Vector2(0,65),new Vector2(650,166),ArenaGame.Rules[game.mode],33);
        Button("Começar",game.readyPanel.transform,0,-105,game.Begin);
        game.readyPanel.SetActive(false);
        game.pausePanel=Modal("Pausa",canvas);
        Text("Título",game.pausePanel.transform,centre,new Vector2(0,65),new Vector2(500,80),"Pausa",55);
        Button("Continuar",game.pausePanel.transform,-150,-75,game.Resume);
        Button("Voltar ao Hub",game.pausePanel.transform,150,-75,game.Hub);
        game.pausePanel.SetActive(false);
        game.resultPanel=Modal("Resultados",canvas);
        game.result=Text("Resultado",game.resultPanel.transform,centre,new Vector2(0,65),new Vector2(660,170),"",47);
        Button("Repetir",game.resultPanel.transform,-150,-102,game.Replay);
        Button("Voltar ao Hub",game.resultPanel.transform,150,-102,game.Hub);
        game.resultPanel.SetActive(false);
        game.chestPanel=Modal("Baú",canvas);
        if(chest!=null)
        {
            var modal=game.chestPanel.GetComponent<RectTransform>();
            modal.anchorMin=modal.anchorMax=new Vector2(.5f,.17f);
            modal.sizeDelta=new Vector2(770,180);
            Text("Título",modal,centre,new Vector2(0,49),new Vector2(600,45),"Baú das fichas",34);
            Button("Abrir baú",modal,-268,-34,chest.OpenChest);
            Button("Fechar baú",modal,0,-34,chest.ResetChest);
            Button("Voltar",modal,268,-34,game.CloseChest);
        }
        game.chestPanel.SetActive(false);

        var overlay=CanvasRoot("Transição",30);
        game.curtain=overlay.gameObject.AddComponent<CanvasGroup>();
        game.curtain.blocksRaycasts=false;
        var cover=Rect("Fade",overlay.transform,centre,Vector2.zero,Vector2.zero);
        cover.anchorMin=Vector2.zero;
        cover.anchorMax=Vector2.one;
        game.fadeImage=cover.gameObject.AddComponent<Image>();
        game.fadeImage.color=new Color(0,0,0,0);
        game.fade=cover.gameObject.AddComponent<Animator>();
        game.fade.updateMode=AnimatorUpdateMode.UnscaledTime;
        game.fade.runtimeAnimatorController=Controller("Transição",
            Clip("Escurecer",typeof(Image),"m_Color.a",0,1,.42f),
            Clip("Revelar",typeof(Image),"m_Color.a",1,0,.42f),"Revelar","Escurecer");
    }
}
