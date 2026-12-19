using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

public static partial class ArenaBuilder
{
    static void BuildScene(int mode)
    {
        string path=Root+"Scenes/"+ArenaGame.Scenes[mode]+".unity";
        var previous=EditorSceneManager.GetSceneByPath(path);
        if(previous.IsValid() && previous.isLoaded) EditorSceneManager.CloseScene(previous,true);
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        EditorSceneManager.SetActiveScene(scene);
        RenderSettings.ambientLight=new Color(.63f,.66f,.76f);
        RenderSettings.fog=false;
        var light=Node("Luz principal",null).AddComponent<Light>();
        light.type=LightType.Directional;
        light.intensity=1.2f;
        light.shadows=LightShadows.Soft;
        light.transform.rotation=Quaternion.Euler(48,-34,0);
        Add(sessionPrefab,null,Vector3.zero);
        var events=Node("EventSystem",null);
        events.AddComponent<EventSystem>();
        events.AddComponent<InputSystemUIInputModule>();
        var cameraObject=Node("Câmara",null);
        cameraObject.tag="MainCamera";
        var camera=cameraObject.AddComponent<Camera>();
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=navy.color;
        camera.nearClipPlane=.045f;
        camera.farClipPlane=170;
        cameraObject.AddComponent<AudioListener>();
        ArenaSportsLook.ApplyCamera(camera);
        var game=Node("Controlo da arena",null).AddComponent<ArenaGame>();
        game.mode=mode;
        game.playerLayer=playerLayer;
        game.groundLayer=groundLayer;
        game.debrisLayer=debrisLayer;
        game.warningMaterial=warning;
        game.colourMaterials=accents;
        game.timeLimit=new[]{0,60,90,75,40,0}[mode];
        var map=Node("Arena",null).transform;
        game.player=Add(playerPrefab,null,Vector3.zero).GetComponent<ArenaPlayer>();
        game.player.game=game;
        game.player.view=camera;
        ArenaChest chest=null;
        switch(mode)
        {
            case 0: chest=HubScene(game,map); break;
            case 1: BasketScene(game,map); break;
            case 2: DropScene(game,map); break;
            case 3: WallScene(game,map); break;
            case 4: GridScene(game,map,false); break;
            case 5: GridScene(game,map,true); break;
        }
        game.player.transform.position=game.spawns[0].position;
        camera.transform.position=game.player.transform.position + new Vector3(0,3,-5);
        camera.transform.rotation=Quaternion.Euler(mode==2?60:13,0,0);
        CreateUI(game,chest);
        if(chest!=null)
        {
            var scoreboard=Node("Quadro de recordes",map,new Vector3(0,2.7f,5.4f));
            Block("Painel",scoreboard.transform,0,0,.12f,5.5f,2.4f,.2f,navy,false);
            Sign("Cabeçalho",scoreboard.transform,new Vector3(0,.82f,-.015f),"RECORDES LOCAIS",3.5f,accents[1].color);
            Sign("Recordes",scoreboard.transform,new Vector3(0,-.1f,-.015f),"Recordes",2.6f,white.color);
            game.records=scoreboard.transform.Find("Recordes").GetComponent<TMPro.TMP_Text>();
        }
        EditorSceneManager.SaveScene(scene,path);
        if(mode!=0) EditorSceneManager.CloseScene(scene,true);
    }

    static Transform Spawn(Transform root,Vector3 position,string name="Partida") => Node(name,root,position).transform;

    static void Rail(Transform root,float halfWidth,float back,float front)
    {
        foreach(int side in new[]{-1,1})
        {
            Block("Barreira lateral",root,side*halfWidth,.9f,(front+back)/2,.32f,1.8f,front-back,navy);
            Block("Friso",root,side*halfWidth,1.85f,(front+back)/2,.34f,.1f,front-back,accents[1],false);
        }
    }

