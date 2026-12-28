using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace CentroInnovacion.Editor
{
    public static class IfcVisualPolish
    {
        const string MatDir="Assets/_Project/Art/Models/CentroIFC/Materials";
        [MenuItem("Tools/Centro Innovación/26 Acabados e iluminación IFC")]
        public static void Apply()
        {
            if(Application.isPlaying)return;
            if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=IfcCentreBuilder.ScenePath)
                EditorSceneManager.OpenScene(IfcCentreBuilder.ScenePath);
            var fit=GameObject.Find("Distribucion_por_pisos").transform;
            var old=GameObject.Find("Acabados_IFC");if(old!=null)Object.DestroyImmediate(old);
            var root=new GameObject("Acabados_IFC").transform;
            var graphite=Mat("Grafito_exposicion",new Color(.045f,.052f,.063f),.18f);
            var wood=AssetDatabase.LoadAssetAtPath<Material>(ProjectPaths.Materials+"/Acab_Piso_natural.mat");
            var fabric=AssetDatabase.LoadAssetAtPath<Material>(ProjectPaths.Materials+"/Acab_Acustico.mat");
            var warm=Mat("Luz_lineal_calida",new Color(1,.75f,.43f),.25f);
            warm.EnableKeyword("_EMISSION");warm.SetColor("_EmissionColor",new Color(1,.62f,.28f)*1.4f);
            var darkCeiling=AssetDatabase.LoadAssetAtPath<Material>(ProjectPaths.Materials+"/Acab_Cielo_oscuro.mat");
            // Existing slab geometry is retained. Only underside materials change.
            foreach(var r in GameObject.Find("Edificio_IFC_original").GetComponentsInChildren<MeshRenderer>())
                if(r.name.StartsWith("IfcSlab")&&r.bounds.center.y>-.6f&&r.bounds.center.y<.7f&&r.sharedMaterials.Length==2)
                {var ms=r.sharedMaterials;ms[1]=darkCeiling;r.sharedMaterials=ms;}
            // Freestanding exhibition backing behind the holograms, clear of the IFC columns.
            Box(root,"Fondo galería",new Vector3(12.55f,-2.13f,-9.0f),new Vector3(4.25f,2.82f,.065f),graphite);
            Box(root,"Zócalo luminoso galería",new Vector3(12.55f,-3.40f,-8.95f),new Vector3(4.1f,.025f,.018f),warm);
            Label(root,"EXPLORADORES DEL PACÍFICO",new Vector3(12.55f,-.94f,-8.95f),.025f);
            root.Find("EXPLORADORES DEL PACÍFICO").rotation=Quaternion.Euler(0,180,0);
            // Thin finish above the surveyed slab, no new structural walls or blocked openings.
            Box(root,"Madera cowork",new Vector3(20.55f,.012f,-8.2f),new Vector3(6.4f,.018f,6.4f),wood);
            Box(root,"Alfombra cowork",new Vector3(20.5f,.028f,-8.25f),new Vector3(5.5f,.012f,5.7f),fabric);
            Box(root,"Panel acústico cowork",new Vector3(20.65f,1.35f,-5.18f),new Vector3(5.6f,2.5f,.045f),graphite);
            Label(root,"COWORK · IDEAS EN COMÚN",new Vector3(20.65f,2.35f,-5.22f),.028f);
            Box(root,"Luz indirecta cowork",new Vector3(20.65f,2.62f,-5.25f),new Vector3(5.5f,.024f,.024f),warm);
            // The plant prefab contains a bare trunk; add a stable planter around its base.
            var planter=GameObject.CreatePrimitive(PrimitiveType.Cylinder);planter.name="Macetero cowork";planter.transform.SetParent(root,false);
            planter.transform.position=new Vector3(23.3f,.22f,-10.8f);planter.transform.localScale=new Vector3(.48f,.22f,.48f);planter.GetComponent<Renderer>().sharedMaterial=graphite;
            Object.DestroyImmediate(planter.GetComponent<Collider>());
            var importer=(ModelImporter)AssetImporter.GetAtPath(PropsRealistasBuilder.ModelsDir+"/classic_laptop/classic_laptop.fbx");
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),"classic_laptop_screen"),PropsRealistasBuilder.LaptopScreen());importer.SaveAndReimport();
            // Replace broad unshadowed point fills with controlled downward spots.
            foreach(var l in fit.GetComponentsInChildren<Light>(true))
            {
                if(l.type==LightType.Point && (l.name=="Luz cowork"||l.name=="Luz de ambiente de sala"))
                {l.type=LightType.Spot;l.transform.rotation=Quaternion.Euler(90,0,0);l.spotAngle=105;l.innerSpotAngle=65;l.range=5.2f;l.intensity=3.2f;l.color=new Color(1,.88f,.73f);}
                if(l.transform.position.y<0&&l.type==LightType.Point)l.intensity=Mathf.Min(l.intensity,.8f);
            }
            RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.13f,.15f,.19f);
            var visit=Object.FindAnyObjectByType<IfcVisit>();
            var controller=visit.GetComponent<IfcLighting>();if(controller==null)controller=visit.gameObject.AddComponent<IfcLighting>();
            controller.view=visit.view;controller.lights=fit.GetComponentsInChildren<Light>(true);
            visit.Go(0);
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Logs/IFC");File.WriteAllText("Logs/IFC/visual-polish.txt","Applied: laptop screen remap, gallery backing, cowork finishes, floor-aware lighting.");
        }
        static Material Mat(string name,Color color,float smooth)
        {
            string path=MatDir+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
            m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",smooth);EditorUtility.SetDirty(m);return m;
        }
        static void Box(Transform root,string name,Vector3 p,Vector3 scale,Material mat)
        {var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;o.transform.SetParent(root,false);o.transform.position=p;o.transform.localScale=scale;o.GetComponent<Renderer>().sharedMaterial=mat;Object.DestroyImmediate(o.GetComponent<Collider>());o.isStatic=true;}
        static void Label(Transform root,string text,Vector3 p,float size)
        {var o=new GameObject(text);o.transform.SetParent(root,false);o.transform.position=p;var tm=o.AddComponent<TextMesh>();tm.text=text;tm.fontSize=64;tm.characterSize=size;tm.anchor=TextAnchor.MiddleCenter;tm.color=new Color(.87f,.87f,.79f);CentroInnovacion.Runtime.Texto3D.Aplicar(tm);}
    }
}
