using UnityEngine;

namespace CentroInnovacion
{
    // Only wholly separated floor contents are culled. Spanning walls/slabs stay visible.
    public class CentreFloorVisibility : MonoBehaviour
    {
        public Camera view;
        public Renderer[] lower, upper;
        bool initialized, wasLower;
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