    static ArenaChest HubScene(ArenaGame game,Transform map)
    {
        Block("Praça",map,0,-.32f,1,25,.64f,22,panel);
        var stage=Form("Palco circular",map,new Vector3(0,-.12f,0),new Vector3(5,.13f,5),navy,PrimitiveType.Cylinder,false);
        stage.AddComponent<MeshCollider>().sharedMesh=stage.GetComponent<MeshFilter>().sharedMesh;
        Form("Anel do palco",map,new Vector3(0,-.22f,0),new Vector3(5.45f,.105f,5.45f),accents[1],PrimitiveType.Cylinder,false);
        for(int i=0;i<11;i++)
        {
            float x=(i-5)*2.1f;
            Block("Linha da praça",map,x,.004f,2,.04f,.009f,19,navy,false);
        }
        Rail(map,12,-9.5f,11.5f);
        Block("Fundo",map,0,.9f,11.5f,24,1.8f,.32f,navy);
        var positions=new[]{new Vector3(-9,0,1),new Vector3(-6,0,8),new Vector3(0,0,9.7f),new Vector3(6,0,8),new Vector3(9,0,1)};
        var sceneSettings=EditorBuildSettings.scenes;
        for(int i=0;i<positions.Length;i++)
        {
            string path=Root+"Scenes/"+ArenaGame.Scenes[i+1]+".unity";
            if(sceneSettings.Any(scene=>scene.path==path && !scene.enabled)) continue;
            var gate=Add(portal,map,positions[i],"Portal · "+ArenaGame.Names[i+1]);
            Vector3 direction=positions[i];
            direction.y=0;
            gate.transform.rotation=Quaternion.LookRotation(direction);
            var interaction=gate.GetComponent<ArenaInteract>();
            interaction.destination=i+1;
            interaction.title=ArenaGame.Names[i+1];
            foreach(string part in new[]{"Poste A","Poste B","Travessa"})
                gate.transform.Find(part).GetComponent<Renderer>().sharedMaterial=accents[i];
            Sign("Símbolo",gate.transform,new Vector3(0,1.45f,-.13f),ArenaGame.Symbols[i+1],12,accents[i].color);
            Sign("Nome",gate.transform,new Vector3(0,i==2?4.95f:3.87f,-.65f),(i+1)+"  "+ArenaGame.Names[i+1],3.8f,accents[i].color);
            for(int step=0;step<3;step++)
            {
                var position=positions[i]*(.32f+.17f*step);
                Add(coin,map,position+Vector3.up*.62f,"Hub Coin "+(i+1)+"-"+step);
                var marker=Block("Rota",map,position.x,.008f,position.z,.58f,.015f,.28f,accents[i],false);
                marker.transform.rotation=gate.transform.rotation;
            }
        }
        game.spawns=new[]{Spawn(map,new Vector3(0,.05f,-1.6f))};
        return Chest(map);
    }

    static void BasketScene(ArenaGame game,Transform map)
    {
        Block("Piso",map,0,-.35f,7,23,.7f,27,panel);
        Rail(map,11,-6,20);
        Block("Fundo",map,0,1.65f,20,22,3.3f,.45f,navy);
        Block("Plataforma",map,0,.1f,0,7,.2f,4,navy);
        Block("Linha de lançamento",map,0,.21f,1.85f,7,.02f,.14f,accents[0],false);
        var rack=Node("Suporte de bolas",map,new Vector3(2.5f,.2f,1));
        rack.tag="ThrowRack";
        rack.layer=interactionLayer;
        rack.AddComponent<ArenaInteract>().title="Equipar bola";
        Box(rack,new Vector3(1.25f,1.4f,.9f),new Vector3(0,.7f,0));
        Block("Suporte",rack.transform,0,.48f,0,1.2f,.96f,.84f,navy,false);
        for(int i=-1;i<=1;i++)
            ArenaSportsLook.ApplyRubber(Form("Bola no suporte",rack.transform,new Vector3(i*.37f,1.14f,0),Vector3.one*.33f,accents[0],PrimitiveType.Sphere,false));
        var positions=new[]{new Vector3(-3.8f,1.9f,5.6f),new Vector3(0,2.35f,9.6f),new Vector3(3.65f,3.05f,14)};
        var sizes=new[]{1.65f,1.3f,1.13f};
        for(int i=0;i<3;i++)
        {
            var target=Node("Alvo "+(i+1),map,positions[i]);
            var container=Add(basket,target.transform,Vector3.zero);
            container.transform.localScale=Vector3.one*sizes[i];
            container.GetComponentInChildren<ArenaZone>().basketPoints=i+1;
            Block("Poste",target.transform,0,-positions[i].y/2,.69f,.13f,positions[i].y,.13f,navy);
            Sign("Valor",target.transform,new Vector3(0,.78f,.36f),(i+1)+" P",6,accents[0].color);
            if(i==1) { Kinematic(target); game.movingBasket=target.transform; }
        }
        Block("Trilho",map,0,.14f,10.29f,6.2f,.28f,.39f,accents[1]);
        Block("Barreira de ressalto",map,5.2f,.58f,4.2f,.45f,1.16f,4.3f,accents[0]);
        var trajectory=Node("Pré-visualização de lançamento",map).AddComponent<LineRenderer>();
        trajectory.sharedMaterial=warning;
        trajectory.startWidth=.065f;
        trajectory.endWidth=.025f;
        trajectory.positionCount=18;
        trajectory.enabled=false;
        game.trajectory=trajectory;
        game.ballPrefab=ball;
        game.spawns=new[]{Spawn(map,new Vector3(0,.24f,-1.25f))};
    }

