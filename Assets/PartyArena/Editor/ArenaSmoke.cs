using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class ArenaSmoke
{
    static IEnumerator<float> run;
    static double next;
    static bool previousBackground;
    static readonly List<string> results = new();
    static readonly int[] records = new int[6];
    static readonly bool[] known = new bool[6];
    static ArenaGame Game => ArenaGame.Current;
    static Vector3 Position => Game.player.transform.position;

    [MenuItem("Party Arena/Teste rápido em Play Mode")]
    public static void Run()
    {
        if (run != null || !Application.isPlaying) return;
        var viewType=typeof(Editor).Assembly.GetType("UnityEditor.GameView");
        EditorWindow.GetWindow(viewType).Focus();
        previousBackground=Application.runInBackground;
        Application.runInBackground=true;
        results.Clear();
        for (int i=1;i<6;i++)
        {
            known[i]=PlayerPrefs.HasKey("PartyArena.Record."+i);
            records[i]=PlayerPrefs.GetInt("PartyArena.Record."+i);
        }
        SessionState.SetString("PartyArena.LastSmoke","A decorrer");
        run=Steps();
        next=0;
        EditorApplication.update+=Tick;
    }

    static void Tick()
    {
        EditorApplication.QueuePlayerLoopUpdate();
        if (EditorApplication.timeSinceStartup<next && Application.isPlaying) return;
        try
        {
            if(Application.isPlaying && run.MoveNext())
            {
                next=EditorApplication.timeSinceStartup+run.Current;
                return;
            }
        }
        catch(Exception e) { results.Add(e.ToString()); }
        EditorApplication.update-=Tick;
        run.Dispose();
        run=null;
        Application.runInBackground=previousBackground;
        Keys();
        for(int i=1;i<6;i++)
        {
            if(known[i]) PlayerPrefs.SetInt("PartyArena.Record."+i,records[i]);
            else PlayerPrefs.DeleteKey("PartyArena.Record."+i);
        }
        PlayerPrefs.Save();
        string report=string.Join("\n",results);
        SessionState.SetString("PartyArena.LastSmoke",report);
        Debug.Log(report);
    }

    static void Check(string label,bool ok) => results.Add((ok?"OK ":"FALHA ")+label);
    static void Keys(params Key[] keys)
    {
        if(Keyboard.current!=null) InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(keys));
    }
    static bool In(string scene) => SceneManager.GetActiveScene().name==scene;
    static void Click(GameObject panel,string title) => panel.transform.Find(title).GetComponent<Button>()
        .OnPointerClick(new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left});

    static void AimAt(Vector3 target)
    {
        var p=Game.player;
        var direction=target-(Position+Vector3.up*(p.body.height-.14f));
        p.transform.rotation=Quaternion.LookRotation(new Vector3(direction.x,0,direction.z));
        p.motor.CinemachineCameraTarget.transform.rotation=Quaternion.LookRotation(direction);
        var field=typeof(StarterAssets.FirstPersonController).GetField("_cinemachineTargetPitch",
            System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        field?.SetValue(p.motor,Mathf.Atan2(-direction.y,new Vector2(direction.x,direction.z).magnitude)*Mathf.Rad2Deg);
        p.view.transform.rotation=Quaternion.LookRotation(direction);
    }

    static IEnumerator<float> Steps()
    {
        for(int wait=0;wait<65 && (Game==null || !Game.Playing);wait++) yield return .1f;
        Check("Hub em jogo, fade transparente e cursor capturado",In("Hub") && Game.Playing &&
            Game.fadeImage.color.a<.01f && Cursor.lockState==CursorLockMode.Locked);
        var session=ArenaSession.Instance;
        int hubCoinCount=Object.FindObjectsByType<ArenaPickup>(FindObjectsInactive.Include).Length;
        var coin=Object.FindObjectsByType<ArenaPickup>().First();
        Game.player.Respawn(coin.transform.position-Vector3.up*.55f);
        yield return .13f;
        Check("Trigger da moeda atualiza TMP e reproduz áudio",session.Total==1 && !coin.gameObject.activeSelf &&
            Game.pointsLabel.text.EndsWith("1") && session.effects.isPlaying);
        yield return .3f;
        Check("Moeda contada uma vez",session.Total==1);
        Keys(Key.F1); yield return .12f; Keys();
        Check("F1 ativa terceira pessoa",!Game.player.firstPerson && Game.player.avatar.gameObject.activeSelf);
        if(Mouse.current!=null)
        {
            var facing=Game.player.view.transform.rotation;
            for(int step=0;step<4;step++)
            {
                InputSystem.QueueStateEvent(Mouse.current,new MouseState {delta=new Vector2(35,-15)});
                yield return .035f;
            }
            Check("Rato orienta a câmara oficial",Quaternion.Angle(facing,Game.player.view.transform.rotation)>2);
        }
        Vector3 start=Position;
        Keys(Key.W); yield return .35f; Keys();
        Check("W move o controlador oficial",Vector3.Distance(start,Position)>.4f && Game.player.motor.enabled);
        Keys(Key.LeftCtrl); yield return .2f;
        Check("Ctrl agacha",Game.player.body.height<1);
        Keys(); yield return .17f;
        Check("Soltar Ctrl restaura altura",Game.player.body.height>1.6f);
        float ground=Position.y;
        Keys(Key.Space); yield return .18f; Keys();
        Check("Espaço salta",Position.y>ground+.25f);
        yield return .7f;
        Keys(Key.F1); yield return .12f; Keys();
        Check("F1 restaura primeira pessoa",Game.player.firstPerson && !Game.player.avatar.gameObject.activeSelf);
        Keys(Key.Escape); yield return .14f; Keys(); yield return .1f;
        start=Position;
        Keys(Key.W); yield return .22f; Keys();
        Check("Esc pausa, liberta cursor e bloqueia movimento",Game.State==ArenaGame.Phase.Paused &&
            Cursor.lockState==CursorLockMode.None && Vector3.Distance(start,Position)<.02f);
        Click(Game.pausePanel,"Continuar");
        yield return .16f;
        var chest=Object.FindAnyObjectByType<ArenaChest>();
        Game.player.Respawn(chest.transform.position+new Vector3(0,.02f,-2));
        AimAt(chest.transform.position+Vector3.up*.75f);
        yield return .18f;
        Keys(Key.E); yield return .13f; Keys();
        Check("E sobre o baú abre o painel",Game.State==ArenaGame.Phase.Chest);
        if(Game.State==ArenaGame.Phase.Chest)
        {
            Click(Game.chestPanel,"Abrir baú");
            yield return .95f;
            Check("OnClick abre a tampa",Quaternion.Angle(chest.lid.transform.localRotation,Quaternion.identity)>75);
            Click(Game.chestPanel,"Voltar");
            yield return .15f;
        }
        Game.player.Respawn(new Vector3(0,.04f,-8));
        AimAt(chest.transform.position+Vector3.up*.65f);
        Keys(Key.E); yield return .14f; Keys();
        Check("E fora de alcance conserva o jogo",Game.Playing);
        AimAt(Position+Vector3.up*15+Vector3.forward);
        yield return .14f;
        Keys(Key.E); yield return .12f; Keys();
        Check("E sem alvo não abre o painel",Game.Playing && string.IsNullOrEmpty(Game.hint.text));
        yield return .15f;

        var enabledModes=Enumerable.Range(1,ArenaGame.Scenes.Length-1).Where(ArenaGame.IsSceneAvailable).ToArray();
        var destinations=Object.FindObjectsByType<ArenaInteract>(FindObjectsInactive.Include).Where(portal=>portal.CompareTag("Portal"))
            .Select(portal=>portal.destination).OrderBy(destination=>destination);
        Check("Portais do Hub correspondem às cenas disponíveis",destinations.SequenceEqual(enabledModes));
        foreach(int i in enabledModes)
        {
            int bank=session.Total;
            var portal=Object.FindObjectsByType<ArenaInteract>().First(o=>o.destination==i);
            Game.player.Respawn(portal.transform.position-portal.transform.forward*1.7f+Vector3.up*.06f);
            yield return .16f;
            AimAt(portal.transform.position+Vector3.up*1.46f);
            yield return .14f;
            Keys(Key.E); yield return .12f; Keys();
            for(int wait=0;wait<24 && (!In(ArenaGame.Scenes[i]) || !Game.readyPanel.activeSelf);wait++) yield return .08f;
            bool travel=In(ArenaGame.Scenes[i]);
            Check("E abre portal e fade revela "+ArenaGame.Names[i],travel && !Game.curtain.blocksRaycasts &&
                Game.fadeImage.color.a<.01f);
            if(!travel && Game.Playing) Game.ChangeScene(i);
            for(int wait=0;wait<65 && (!In(ArenaGame.Scenes[i]) || !Game.readyPanel.activeSelf);wait++) yield return .1f;
            if(!In(ArenaGame.Scenes[i])) yield break;
            Check("Regras e preparação de "+ArenaGame.Names[i],Game.readyPanel.activeSelf);
            Click(Game.readyPanel,"Começar");
            yield return .22f;
            if(i==1)
            {
                var rack=Object.FindObjectsByType<ArenaInteract>().First(x=>x.CompareTag("ThrowRack"));
                Game.player.Respawn(rack.transform.position+new Vector3(0,.06f,-1.9f));
                AimAt(rack.transform.position+Vector3.up*.8f);
                yield return .17f;
                Keys(Key.E); yield return .14f; Keys();
                Check("E equipa uma bola no suporte",Game.Equipped);
                if(Mouse.current!=null && Game.Equipped)
                {
                    InputSystem.QueueStateEvent(Mouse.current,new MouseState {buttons=1});
                    yield return .36f;
                    Check("Carga visível com arco",Game.powerBar.isActiveAndEnabled && Game.powerBar.value>.1f && Game.trajectory.enabled);
                    InputSystem.QueueStateEvent(Mouse.current,new MouseState());
                    yield return .15f;
                    Check("Largar produz projétil físico",!Game.Equipped && Object.FindObjectsByType<ArenaBall>().Length>0);
                }
                int prior=Game.Points;
                foreach(var zone in Object.FindObjectsByType<ArenaZone>().Where(z=>z.basketPoints>0).OrderBy(z=>z.basketPoints))
                {
                    var shot=Object.Instantiate(Game.ballPrefab,zone.transform.position+Vector3.up*.65f,Quaternion.identity).GetComponent<ArenaBall>();
                    float drift=zone.basketPoints==2?Mathf.Cos((Game.timeLimit-Game.Remaining)*.85f)*2.04f:0;
                    shot.body.linearVelocity=new Vector3(drift,-2,0);
                    yield return .4f;
                    Check("Entrada descendente no cesto "+zone.basketPoints,Game.Points==prior+zone.basketPoints);
                    prior=Game.Points;
                }
                Game.Finish(false);
                int completed=Game.Points;
                Game.ScoreBasket(3,Vector3.zero);
                Check("Resultados bloqueiam pontos adicionais",Game.Points==completed);
                Game.Finish(false);
                Check("Resultados somam os pontos uma vez",session.Total==bank+Game.Points && Game.resultPanel.activeSelf);
                Click(Game.resultPanel,"Repetir"); yield return 1.3f;
                Check("Repetir reinicia pontos e tempo",In("CestoCerteiro") && Game.Points==0 &&
                    Mathf.Abs(Game.Remaining-60)<.1f && Game.readyPanel.activeSelf);
                Click(Game.readyPanel,"Começar"); yield return .15f;
            }
            if(i==2)
            {
                Game.player.Respawn(new Vector3(3,4,2.8f));
                for(int wait=0;wait<38 && Position.y<20;wait++) yield return .1f;
                Check("Falha na queda repõe jogador na partida",Position.y>20);
                var ring=Object.FindObjectsByType<ArenaPickup>().First(item=>item.name.StartsWith("Anel"));
                Game.player.Respawn(ring.transform.position-Vector3.up*.35f);
                yield return .16f;
                Check("Anel pontua por trigger",Game.Points==1 && !ring.gameObject.activeSelf);
                var pools=Object.FindObjectsByType<ArenaZone>().Where(z=>z.water).OrderBy(z=>z.transform.position.x).ToArray();
                Game.player.Respawn(pools[0].transform.position+Vector3.up*1.13f);
                yield return .68f;
                Check("Primeira piscina muda traçado",Position.x>15 && Position.y>20);
                Game.player.Respawn(pools[1].transform.position+Vector3.up*1.13f);
                for(int wait=0;wait<20 && Game.Playing;wait++) yield return .1f;
                Check("Segunda piscina termina com vitória",Game.State==ArenaGame.Phase.Results && Game.result.text.Contains("Vitória"));
            }
            if(i==3)
            {
                Game.player.Respawn(new Vector3(-3,.05f,9.5f));
                for(int wait=0;wait<34 && Game.Lives==3;wait++) yield return .1f;
                Check("Contacto com parede custa uma vida ("+Game.Lives+" vidas)",Game.Lives==2 && Game.walls[0].penalised);
            }
            if(i==4)
            {
                var tile=Game.tiles.First(t=>Vector3.Distance(t.transform.position,Game.spawns[0].position)<.2f);
                yield return .86f;
                Check("Mosaico perde suporte e jogador cai",!tile.gameObject.activeSelf && Position.y<8.2f);
                var gem=Object.FindObjectsByType<ArenaPickup>().First();
                Game.player.Respawn(gem.transform.position-Vector3.up*.55f);
                yield return .15f;
                Check("Gema vale dois pontos",Game.Points==2 && !gem.gameObject.activeSelf);
                Game.player.Respawn(new Vector3(0,-2.5f,0)); yield return .2f;
                Check("Cair sob primeiro piso perde a partida",Game.State==ArenaGame.Phase.Results && Game.result.text.Contains("Derrota"));
            }
            if(i==5)
            {
                float before=Game.Remaining;
                Game.Pause(); yield return .46f;
                Check("Pausa interrompe contagem de cor",Mathf.Abs(before-Game.Remaining)<.01f);
                Click(Game.pausePanel,"Continuar"); yield return .16f;
                Time.timeScale=2.8f;
                var valid=Game.tiles.First(t=>t.colourIndex==Game.TargetColour);
                Game.player.Respawn(valid.transform.position+Vector3.up*.04f);
                for(int wait=0;wait<240 && Game.Playing && Game.Round==1;wait++) yield return .1f;
                Check("Mosaico certo pontua e avança ronda",Game.Points==2 && Game.Round==2);
                var invalid=Game.tiles.First(t=>t.colourIndex!=Game.TargetColour);
                Game.player.Respawn(invalid.transform.position+Vector3.up*.04f);
                for (int wait=0;wait<240 && Game.Playing;wait++) yield return .1f;
                Check("Mosaico errado provoca derrota ("+Game.State+", "+Game.Points+" pts, "+Game.Remaining.ToString("0.0")+" s)",Game.State==ArenaGame.Phase.Results && Game.Points==2 &&
                    Game.result.text.Contains("Derrota"));
                if(Game.State==ArenaGame.Phase.Results)
                {
                    Click(Game.resultPanel,"Repetir");
                    for(int wait=0;wait<60 && !Game.readyPanel.activeSelf;wait++) yield return .08f;
                    if(Game.readyPanel.activeSelf)
                    {
                        Click(Game.readyPanel,"Começar");
                        yield return .15f;
                        Time.timeScale=4;
                        for(int round=1;round<=6 && Game.Playing;round++)
                        {
                            var target=Game.tiles.First(tile=>tile.colourIndex==Game.TargetColour && tile.gameObject.activeSelf);
                            Game.player.Respawn(target.transform.position+Vector3.up*.04f);
                            for(int wait=0;wait<135 && Game.Playing && Game.Round==round;wait++) yield return .1f;
                        }
                        Check("Seis rondas de Cor Certa dão vitória",Game.State==ArenaGame.Phase.Results &&
                            Game.Points==12 && Game.result.text.Contains("Vitória"));
                    }
                }
            }
            if(Game.Playing) Game.Pause();
            if(Game.State==ArenaGame.Phase.Paused) Click(Game.pausePanel,"Voltar ao Hub");
            else if(Game.State==ArenaGame.Phase.Results) Click(Game.resultPanel,"Voltar ao Hub");
            else Game.Hub();
            for(int wait=0;wait<60 && (!In("Hub") || !Game.Playing);wait++) yield return .08f;
            Check("Regresso ao Hub e sessão conservada de "+ArenaGame.Names[i],In("Hub") && Game.Playing &&
                ArenaSession.Instance==session && Object.FindObjectsByType<ArenaSession>().Length==1 &&
                Object.FindObjectsByType<AudioListener>().Length==1 && Object.FindObjectsByType<EventSystem>().Length==1 &&
                Object.FindObjectsByType<ArenaPickup>().Length==hubCoinCount-session.hubCoins.Count);
        }
    }
}
