using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ArenaGame : MonoBehaviour
{
    public enum Phase { Preparing, Playing, Paused, Chest, Results, Transition }
    public static ArenaGame Current { get; private set; }
    public static readonly string[] Scenes = {"Hub","CestoCerteiro","QuedaLivre","ParedeFurada","ChaoInstavel","CorCerta"};
    public static readonly string[] Names = {"Party Arena","Cesto Certeiro","Queda Livre","Parede Furada","Chão Instável","Cor Certa"};
    public static readonly string[] Symbols = {"","U","O","H","X","#"};
    public static readonly string[] Rules = {
        "Aponta para um portal e carrega em E para entrar.",
        "Equipa uma bola com E. Segura e larga o botão esquerdo para marcar nos cestos de 1, 2 ou 3 pontos.",
        "Desvia-te das vigas, recolhe anéis e aterra nas duas piscinas antes de acabar o tempo.",
        "Passa seis paredes. Usa a abertura em pé, agacha-te ou salta sobre a soleira.",
        "Os mosaicos caem depois de os pisares. Recolhe gemas e sobrevive até ao fim.",
        "Fica em cima de um mosaico da cor indicada. Sobrevive a seis rondas."};
    public int mode, playerLayer, groundLayer, debrisLayer;
    public float timeLimit, tileDelay = .65f;
    public int startingLives = 3;
    public float[] roundTimes = {7,6,5,4,3,2.5f};
    public ArenaPlayer player;
    public Animator fade;
    public Image fadeImage;
    public CanvasGroup curtain;
    public TMP_Text title, pointsLabel, timer, objective, hint, status, result, records;
    public Slider powerBar;
    public GameObject pausePanel, resultPanel, chestPanel, readyPanel;
    public GameObject ballPrefab;
    public LineRenderer trajectory;
    public ArenaTile[] tiles;
    public ArenaWall[] walls;
    public Transform movingBasket;
    public Transform[] spawns;
    public Material warningMaterial;
    public Material[] colourMaterials;
    public string[] colourNames = {"Laranja U","Ciano O","Violeta H","Menta X","Rosa #"};
    public Phase State { get; private set; }
    public bool Playing => State == Phase.Playing;
    public int Points { get; private set; }
    public int Lives { get; private set; }
    public int Round { get; private set; }
    public float Remaining { get; private set; }
    public int TargetColour { get; private set; }
    public bool Equipped { get; private set; }
    bool charged, poolReached, hitPending;
    float charge, elapsed, wallDelay, immunity;
    int stage, wallIndex;
    Vector3 basketStart;
    ArenaWall hitWall;
    readonly Collider[] wallContacts = new Collider[24];
    Coroutine sequence;

    void Awake()
    {
        Current = this;
        Time.timeScale = 1;
        Lives = startingLives;
        Remaining = timeLimit;
        if (movingBasket != null) basketStart = movingBasket.position;
    }

    IEnumerator Start()
    {
        if (mode == 0)
        {
            foreach (var portal in FindObjectsByType<ArenaInteract>())
                if (portal.CompareTag("Portal") && !IsSceneAvailable(portal.destination)) portal.gameObject.SetActive(false);
            foreach (var coin in FindObjectsByType<ArenaPickup>())
                if (ArenaSession.Instance.hubCoins.Contains(coin.name)) coin.gameObject.SetActive(false);
        }
        RefreshRecords();
        SetState(Phase.Preparing);
        curtain.blocksRaycasts = true;
        fadeImage.color = Color.black;
        fade.SetTrigger("Revelar");
        yield return new WaitForSecondsRealtime(.48f);
        curtain.blocksRaycasts = false;
        if (mode == 0) Begin();
        else readyPanel.SetActive(true);
    }

    public void Begin()
    {
        readyPanel.SetActive(false);
        SetState(Phase.Playing);
        if (mode == 5) sequence = StartCoroutine(ColourRounds());
    }

    void SetState(Phase state)
    {
        State = state;
        Time.timeScale = state == Phase.Playing ? 1 : 0;
        Cursor.lockState = Playing ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !Playing;
        charged = false;
        charge = 0;
        powerBar.gameObject.SetActive(false);
        hint.text = "";
        if (trajectory != null) trajectory.enabled = false;
    }

    void Update()
    {
        if (ArenaPlayer.Press(Key.Escape))
        {
            if (Playing) Pause();
            else if (State == Phase.Paused) Resume();
            else if (State == Phase.Chest) CloseChest();
        }
        if (State == Phase.Preparing && readyPanel.activeSelf && ArenaPlayer.Press(Key.Enter)) Begin();
        if (!Playing) return;
        elapsed += Time.deltaTime;
        immunity -= Time.deltaTime;
        if (mode > 0 && mode < 5)
        {
            Remaining = Mathf.Max(0, Remaining - Time.deltaTime);
            if (Remaining <= 0)
            {
                Finish(mode == 4);
                return;
            }
        }
        pointsLabel.text = mode == 0 ? "Sessão  " + ArenaSession.Instance.Total : "Pontos  " + Points;
        timer.text = mode == 0 ? "" : Mathf.CeilToInt(Remaining) + " s";
        status.text = mode == 3 ? "Vidas  " + Lives + "    Parede  " + Mathf.Min(wallIndex + 1, walls.Length) + "/" + walls.Length :
            mode == 2 ? "Traçado  " + (stage + 1) + "/2" : mode == 5 ? "Ronda  " + Round + "/" + roundTimes.Length : "";
        Interact();
        if (!Playing) return;
        if (mode == 1)
        {
            movingBasket.position = basketStart + Vector3.right * Mathf.Sin(elapsed * .85f) * 2.4f;
            ThrowBall();
        }
        if (mode == 2) UpdateDrop();
        if (mode == 3) UpdateWalls();
        if (mode == 4)
        {
            if (player.transform.position.y < -2) Finish(false);
            else if (GroundTile(out var tile)) tile.Crumble(warningMaterial, debrisLayer, tileDelay);
        }
        if (mode == 5 && player.transform.position.y < -2) Finish(false);
    }

    void FixedUpdate()
    {
        if (Playing && mode == 3 && wallIndex < walls.Length && wallDelay <= 0)
        {
            var wall = walls[wallIndex];
            if (!wall.gameObject.activeSelf) return;
            float speed = 2.65f + wallIndex * .48f;
            wall.Advance(speed);
            if (wall.penalised || immunity > 0) return;
            var feet = player.transform.position + Vector3.forward * (speed * Time.fixedDeltaTime + .12f);
            float radius = player.body.radius + .015f;
            int count = Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * radius,
                feet + Vector3.up * (player.body.height - radius), radius, wallContacts, 1, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var collider = wallContacts[i];
                if (!collider.CompareTag("Obstacle") || collider.GetComponentInParent<ArenaWall>() != wall) continue;
                HitObstacle(wall);
                break;
            }
        }
    }

    void Interact()
    {
        hint.text = "";
        var ray = new Ray(player.view.transform.position, player.view.transform.forward);
        if (!Physics.Raycast(ray, out var hit, player.reach, ~(1 << playerLayer), QueryTriggerInteraction.Ignore)) return;
        var marker = hit.collider.GetComponentInParent<ArenaInteract>();
        if (marker == null) return;
        bool portal = hit.collider.CompareTag("Portal");
        bool chest = hit.collider.CompareTag("Chest");
        bool rack = hit.collider.CompareTag("ThrowRack");
        if ((portal && !marker.near) || (!portal && !chest && !rack)) return;
        hint.text = "[E] Interagir · " + marker.title + "  ·  " + hit.distance.ToString("0.0") + " m";
        if (!ArenaPlayer.Press(Key.E)) return;
        if (portal) ChangeScene(marker.destination);
        if (chest)
        {
            SetState(Phase.Chest);
            chestPanel.SetActive(true);
        }
        if (rack)
        {
            Equipped = true;
            objective.text = "Bola equipada · segura o botão esquerdo para carregar";
        }
    }

    void ThrowBall()
    {
        var mouse = Mouse.current;
        if (!Equipped || mouse == null) return;
        if (mouse.leftButton.wasPressedThisFrame)
        {
            charged = true;
            powerBar.gameObject.SetActive(true);
        }
        if (!charged) return;
        charge = Mathf.Clamp01(charge + Time.deltaTime / 1.15f);
        powerBar.value = charge;
        var camera = player.view.transform;
        var ray = new Ray(camera.position, camera.forward);
        Vector3 aim = Physics.Raycast(ray, out var hit, 35, ~(1 << playerLayer), QueryTriggerInteraction.Ignore)
            ? hit.point : ray.GetPoint(35);
        Vector3 origin = player.transform.position + Vector3.up * 1.55f + player.transform.forward * .68f;
        Vector3 direction = (aim - origin).normalized;
        var impulse = (direction + Vector3.up * .33f).normalized * Mathf.Lerp(6, 20, charge);
        if (!mouse.leftButton.wasReleasedThisFrame)
        {
            trajectory.enabled = true;
            var velocity = impulse / ballPrefab.GetComponent<ArenaBall>().body.mass;
            for (int i = 0; i < trajectory.positionCount; i++)
            {
                float t = i * .055f;
                trajectory.SetPosition(i, origin + velocity * t + .5f * Physics.gravity * t * t);
            }
            return;
        }
        trajectory.enabled = false;
        var ball = Instantiate(ballPrefab, origin, Quaternion.identity).GetComponent<ArenaBall>();
        ball.body.AddForce(impulse, ForceMode.Impulse);
        Destroy(ball.gameObject, 12);
        player.ThrowPose();
        ArenaSession.Instance.Sound(1);
        charge = 0;
        charged = false;
        Equipped = false;
        powerBar.gameObject.SetActive(false);
        objective.text = "Volta ao suporte para equipar outra bola";
    }

    public void Collect(ArenaPickup pickup)
    {
        if (mode == 0)
        {
            ArenaSession.Instance.AddHubCoin(pickup.name, pickup.value);
            RefreshRecords();
        }
        else Points += pickup.value;
        ArenaSession.Instance.Sound(0);
        Sparks(pickup.transform.position, new Color(1, .8f, .32f), 12);
    }

    public void ScoreBasket(int value, Vector3 position)
    {
        if (!Playing) return;
        Points += value;
        ArenaSession.Instance.Sound(2);
        Sparks(position, new Color(1, .45f, .13f), 18);
    }

    public void Water()
    {
        if (Playing && mode == 2) poolReached = true;
    }

    public void HitObstacle(ArenaWall wall)
    {
        if (immunity > 0) return;
        if (mode == 2 || (mode == 3 && wall != null && !wall.penalised))
        {
            hitPending = true;
            hitWall = wall;
        }
    }

    void UpdateDrop()
    {
        if (poolReached)
        {
            poolReached = false;
            Sparks(player.transform.position, new Color(.27f, .85f, .96f), 24);
            ArenaSession.Instance.Sound(3);
            if (stage == 1) Finish(true);
            else
            {
                stage++;
                Respawn();
            }
        }
        else if (hitPending || player.transform.position.y < .1f) Respawn();
    }

    void Respawn()
    {
        hitPending = false;
        poolReached = false;
        immunity = .55f;
        player.Respawn(spawns[stage].position);
    }

    void UpdateWalls()
    {
        if (hitPending || player.transform.position.y < -1)
        {
            var responsibleWall = hitWall ?? (wallIndex < walls.Length ? walls[wallIndex] : null);
            if (responsibleWall == null || !responsibleWall.penalised)
            {
                if (responsibleWall != null) responsibleWall.penalised = true;
                Lives--;
                ArenaSession.Instance.Sound(4);
            }
            Respawn();
            hitWall = null;
            if (Lives <= 0) { Finish(false); return; }
        }
        if (wallIndex >= walls.Length) return;
        if (wallDelay > 0)
        {
            wallDelay -= Time.deltaTime;
            if (wallDelay <= 0) ActivateWall();
            return;
        }
        var wall = walls[wallIndex];
        if (!wall.gameObject.activeSelf || !objective.text.StartsWith("Próxima abertura")) ActivateWall();
        if (wall.transform.position.z >= -3.8f) return;
        wall.gameObject.SetActive(false);
        wallIndex++;
        if (wallIndex >= walls.Length) Finish(true);
        else wallDelay = 1.35f;
    }

    void ActivateWall()
    {
        walls[wallIndex].gameObject.SetActive(true);
        objective.text = "Próxima abertura · " + new[]{"em pé","agacha-te (Ctrl)","salta (Espaço)"}[wallIndex % 3];
        ArenaSession.Instance.Sound(5);
    }

    bool GroundTile(out ArenaTile tile)
    {
        tile = null;
        if (!player.body.isGrounded) return false;
        if (!Physics.Raycast(player.transform.position + Vector3.up * .25f, Vector3.down, out var hit,
                .5f, 1 << groundLayer, QueryTriggerInteraction.Ignore)) return false;
        return hit.collider.TryGetComponent(out tile);
    }

    IEnumerator ColourRounds()
    {
        for (int index = 0; index < roundTimes.Length; index++)
        {
            Round = index + 1;
            TargetColour = Random.Range(0, colourMaterials.Length);
            foreach (var tile in tiles)
            {
                tile.gameObject.SetActive(true);
                tile.colourIndex = Random.Range(0, colourMaterials.Length);
            }
            ArenaTile closest = null;
            float closestDistance = float.MaxValue;
            foreach (var tile in tiles)
            {
                float distance = (tile.transform.position - player.transform.position).sqrMagnitude;
                if (distance < 1.05f || distance >= closestDistance) continue;
                closestDistance = distance;
                closest = tile;
            }
            if (closest != null) closest.colourIndex = TargetColour;
            foreach (var tile in tiles)
            {
                tile.surface.sharedMaterial = colourMaterials[tile.colourIndex];
            }
            ArenaSession.Instance.Sound(5);
            objective.text = "Alvo · " + colourNames[TargetColour];
            float deadline = Time.time + roundTimes[index];
            Remaining = roundTimes[index];
            while (Remaining > 0)
            {
                yield return new WaitForSeconds(Mathf.Min(.08f, Remaining));
                Remaining = Mathf.Max(0, deadline - Time.time);
            }
            bool correct = GroundTile(out var ground) && ground.colourIndex == TargetColour;
            foreach (var tile in tiles)
                if (tile.colourIndex != TargetColour || (!correct && tile == ground)) tile.gameObject.SetActive(false);
            if (!correct)
            {
                yield return new WaitForSeconds(1.4f);
                sequence = null;
                Finish(false);
                yield break;
            }
            Points += 2;
            yield return new WaitForSeconds(.75f);
            if (player.transform.position.y < .55f)
            {
                sequence = null;
                Finish(false);
                yield break;
            }
        }
        sequence = null;
        Finish(true);
    }

    public void Sparks(Vector3 position, Color colour, int count)
    {
        var root = new GameObject("Partículas");
        root.transform.position = position;
        var particles = root.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main;
        main.loop = false;
        main.startColor = colour;
        main.startLifetime = .48f;
        main.startSpeed = 2.7f;
        main.startSize = .12f;
        main.gravityModifier = .65f;
        var emission = particles.emission;
        emission.enabled = false;
        particles.GetComponent<ParticleSystemRenderer>().sharedMaterial = warningMaterial;
        particles.Emit(count);
        particles.Play();
        Destroy(root, 1.1f);
    }

    public void Pause()
    {
        SetState(Phase.Paused);
        pausePanel.SetActive(true);
    }

    public void Resume()
    {
        pausePanel.SetActive(false);
        SetState(Phase.Playing);
    }

    public void CloseChest()
    {
        chestPanel.SetActive(false);
        SetState(Phase.Playing);
    }

    public void Finish(bool won)
    {
        if (!Playing || mode == 0) return;
        if (sequence != null) StopCoroutine(sequence);
        sequence = null;
        ArenaSession.Instance.Submit(mode, Points);
        ArenaSession.Instance.Sound(6);
        SetState(Phase.Results);
        string outcome = mode == 1 ? "Tempo terminado" : won ? "Vitória" : "Derrota";
        result.text = Symbols[mode] + "  " + outcome + "\n" + Points + " pontos  ·  Recorde " + ArenaSession.Instance.Record(mode);
        resultPanel.SetActive(true);
    }

    void RefreshRecords()
    {
        if (records == null) return;
        var lines = new List<string>();
        for (int i = 1; i < Names.Length; i++)
            if (IsSceneAvailable(i)) lines.Add(Symbols[i] + "  " + Names[i] + "    " + ArenaSession.Instance.Record(i));
        records.text = string.Join("\n", lines);
    }

    public static bool IsSceneAvailable(int target) =>
        target >= 0 && target < Scenes.Length && Application.CanStreamedLevelBeLoaded(Scenes[target]);

    public void Hub() => ChangeScene(0);
    public void Replay() => ChangeScene(mode);
    public void ChangeScene(int target)
    {
        if (State == Phase.Transition || !IsSceneAvailable(target)) return;
        if (sequence != null) StopCoroutine(sequence);
        SetState(Phase.Transition);
        StartCoroutine(Travel(target));
    }

    IEnumerator Travel(int target)
    {
        curtain.blocksRaycasts = true;
        fade.SetTrigger("Escurecer");
        yield return new WaitForSecondsRealtime(.46f);
        yield return SceneManager.LoadSceneAsync(Scenes[target]);
    }
}
