using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace CentroInnovacion.Editor
{
    public static class CentreDetailPass
    {
        const string Folder="Assets/_Project/Art/CentreDetail";
        static Transform root;
        static Material metal,wood,linen,paper,light;
        [MenuItem("Tools/Centro Innovación/28 Mejorar detalle y rendimiento Centro Tour")]
        public static void Apply()
        {
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(Application.isPlaying||scene.name!="Centro_Tour")throw new InvalidOperationException("Abrir Centro_Tour fuera de Play.");
            Directory.CreateDirectory("Logs/CentreDetail");
            if(!File.Exists("Logs/CentreDetail/Centro_Tour_antes.unity"))File.Copy(scene.path,"Logs/CentreDetail/Centro_Tour_antes.unity");
            Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
            var previous=GameObject.Find("Detalle_arquitectonico");if(previous!=null)Object.DestroyImmediate(previous);
            root=new GameObject("Detalle_arquitectonico").transform;
            metal=Mat("Acero grafito",new Color(.055f,.062f,.067f),.42f,.65f);
            wood=Mat("Roble",new Color(.65f,.47f,.29f),.28f,0);
            var source=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Acab_Piso_natural.mat");
            if(source!=null&&source.HasProperty("_BaseMap"))wood.SetTexture("_BaseMap",source.GetTexture("_BaseMap"));
            linen=Mat("Ceramica arena",new Color(.64f,.59f,.50f),.18f,0);
            paper=Mat("Papel marfil",new Color(.87f,.86f,.80f),.08f,0);
            light=Mat("Difusor 3500K",new Color(1,.87f,.65f),.25f,0);light.EnableKeyword("_EMISSION");light.SetColor("_EmissionColor",new Color(1,.77f,.44f)*1.1f);
            // Slim suspended fittings replace broad luminous panels on the upper floor.
            foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                if(r.bounds.center.y>2.5f&&r.sharedMaterial!=null&&r.sharedMaterial.name.Contains("Led_techo"))r.enabled=false;
            foreach(var p in new[]{new Vector3(10,2.78f,-7.6f),new Vector3(14,2.78f,-7.6f),new Vector3(11.8f,2.78f,-11.6f),new Vector3(18,2.78f,-2.3f),new Vector3(21.5f,2.78f,-2.3f),new Vector3(29,3.23f,-3.4f),new Vector3(33,3.23f,-3.4f),new Vector3(29,3.23f,-11.6f),new Vector3(33,3.23f,-11.6f)})Pendant(p);
            // Planters at room edges, away from existing tour anchors and circulation.
            Plant(new Vector3(16.1f,0,-.9f),1.35f);Plant(new Vector3(23.7f,0,-.9f),1.5f);
            Plant(new Vector3(10.0f,0,-13.0f),1.15f);Plant(new Vector3(26.6f,.6f,-1.0f),1.3f);
            Plant(new Vector3(35.0f,.6f,-1.0f),1.2f);Plant(new Vector3(6.2f,0,-7.7f),1.3f);
            // Add useful desk details to existing tables instead of obstructing aisles with new desks.
            int desks=0;
            var tags=Object.FindObjectsByType<PropTag>(FindObjectsSortMode.None);
            foreach(var tag in tags)
            {
                if(tag.transform.position.y<-.1f||!(tag.kind.Contains("mesa")||tag.kind=="puesto_juego"))continue;
                var rs=tag.GetComponentsInChildren<MeshRenderer>();if(rs.Length==0)continue;
                var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
                // Tagged models with integrated tall monitors are excluded: their bounds aren't a tabletop.
                if(b.max.y>1.8f||b.size.x<.65f||b.size.z<.4f)continue;
                DeskObjects(new Vector3(b.center.x-.18f,b.max.y+.012f,b.center.z),desks++);
            }
            // Compact collaboration bench against the cowork end wall.
            Box("Banco roble",new Vector3(15.3f,.44f,-2.2f),new Vector3(.48f,.07f,1.55f),wood);
            foreach(float z in new[]{-2.78f,-1.62f})Box("Pata banco",new Vector3(15.3f,.21f,z),new Vector3(.36f,.42f,.045f),metal);
            Box("Cojin tejido",new Vector3(15.3f,.51f,-2.2f),new Vector3(.43f,.07f,1.45f),linen);
            // Wall plinths give rooms a finished junction; no extra collision geometry.
            foreach(var p in new[]{new Vector3(19.8f,.08f,-.38f),new Vector3(11.8f,.08f,-13.42f),new Vector3(31.0f,.68f,-13.42f)})
                Box("Zocalo grafito",p,new Vector3(p.x>25?8:4,.14f,.025f),metal);
            var camera=Object.FindAnyObjectByType<TourCameraRig>().cam;
            var visibility=camera.GetComponent<CentreFloorVisibility>();if(visibility==null)visibility=camera.gameObject.AddComponent<CentreFloorVisibility>();
            visibility.view=camera;
            var renderers=Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r=>r.enabled&&!(r is ParticleSystemRenderer)).ToArray();
            visibility.lower=renderers.Where(r=>r.bounds.max.y<-.30f).ToArray();
            visibility.upper=renderers.Where(r=>r.bounds.min.y>.02f).ToArray();
            // Only static decoration is batched; animated exhibits and interaction meshes remain independent.
            // Static flags allow the player build to batch these objects without transient editor meshes.
            foreach(var m in new[]{metal,wood,linen,paper,light})EditorUtility.SetDirty(m);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            File.WriteAllText("Logs/CentreDetail/aplicado.txt",DateTime.Now.ToString("s")+"\nLuminarias lineales, seis plantas, banco, zocalos, detalles sobre "+desks+" mesas.\nCulling: "+visibility.lower.Length+" inferiores / "+visibility.upper.Length+" superiores. Seis luces cercanas, una sombra local.\n");
            Debug.Log("[CentreDetail] Aplicado y guardado.");
        }
        static Material Mat(string name,Color c,float smooth,float metallic){string path=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}m.SetColor("_BaseColor",c);m.SetFloat("_Smoothness",smooth);m.SetFloat("_Metallic",metallic);m.enableInstancing=true;return m;}
        static GameObject Box(string name,Vector3 pos,Vector3 size,Material m){var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;o.transform.SetParent(root,false);o.transform.position=pos;o.transform.localScale=size;o.GetComponent<Renderer>().sharedMaterial=m;Object.DestroyImmediate(o.GetComponent<Collider>());o.isStatic=true;return o;}
        static void Pendant(Vector3 p){Box("Perfil suspendido",p,new Vector3(2.1f,.075f,.085f),metal);Box("Difusor opal",p+Vector3.down*.042f,new Vector3(2.02f,.012f,.064f),light);foreach(float x in new[]{-.82f,.82f})Box("Cable suspension",p+new Vector3(x,.17f,0),new Vector3(.006f,.28f,.006f),metal);}
        static void Plant(Vector3 p,float height)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PropsRealistas/potted_plant_02.prefab");if(prefab==null)return;
            var o=(GameObject)PrefabUtility.InstantiatePrefab(prefab);o.transform.SetParent(root,false);o.transform.position=p;
            var rs=o.GetComponentsInChildren<Renderer>();if(rs.Length==0)return;var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
            o.transform.localScale*=height/Mathf.Max(.1f,b.size.y);b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);o.transform.position+=new Vector3(p.x-b.center.x,p.y-b.min.y,p.z-b.center.z);
            foreach(var c in o.GetComponentsInChildren<Collider>())Object.DestroyImmediate(c);
            foreach(var r in rs){r.shadowCastingMode=ShadowCastingMode.Off;r.gameObject.isStatic=true;}
        }
        static void DeskObjects(Vector3 p,int index){Box("Cuaderno de trabajo",p+Vector3.up*.015f,new Vector3(.20f,.025f,.28f),linen);Box("Hojas",p+Vector3.up*.030f,new Vector3(.19f,.006f,.265f),paper);Box("Lapiz",p+new Vector3(.14f,.018f,0),new Vector3(.009f,.009f,.17f),metal);var o=GameObject.CreatePrimitive(PrimitiveType.Cylinder);o.name="Vaso ceramica";o.transform.SetParent(root,false);o.transform.position=p+new Vector3(-.18f,.05f,.09f);o.transform.localScale=new Vector3(.075f,.05f,.075f);o.GetComponent<Renderer>().sharedMaterial=linen;Object.DestroyImmediate(o.GetComponent<Collider>());o.isStatic=true;}
    }
}