    static void DropScene(ArenaGame game,Transform map)
    {
        game.spawns=new Transform[2];
        for(int stage=0;stage<2;stage++)
        {
            var shaft=Node("Traçado "+(stage+1),map,new Vector3(stage*22,0,0)).transform;
            for(int side=-1;side<=1;side+=2)
            {
                Block("Parede lateral",shaft,side*5.1f,33,0,.32f,67,10,panel);
                Block("Parede axial",shaft,0,33,side*5.1f,10,67,.32f,panel);
                for(int tier=0;tier<7;tier++)
                    Block("Marca de profundidade",shaft,side*4.9f,5+tier*9f,0,.16f,.12f,9.75f,accents[1],false);
            }
            Block("Plataforma",shaft,0,64.55f,-3.8f,5.2f,.5f,2.35f,navy);
            Block("Linha de partida",shaft,0,64.81f,-2.7f,5.2f,.02f,.1f,accents[1],false);
            game.spawns[stage]=Spawn(shaft,new Vector3(0,64.85f,-3.4f),"Partida "+(stage+1));
            for(int i=0;i<7;i++)
            {
                int side=(i+stage*2)%4;
                float y=53-i*8f;
                Vector3 direction=side==0?Vector3.right:side==1?Vector3.forward:side==2?Vector3.left:Vector3.back;
                var offset=direction*1.95f;
                bool alongX=direction.x!=0;
                var beam=Block(stage==0?"Viga":"Viga transversal",shaft,offset.x,y,offset.z,
                    alongX?2.9f:6.2f,.48f,alongX?6.2f:2.9f,warning);
                beam.tag="Obstacle";
                if(i%2==1)
                    Block("Bloco suspenso",shaft,offset.x,y+.8f,offset.z,1.34f,1.05f,1.35f,warning).tag="Obstacle";
                if(i<6)
                    Add(ring,shaft,Vector3.up*(y-.75f)-direction*.9f,"Anel "+stage+"-"+i);
            }
            Block("Base exterior",shaft,0,-.21f,0,10,.42f,10,navy).tag="Obstacle";
            var pool=Node("Piscina",shaft,new Vector3(stage==0?0:1.3f,.05f,stage==0?.55f:.15f));
            Box(pool,new Vector3(4.15f,.75f,4.15f),new Vector3(0,.365f,0),true);
            Kinematic(pool);
            pool.AddComponent<ArenaZone>().water=true;
            Block("Superfície da água",pool.transform,0,.14f,0,4.2f,.22f,4.2f,water,false);
            for(int i=0;i<7;i++) Block("Reflexo",pool.transform,(i-3)*.55f,.259f,(i%3-1)*.73f,.38f,.024f,1.75f,accents[1],false);
        }
    }

