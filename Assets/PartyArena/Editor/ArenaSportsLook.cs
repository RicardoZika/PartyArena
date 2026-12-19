using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class ArenaSportsLook
{
    const string Root = "Assets/PartyArena/";
    const string Surfaces = Root + "Textures/Superficies/";

    [MenuItem("Party Arena/Aplicar acabamento desportivo")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Aplica os materiais fora do Play Mode.");

        var rubber = MaterialAsset("Borracha de basquetebol", "BorrachaBola", new Color(1,.87f,.72f), .06f, .45f, .4f, new Vector2(2,1));
        MaterialAsset("Rede de nylon", "NylonCesto", new Color(1,.97f,.87f), .02f, .37f, .28f, Vector2.one);
        MaterialAsset("Aro em aço laranja", "AcoPintado", new Color(1,.42f,.13f), .4f, .48f, .25f, Vector2.one*2);
        foreach (int i in new[]{1,2,3,4,5})
        {
            var mat=AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/Acento "+i+".mat");
            SetMaps(mat,"AcoPintado", .16f, Vector2.one*2);
        }

        var sphere = Sphere();
        Net();
        EditPrefab("Bola", obj => ApplyBall(obj.transform));
        EditPrefab("Cesto", obj => ApplyBasket(obj.transform));
        var active = SceneManager.GetActiveScene();
        try
        {
            foreach (string name in ArenaGame.Scenes)
            {
                string path=Root+"Scenes/"+name+".unity";
                var scene=SceneManager.GetSceneByPath(path);
                bool openedHere=!scene.isLoaded;
                if (openedHere) scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
                if (scene.isDirty)
                    throw new InvalidOperationException("Guarda as alterações à cena "+name+" antes de aplicar o acabamento.");
                foreach (var obj in scene.GetRootGameObjects())
                {
                    foreach (var camera in obj.GetComponentsInChildren<Camera>(true))
                        ApplyCamera(camera);
                    foreach (var item in obj.GetComponentsInChildren<MeshRenderer>(true))
                        if (item.name=="Bola no suporte")
                        {
                            item.sharedMaterial=rubber;
                            item.GetComponent<MeshFilter>().sharedMesh=sphere;
                        }
                }
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                if (openedHere) EditorSceneManager.CloseScene(scene,true);
            }
        }
        finally { if(active.isLoaded) EditorSceneManager.SetActiveScene(active); }
        AssetDatabase.SaveAssets();
    }

    static void EditPrefab(string name, Action<GameObject> edit)
    {
        string path=Root+"Prefabs/"+name+".prefab";
        var root=PrefabUtility.LoadPrefabContents(path);
        try { edit(root); PrefabUtility.SaveAsPrefabAsset(root,path); }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    public static void ApplyCamera(Camera camera)
    {
        var data=camera.GetUniversalAdditionalCameraData();
        data.renderPostProcessing=true;
        camera.allowMSAA=true;
        data.antialiasing=AntialiasingMode.None;
    }

    public static void ApplyBall(Transform root) => ApplyRubber(root.Find("Casca").gameObject);

    public static void ApplyRubber(GameObject obj)
    {
        var material=AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/Borracha de basquetebol.mat");
        var sphere=AssetDatabase.LoadAssetAtPath<Mesh>(Root+"Models/Esfera suave.asset");
        if(material==null || sphere==null) return;
        obj.GetComponent<MeshRenderer>().sharedMaterial=material;
        obj.GetComponent<MeshFilter>().sharedMesh=sphere;
    }

    public static void ApplyBasket(Transform root)
    {
        var net=AssetDatabase.LoadAssetAtPath<Mesh>(Root+"Models/Rede entrelaçada.asset");
        var cord=AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/Rede de nylon.mat");
        var hoop=AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/Aro em aço laranja.mat");
        if(net==null || cord==null || hoop==null) return;
        root.Find("Aro").GetComponent<MeshRenderer>().sharedMaterial=hoop;
        foreach(Transform child in root)
            if(child.name=="Ripa") child.GetComponent<MeshRenderer>().enabled=false;
        root.Find("Fundo").GetComponent<MeshRenderer>().sharedMaterial=cord;
        var surface=root.Find("Rede de nylon");
        if(surface==null)
        {
            surface=new GameObject("Rede de nylon",typeof(MeshFilter),typeof(MeshRenderer)).transform;
            surface.SetParent(root,false);
        }
        surface.GetComponent<MeshFilter>().sharedMesh=net;
        surface.GetComponent<MeshRenderer>().sharedMaterial=cord;
    }

    static Material MaterialAsset(string name,string texture,Color tint,float metallic,float smoothness,float strength,Vector2 repeats)
    {
        string path=Root+"Materials/"+name+".mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(material==null)
        {
            material=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material,path);
        }
        material.color=tint;
        material.SetFloat("_Metallic",metallic);
        material.SetFloat("_Smoothness",smoothness);
        SetMaps(material,texture,strength,repeats);
        return material;
    }

    static void SetMaps(Material material,string name,float strength,Vector2 repeats)
    {
        material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Surfaces+name+".png"));
        material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Surfaces+name+"_Normal.png"));
        material.SetTextureScale("_BaseMap",repeats);
        material.SetFloat("_BumpScale",strength);
        material.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(material);
    }

    static Mesh StoreMesh(string name,List<Vector3> positions,List<Vector2> uvs,List<int> triangles,List<Vector3> normals=null)
    {
        string path=Root+"Models/"+name+".asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(mesh==null){mesh=new Mesh{name=name};AssetDatabase.CreateAsset(mesh,path);}
        mesh.Clear();
        mesh.SetVertices(positions);
        mesh.SetUVs(0,uvs);
        mesh.SetTriangles(triangles,0);
        if(normals==null) mesh.RecalculateNormals();
        else mesh.SetNormals(normals);
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    static Mesh Sphere()
    {
        const int slices=64, rings=32;
        var positions=new List<Vector3>();
        var normals=new List<Vector3>();
        var uvs=new List<Vector2>();
        var indices=new List<int>();
        for(int y=0;y<=rings;y++)
        for(int x=0;x<=slices;x++)
        {
            float u=(float)x/slices, v=(float)y/rings;
            float angle=u*2*Mathf.PI, latitude=v*Mathf.PI;
            var normal=new Vector3(Mathf.Sin(latitude)*Mathf.Cos(angle),-Mathf.Cos(latitude),
                Mathf.Sin(latitude)*Mathf.Sin(angle));
            normals.Add(normal);
            positions.Add(normal*.5f);
            uvs.Add(new Vector2(u,v));
        }
        for(int y=0;y<rings;y++)
        for(int x=0;x<slices;x++)
        {
            int i=y*(slices+1)+x, upper=i+slices+1;
            if(y>0) indices.AddRange(new[]{i,upper,i+1});
            if(y<rings-1) indices.AddRange(new[]{i+1,upper,upper+1});
        }
        return StoreMesh("Esfera suave",positions,uvs,indices,normals);
    }

    static Mesh Net()
    {
        const int loops=20, sides=7;
        var vertices=new List<Vector3>();
        var uv=new List<Vector2>();
        var triangles=new List<int>();
        for(int i=0;i<loops;i++)
        foreach(int handedness in new[]{-1,1})
        {
            var a=Point(i,.617f,-.033f);
            var b=Point(i+handedness*.5f,.535f,-.32f);
            var c=Point(i+handedness,.466f,-.625f);
            Tube(a,b);
            Tube(b,c);
        }
        for(int i=0;i<loops;i++)
            Tube(Point(i,.466f,-.625f),Point(i+1,.466f,-.625f));

        return StoreMesh("Rede entrelaçada",vertices,uv,triangles);

        Vector3 Point(float index,float radius,float y)
        {
            float theta=index*2*Mathf.PI/loops;
            return new Vector3(radius*Mathf.Cos(theta),y,radius*Mathf.Sin(theta));
        }

        void Tube(Vector3 start,Vector3 end)
        {
            int first=vertices.Count;
            var axis=(end-start).normalized;
            var side=Vector3.Cross(axis,Vector3.up).normalized;
            var up=Vector3.Cross(axis,side);
            for(int row=0;row<2;row++)
            for(int j=0;j<=sides;j++)
            {
                float u=(float)j/sides, a=u*Mathf.PI*2;
                var offset=(side*Mathf.Cos(a)+up*Mathf.Sin(a))*.012f;
                vertices.Add((row==0?start:end)+offset);
                uv.Add(new Vector2(u,row*4));
            }
            for(int j=0;j<sides;j++)
            {
                int i=first+j, next=i+sides+1;
                triangles.AddRange(new[]{i,i+1,next,next,i+1,next+1});
            }
        }
    }
}
