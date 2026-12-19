using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static partial class ArenaBuilder
{
    static Sprite[] icons;
    static void CreateIcons()
    {
        const int resolution=128;
        const int samplesPerAxis=8;
        const int sampleCount=samplesPerAxis*samplesPerAxis;
        string[] names={"Moeda","Gema","Relógio","Vidas","Cesto","Anel","Abertura","Fenda","Grelha"};
        icons=new Sprite[names.Length];
        for (int i=0;i<names.Length;i++)
        {
            string path=Root+"Textures/"+names[i]+".png";
            var texture=new Texture2D(resolution,resolution,TextureFormat.RGBA32,false);
            var pixels=new Color32[resolution*resolution];
            for(int y=0;y<resolution;y++)
            for(int x=0;x<resolution;x++)
            {
                int covered=0;
                for(int sampleY=0;sampleY<samplesPerAxis;sampleY++)
                for(int sampleX=0;sampleX<samplesPerAxis;sampleX++)
                {
                    float a=2*(x+(sampleX+.5f)/samplesPerAxis)/resolution-1;
                    float b=2*(y+(sampleY+.5f)/samplesPerAxis)/resolution-1;
                    if(IconContains(i,a,b)) covered++;
                }
                byte alpha=(byte)((covered*255+sampleCount/2)/sampleCount);
                pixels[y*resolution+x]=new Color32(255,255,255,alpha);
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(path,texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;
            importer.spriteImportMode=SpriteImportMode.Single;
            importer.alphaIsTransparency=true;
            importer.mipmapEnabled=true;
            importer.filterMode=FilterMode.Trilinear;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            icons[i]=AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }

    static bool IconContains(int index,float a,float b)
    {
        float left=Mathf.Abs(a), height=Mathf.Abs(b);
        float radius=new Vector2(a,b).magnitude;
        return index switch
        {
            0 => (radius>.64f && radius<.86f) || (left<.12f && height<.43f),
            1 => left+height<.85f && (left+height>.68f || left<.1f || height<.09f),
            2 => (radius>.64f && radius<.83f) || (left<.09f && b>-.06f && b<.52f) ||
                 (height<.08f && a>0 && a<.4f),
            3 => (height<.41f && left+height*.7f<.61f && b<.16f) || new Vector2(left-.26f,b-.18f).magnitude<.32f,
            4 => (b>.38f && b<.56f && left<.85f) || (b>-.58f && b<.4f &&
                 (Mathf.Abs(left-(.34f+.29f*b))<.1f || (b<-.4f && left<.27f))),
            5 => radius>.56f && radius<.85f,
            6 => (height<.72f && Mathf.Abs(left-.64f)<.12f) || (left<.62f && Mathf.Abs(b-.62f)<.1f),
            7 => left<.77f && height<.77f && (left>.6f || height>.6f || Mathf.Abs(a-.18f*Mathf.Sin(b*8)-b*.2f)<.085f),
            _ => left<.78f && height<.78f && (left>.58f || height>.58f || left<.095f || height<.095f)
        };
    }

    static void Icon(string name, Transform parent,Vector2 anchor,Vector2 position,float size,int index, Color color)
    {
        var image=Rect(name,parent,anchor,position,Vector2.one*size).gameObject.AddComponent<Image>();
        image.sprite=icons[index];
        image.color=color;
        image.raycastTarget=false;
    }
}