    static void WallScene(ArenaGame game,Transform map)
    {
        Block("Corredor",map,0,-.45f,5.9f,12,.9f,19.1f,panel);
        Rail(map,6,-3.65f,15.5f);
        Block("Linha segura",map,0,.016f,-2.6f,11.7f,.032f,.15f,warning,false);
        for(int i=-2;i<=2;i++)
            Block("Pista",map,i*2,.013f,5.9f,.05f,.025f,19,navy,false);
        Block("Gerador",map,0,2.55f,15.05f,12,.32f,.8f,accents[2]);
        Block("Limite do gerador",map,0,.98f,11.75f,11.7f,1.96f,.22f,navy);
        Block("Friso do gerador",map,0,1.97f,11.75f,11.7f,.08f,.24f,accents[2],false);
        game.spawns=new[]{Spawn(map,new Vector3(0,.07f,-.5f))};
        game.walls=new ArenaWall[6];
        for(int i=0;i<game.walls.Length;i++)
        {
            float x=new[]{0f,-2f,2f,2f,0f,-2f}[i];
            float bottom=i%3==2?.55f:0;
            float top=i%3==1?1.12f:i%3==2?3.35f:2.4f;
            var obj=Node("Parede "+(i+1),map,new Vector3(0,0,12.5f));
            var wall=obj.AddComponent<ArenaWall>();
            wall.body=Kinematic(obj);
            wall.body.interpolation=RigidbodyInterpolation.Interpolate;
            game.walls[i]=wall;
            Panel(-6,x-1.16f,0,3.55f);
            Panel(x+1.16f,6,0,3.55f);
            Panel(x-1.16f,x+1.16f,top,3.55f);
            if(bottom>0) Panel(x-1.16f,x+1.16f,0,bottom);
            Add(coin,obj.transform,new Vector3(x,bottom+.53f,-.48f),"Moeda da parede "+(i+1));
            obj.SetActive(i==0);
            void Panel(float left,float right,float floor,float ceiling)
            {
                var part=Add(wallModule,obj.transform,new Vector3((left+right)/2,(floor+ceiling)/2,0));
                part.transform.localScale=new Vector3(right-left,ceiling-floor,.5f);
                part.GetComponentInChildren<Renderer>().sharedMaterial=accents[2];
            }
        }
    }

    static void GridScene(ArenaGame game,Transform map,bool colour)
    {
        var tiles=new System.Collections.Generic.List<ArenaTile>();
        int floors=colour?1:3;
        for(int floor=0;floor<floors;floor++)
        for(int z=0;z<8;z++)
        for(int x=0;x<8;x++)
        {
            var position=new Vector3((x-3.5f)*2,1+floor*3.7f,(z-3.5f)*2);
            var tile=Add(tileModule,map,position,"Mosaico "+(floor+1)+" · "+x+"-"+z).GetComponent<ArenaTile>();
            tiles.Add(tile);
            if(colour)
            {
                tile.colourIndex=(x+z*2)%5;
                tile.surface.sharedMaterial=accents[tile.colourIndex];
            }
            else
            {
                tile.surface.sharedMaterial=(x+z)%2==0?panel:navy;
                var crack=Block("Fenda",tile.transform,.18f,.012f,-.14f,.05f,.017f,.73f,accents[3],false);
                crack.transform.localRotation=Quaternion.Euler(0,38+(x%3)*27,0);
                if((x*3+z*5+floor)%13==3) Add(gem,map,position+Vector3.up*.58f,"Gema "+floor+"-"+x+"-"+z);
            }
        }
        for(int side=-1;side<=1;side+=2)
        {
            Block("Pilar",map,side*8.55f,4.15f,8.55f,.48f,9.4f,.48f,colour?accents[4]:accents[3],false);
            Block("Pilar",map,side*8.55f,4.15f,-8.55f,.48f,9.4f,.48f,colour?accents[4]:accents[3],false);
        }
        Block("Fundo cenográfico",map,0,-4,0,23,.3f,23,navy,false);
        game.tiles=tiles.ToArray();
        game.spawns=new[]{Spawn(map,new Vector3(-1,1.045f+(floors-1)*3.7f,-1))};
    }
}
