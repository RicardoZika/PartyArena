using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static partial class ArenaBuilder
{
    const string Root = "Assets/PartyArena/";
    static Material navy, panel, white, warning, water, gold;
    static Material[] accents;
    static TMP_FontAsset font;
    static GameObject coin, gem, ring, ball, portal, basket, wallModule, tileModule, playerPrefab, sessionPrefab;
    static int playerLayer, groundLayer, debrisLayer, interactionLayer;
    static readonly string[] hex = {"#FF9D48","#44D9F5","#AD8BFF","#5EF2B4","#FF6C96"};

    [MenuItem("Party Arena/Gerar cenas e recursos")]
    public static void Build()
    {
        foreach (var dir in new[]{"Scenes","Scripts","Editor","Prefabs","Models","Materials","Textures","Animations","Audio","UI"})
            Directory.CreateDirectory(Root + dir);
        AssetDatabase.Refresh();
        ConfigureTags();
        CreateMaterials();
        CreateFont();
        CreateIcons();
        CreatePrefabs();
        foreach (int mode in Enumerable.Range(0, 6)) BuildScene(mode);
        var paths = ArenaGame.Scenes.Select(name => Root + "Scenes/" + name + ".unity").ToArray();
        var previousScenes = EditorBuildSettings.scenes;
        EditorBuildSettings.scenes = paths.Select(path => previousScenes.FirstOrDefault(scene => scene.path == path)
                ?? new EditorBuildSettingsScene(path, true))
            .Concat(previousScenes.Where(scene => !paths.Contains(scene.path))).ToArray();
        AssetDatabase.SaveAssets();
        EditorSceneManager.SetActiveScene(EditorSceneManager.GetSceneByPath(paths[0]));
    }

    static void ConfigureTags()
    {
        var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var tags = settings.FindProperty("tags");
        foreach (var name in new[]{"Portal","Chest","ThrowRack","Obstacle","Collectible","Basket","CinemachineTarget"})
        {
            bool exists = false;
            for (int i = 0; i < tags.arraySize; i++) exists |= tags.GetArrayElementAtIndex(i).stringValue == name;
            if (exists) continue;
            tags.InsertArrayElementAtIndex(tags.arraySize);
            tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = name;
        }
        var layers = settings.FindProperty("layers");
        playerLayer = EnsureLayer(layers, "ArenaPlayer");
        groundLayer = EnsureLayer(layers, "ArenaGround");
        debrisLayer = EnsureLayer(layers, "ArenaDebris");
        interactionLayer = EnsureLayer(layers, "ArenaInteraction");
        settings.ApplyModifiedProperties();
    }

    static int EnsureLayer(SerializedProperty layers, string name)
    {
        for (int i = 8; i < layers.arraySize; i++)
            if (layers.GetArrayElementAtIndex(i).stringValue == name) return i;
        for (int i = 8; i < layers.arraySize; i++)
        {
            var layer = layers.GetArrayElementAtIndex(i);
            if (layer.stringValue != "") continue;
            layer.stringValue = name;
            return i;
        }
        throw new InvalidOperationException("Sem layers disponíveis para " + name);
    }

    static Color Colour(string value)
    {
        ColorUtility.TryParseHtmlString(value, out var color);
        return color;
    }

    static Material Mat(string name, string value, float emission = 0)
    {
        var path = Root + "Materials/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.color = Colour(value);
        material.SetFloat("_Smoothness", .27f);
        if (emission > 0)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", material.color * emission);
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    static void CreateMaterials()
    {
        navy = Mat("Azul-noite","#121A2C");
        panel = Mat("Painel","#21304A");
        white = Mat("Marfim","#F3F6FF");
        gold = Mat("Ouro","#FFD26A",.25f);
        warning = Mat("Sinal","#FF6950",.33f);
        water = Mat("Água","#207FAA",.33f);
        accents = hex.Select((value, index) => Mat("Acento " + (index + 1), value,.23f)).ToArray();
    }

    static void CreateFont()
    {
        string path = Root + "UI/PartyArena SDF.asset";
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (font != null) return;
        var source = AssetDatabase.LoadAssetAtPath<Font>(Root + "UI/AtkinsonHyperlegible-Regular.ttf");
        if (source == null) source = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        font = TMP_FontAsset.CreateFontAsset(source);
        font.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789áàâãéêíóôõúçÁÀÂÃÉÊÍÓÔÕÚÇ·–—[]+()/.,:?!#% ");
        font.material.SetFloat("_Sharpness", .15f);
        font.material.SetFloat("_FaceDilate", .10f);
        font.material.SetFloat("_OutlineWidth", .12f);
        font.material.EnableKeyword("OUTLINE_ON");
        AssetDatabase.CreateAsset(font,path);
        AssetDatabase.AddObjectToAsset(font.material,font);
        foreach (var atlas in font.atlasTextures) AssetDatabase.AddObjectToAsset(atlas,font);
    }

    static GameObject Node(string name, Transform parent, Vector3 local = default)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = local;
        return obj;
    }

    static GameObject Form(string name, Transform parent, Vector3 position, Vector3 size, Material material,
        PrimitiveType kind = PrimitiveType.Cube, bool solid = true)
    {
        var obj = GameObject.CreatePrimitive(kind);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = size;
        obj.GetComponent<Renderer>().sharedMaterial = material;
        if (!solid) Object.DestroyImmediate(obj.GetComponent<Collider>());
        return obj;
    }

    static GameObject Block(string name, Transform root, float x, float y, float z, float w, float h, float d,
        Material material, bool solid = true) => Form(name, root, new Vector3(x,y,z), new Vector3(w,h,d), material, solid:solid);

    static GameObject Save(GameObject obj, string name)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(obj, Root + "Prefabs/" + name + ".prefab");
        Object.DestroyImmediate(obj);
        return prefab;
    }

    static GameObject Add(GameObject prefab, Transform parent, Vector3 position, string name = null)
    {
        var obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition = position;
        if (name != null) obj.name = name;
        return obj;
    }

    static Rigidbody Kinematic(GameObject root)
    {
        var body = root.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        return body;
    }

    static BoxCollider Box(GameObject root, Vector3 size, Vector3 center, bool trigger = false)
    {
        var collider = root.AddComponent<BoxCollider>();
        collider.size = size;
        collider.center = center;
        collider.isTrigger = trigger;
        return collider;
    }

    static Mesh MeshAsset(string name, Vector3[] vertices, int[] indices)
    {
        var path = Root + "Models/" + name + ".asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null) { mesh = new Mesh(); AssetDatabase.CreateAsset(mesh,path); }
        mesh.Clear();
        mesh.vertices = vertices;
        mesh.triangles = indices;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    static Mesh Toroid(string name, float outer, float tube, int sides, int sections)
    {
        var vertices = new List<Vector3>();
        var indices = new List<int>();
        for (int i=0;i<sides;i++)
        for (int j=0;j<sections;j++)
        {
            float a = i * Mathf.PI * 2 / sides, b = j * Mathf.PI * 2 / sections;
            float radius = outer + Mathf.Cos(b)*tube;
            vertices.Add(new Vector3(Mathf.Cos(a)*radius, Mathf.Sin(a)*radius, Mathf.Sin(b)*tube));
            int k=i*sections+j, u=((i+1)%sides)*sections+j, v=i*sections+(j+1)%sections, w=((i+1)%sides)*sections+(j+1)%sections;
            indices.AddRange(new[]{k,u,v,u,w,v});
        }
        return MeshAsset(name,vertices.ToArray(),indices.ToArray());
    }

    static Mesh Facet()
    {
        Vector3 top = new(0,.31f,0), bottom = new(0,-.35f,0);
        var vertices = new List<Vector3>();
        for (int i=0;i<6;i++)
        {
            float a=i*Mathf.PI/3,b=(i+1)*Mathf.PI/3;
            Vector3 p=new(Mathf.Cos(a)*.25f,0,Mathf.Sin(a)*.25f),q=new(Mathf.Cos(b)*.25f,0,Mathf.Sin(b)*.25f);
            vertices.AddRange(new[]{top,q,p,bottom,p,q});
        }
        return MeshAsset("Gema facetada",vertices.ToArray(),Enumerable.Range(0,vertices.Count).ToArray());
    }

    static GameObject Model(string name, Transform parent, Mesh mesh, Material material)
    {
        var obj = Node(name,parent);
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterial = material;
        return obj;
    }

    static GameObject Pickup(string name, int value, Material material, Mesh shape)
    {
        var obj=Node(name,null);
        obj.tag="Collectible";
        var trigger=obj.AddComponent<SphereCollider>();
        trigger.radius=name=="Ring"?.58f:.44f;
        trigger.isTrigger=true;
        Kinematic(obj);
        var item=obj.AddComponent<ArenaPickup>();
        item.value=value;
        item.visual=Node("Visual",obj.transform).transform;
        if (shape != null) Model("Malha",item.visual,shape,material);
        else
        {
            var disk=Form("Moeda",item.visual,Vector3.zero,new Vector3(.52f,.055f,.52f),material,PrimitiveType.Cylinder,false);
            disk.transform.localRotation=Quaternion.Euler(90,0,0);
            var faceMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Root+"Models/Face da moeda.asset");
            var faceMaterial=AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/Face da moeda.mat");
            if (faceMesh != null && faceMaterial != null)
            {
                for (int side=0;side<2;side++)
                {
                    var face=Model(side==0?"Estrela frente":"Estrela verso",item.visual,faceMesh,faceMaterial);
                    face.transform.localPosition=Vector3.forward*(side==0?.056f:-.056f);
                    face.transform.localRotation=Quaternion.Euler(0,side*180,0);
                    face.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            for (int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6;
                var edge=Block("Serrilha",item.visual,Mathf.Cos(a)*.26f,Mathf.Sin(a)*.26f,0,.07f,.07f,.11f,gold,false);
                edge.transform.localRotation=Quaternion.Euler(0,0,60*i);
            }
        }
        return Save(obj,name);
    }

    static void CreatePrefabs()
    {
        coin=Pickup("Coin",1,gold,null);
        gem=Pickup("Gem",2,accents[3],Facet());
        ring=Pickup("Ring",1,accents[1],Toroid("Anel",.4f,.058f,20,6));
        var obj=Node("Bola",null);
        var rb=obj.AddComponent<Rigidbody>();
        rb.mass=.86f;
        rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation=RigidbodyInterpolation.Interpolate;
        var collider=obj.AddComponent<SphereCollider>();
        collider.radius=.19f;
        string bouncePath=Root+"Materials/Ressalto.asset";
        var bounce=AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(bouncePath);
        if (bounce==null)
        {
            bounce=new PhysicsMaterial("Ressalto");
            AssetDatabase.CreateAsset(bounce,bouncePath);
        }
        bounce.bounciness=.73f;
        bounce.bounceCombine=PhysicsMaterialCombine.Maximum;
        collider.sharedMaterial=bounce;
        obj.AddComponent<ArenaBall>().body=rb;
        Form("Casca",obj.transform,Vector3.zero,Vector3.one*.38f,accents[0],PrimitiveType.Sphere,false);
        var stripes=Toroid("Riscas da bola",.186f,.008f,24,4);
        Model("Risca A",obj.transform,stripes,navy);
        Model("Risca B",obj.transform,stripes,navy).transform.localRotation=Quaternion.Euler(0,90,0);
        ArenaSportsLook.ApplyBall(obj.transform);
        ball=Save(obj,"Bola");

        obj=Node("Portal",null);
        obj.tag="Portal";
        obj.layer=interactionLayer;
        Box(obj,new Vector3(2.35f,2.5f,.22f),new Vector3(0,1.4f,0));
        var interact=obj.AddComponent<ArenaInteract>();
        var zone=Node("Proximidade",obj.transform);
        Box(zone,new Vector3(5,3,5.2f),new Vector3(0,1,-.6f),true);
        Kinematic(zone);
        zone.AddComponent<ArenaZone>().portal=interact;
        Block("Base",obj.transform,0,.09f,0,2.8f,.18f,.85f,navy,false);
        Block("Poste A",obj.transform,-1.25f,1.45f,0,.25f,2.9f,.38f,accents[0],false);
        Block("Poste B",obj.transform,1.25f,1.45f,0,.25f,2.9f,.38f,accents[0],false);
        Block("Travessa",obj.transform,0,2.83f,0,2.7f,.22f,.38f,accents[0],false);
        Block("Membrana",obj.transform,0,1.42f,.04f,2.22f,2.58f,.10f,panel,false);
        var pulse=Block("Indicador",obj.transform,0,2.86f,-.25f,.52f,.09f,.06f,white,false);
        pulse.AddComponent<Animator>().runtimeAnimatorController=PortalAnimation();
        portal=Save(obj,"Portal");

        obj=Node("Cesto",null);
        obj.tag="Basket";
        var hoop=Model("Aro",obj.transform,Toroid("Aro do cesto",.64f,.045f,24,6),accents[0]);
        hoop.transform.localRotation=Quaternion.Euler(90,0,0);
        for(int i=0;i<12;i++)
        {
            float a=i*Mathf.PI/6;
            var edge=Block("Ripa",obj.transform,Mathf.Cos(a)*.59f,-.33f,Mathf.Sin(a)*.59f,.29f,.63f,.075f,white);
            edge.transform.localRotation=Quaternion.Euler(0,90-a*Mathf.Rad2Deg,0);
        }
        Block("Fundo",obj.transform,0,-.67f,0,1.05f,.08f,1.05f,panel);
        var score=Node("Entrada descendente",obj.transform);
        Box(score,new Vector3(.82f,.20f,.82f),new Vector3(0,-.27f,0),true);
        score.AddComponent<ArenaZone>();
        ArenaSportsLook.ApplyBasket(obj.transform);
        basket=Save(obj,"Cesto");

        obj=Node("Segmento de parede",null);
        obj.tag="Obstacle";
        Block("Painel sólido",obj.transform,0,0,0,1,1,1,panel).tag="Obstacle";
        wallModule=Save(obj,"Segmento de parede");

        obj=Node("Mosaico",null);
        obj.layer=groundLayer;
        var tile=obj.AddComponent<ArenaTile>();
        tile.support=Box(obj,new Vector3(1.97f,.27f,1.97f),new Vector3(0,-.135f,0));
        tile.surface=Block("Placa",obj.transform,0,-.14f,0,1.95f,.28f,1.95f,panel,false).GetComponent<Renderer>();
        tileModule=Save(obj,"Mosaico");
        CreatePlayer();
        CreateSession();
    }
}
