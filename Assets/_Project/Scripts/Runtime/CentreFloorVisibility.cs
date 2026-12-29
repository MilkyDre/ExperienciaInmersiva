using UnityEngine;

namespace CentroInnovacion
{
    // Only wholly separated floor contents are culled. Spanning walls/slabs stay visible.
    public class CentreFloorVisibility : MonoBehaviour
    {
        public Camera view;
        public Renderer[] lower, upper;
        [Tooltip("Arma las listas al partir segun la altura de cada objeto (Centro_Planos).")] public bool collect;
        bool initialized, wasLower;
        void Awake()
        {
            if(!collect)return;
            var below=new System.Collections.Generic.List<Renderer>();var above=new System.Collections.Generic.List<Renderer>();
            foreach(var r in FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                var b=r.bounds;
                if(b.max.y<-.30f)below.Add(r);else if(b.min.y>.02f)above.Add(r);
            }
            lower=below.ToArray();upper=above.ToArray();
        }
        void LateUpdate()
        {
            if(view==null)return;
            bool below=view.transform.position.y<-.25f;
            if(initialized&&below==wasLower)return;
            initialized=true;wasLower=below;
            Set(lower,!below);Set(upper,below);
        }
        static void Set(Renderer[] list,bool hide){if(list!=null)foreach(var r in list)if(r!=null)r.forceRenderingOff=hide;}
        void OnDisable(){Set(lower,false);Set(upper,false);initialized=false;}
    }
}
