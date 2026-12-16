using CentroInnovacion.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace CentroInnovacion
{
    /// <summary>
    /// Persona de relleno armada con cápsulas articuladas (cabeza, tronco, brazos y piernas), animada por código.
    /// Es un marcador de posición: para cambiarlo por un modelo de Mixamo basta reemplazar este objeto por un prefab
    /// con un componente que reciba el mismo PersonPose (posición, rumbo, 'walk' y actividad).
    /// </summary>
    [NoAutoStaticsCleanup] // id de shader y un bloque reutilizable: válidos entre sesiones de Play
    public class PersonRig : MonoBehaviour
    {
        Transform legL, legR, armL, armR, head, body;
        float h, phase;
        Vector3 lastPos;
        bool hasLast;
        float armLTarget, armRTarget, headTarget, armLNow, armRNow, headNow, bob;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static MaterialPropertyBlock mpb;

        public void Build(PersonLook look, Material baseMat)
        {
            if (mpb == null) mpb = new MaterialPropertyBlock();
            h = look.height;
            float leg = 0.47f * h, torso = 0.30f * h, arm = 0.34f * h, headD = 0.15f * h;

            body = new GameObject("Cuerpo").transform; body.SetParent(transform, false);
            legL = Limb("Pierna I", body, new Vector3(-0.055f * h, leg, 0f), leg, 0.085f * h, PeoplePalette.Pants[look.pants % PeoplePalette.Pants.Length], baseMat);
            legR = Limb("Pierna D", body, new Vector3(0.055f * h, leg, 0f), leg, 0.085f * h, PeoplePalette.Pants[look.pants % PeoplePalette.Pants.Length], baseMat);

            var shirt = PeoplePalette.Shirt[look.shirt % PeoplePalette.Shirt.Length];
            var t = Part("Tronco", PrimitiveType.Capsule, body, new Vector3(0f, leg + torso / 2f, 0f), new Vector3(0.24f * h, torso / 2f, 0.14f * h), shirt, baseMat);
            armL = Limb("Brazo I", body, new Vector3(-0.15f * h, leg + torso - 0.03f * h, 0f), arm, 0.06f * h, shirt, baseMat);
            armR = Limb("Brazo D", body, new Vector3(0.15f * h, leg + torso - 0.03f * h, 0f), arm, 0.06f * h, shirt, baseMat);

            head = new GameObject("Cabeza").transform; head.SetParent(body, false);
            head.localPosition = new Vector3(0f, leg + torso + 0.01f * h, 0f);
            var skin = PeoplePalette.Skin[look.skin % PeoplePalette.Skin.Length];
            var hair = PeoplePalette.Hair[look.hair % PeoplePalette.Hair.Length];
            var shoe = new Color(0.10f, 0.12f, 0.14f);
            foreach (var foot in new[] { legL, legR })
                Part("Calzado", PrimitiveType.Cube, foot, new Vector3(0f, -leg + 0.025f * h, 0.025f * h),
                    new Vector3(0.09f * h, 0.05f * h, 0.15f * h), shoe, baseMat);
            foreach (var hand in new[] { armL, armR })
                Part("Mano", PrimitiveType.Sphere, hand, new Vector3(0f, -arm, 0f),
                    new Vector3(0.052f * h, 0.075f * h, 0.045f * h), skin, baseMat);
            Part("Cráneo", PrimitiveType.Sphere, head, new Vector3(0f, headD * 0.55f, 0f), new Vector3(headD * 0.9f, headD, headD), skin, baseMat);
            Part("Nariz", PrimitiveType.Sphere, head, new Vector3(0f, headD * 0.53f, headD * 0.47f),
                new Vector3(headD * 0.14f, headD * 0.20f, headD * 0.18f), skin, baseMat);
            foreach (float side in new[] { -1f, 1f })
            {
                Part("Ojo", PrimitiveType.Sphere, head, new Vector3(side * headD * 0.19f, headD * 0.66f, headD * 0.44f),
                    new Vector3(headD * 0.065f, headD * 0.065f, headD * 0.045f), shoe, baseMat);
                Part("Oreja", PrimitiveType.Sphere, head, new Vector3(side * headD * 0.44f, headD * 0.53f, 0f),
                    new Vector3(headD * 0.16f, headD * 0.25f, headD * 0.16f), skin, baseMat);
            }
            if (look.adult)
            {
                Part("Cordón credencial", PrimitiveType.Cube, body, new Vector3(0f, leg + torso * 0.72f, 0.075f * h),
                    new Vector3(0.012f * h, 0.12f * h, 0.008f * h), new Color(0.12f, 0.48f, 0.52f), baseMat);
                Part("Credencial", PrimitiveType.Cube, body, new Vector3(0f, leg + torso * 0.48f, 0.08f * h),
                    new Vector3(0.055f * h, 0.075f * h, 0.008f * h), new Color(0.93f, 0.93f, 0.88f), baseMat);
            }
            Part("Cuello", PrimitiveType.Cylinder, body, new Vector3(0f, leg + torso, 0f), new Vector3(0.05f * h, 0.02f * h, 0.05f * h), skin, baseMat);
            switch (look.hairStyle % 4)
            {
                case 0: Part("Pelo corto", PrimitiveType.Sphere, head, new Vector3(0f, headD * 0.68f, -0.01f * h), new Vector3(headD * 0.96f, headD * 0.78f, headD * 1.04f), hair, baseMat); break;
                case 1:
                    Part("Pelo largo", PrimitiveType.Sphere, head, new Vector3(0f, headD * 0.68f, -0.01f * h), new Vector3(headD * 0.96f, headD * 0.78f, headD * 1.04f), hair, baseMat);
                    Part("Melena", PrimitiveType.Capsule, head, new Vector3(0f, headD * 0.05f, -headD * 0.38f), new Vector3(headD * 0.8f, headD * 0.75f, headD * 0.3f), hair, baseMat); break;
                case 2:
                    Part("Pelo", PrimitiveType.Sphere, head, new Vector3(0f, headD * 0.66f, -0.01f * h), new Vector3(headD * 0.96f, headD * 0.74f, headD * 1.02f), hair, baseMat);
                    Part("Moño", PrimitiveType.Sphere, head, new Vector3(0f, headD * 1.18f, -headD * 0.2f), Vector3.one * headD * 0.38f, hair, baseMat); break;
                default: Part("Pelo al ras", PrimitiveType.Sphere, head, new Vector3(0f, headD * 0.7f, 0f), new Vector3(headD * 0.93f, headD * 0.7f, headD * 1.0f), hair * 0.8f, baseMat); break;
            }
            foreach (var c in GetComponentsInChildren<Collider>()) Destroy(c);   // la gente de relleno no bloquea toques ni NavMesh
        }

        Transform Limb(string name, Transform parent, Vector3 pivotLocal, float length, float thickness, Color color, Material mat)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = pivotLocal;
            Part("Forma", PrimitiveType.Capsule, pivot, new Vector3(0f, -length / 2f, 0f), new Vector3(thickness, length / 2f, thickness), color, mat);
            return pivot;
        }

        Transform Part(string name, PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color color, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mpb.SetColor(BaseColor, color);
            r.SetPropertyBlock(mpb);
            return go.transform;
        }

        /// <summary>Coloca y anima a la persona. dt ya viene escalado por el modo calmo.</summary>
        public void Apply(PersonPose pose, float dt, float time)
        {
            var pos = LayoutSpace.ToWorld(pose.x, pose.z);
            float hr = pose.headingDeg * Mathf.Deg2Rad;
            var dir = new Vector3(Mathf.Cos(hr), 0f, -Mathf.Sin(hr));   // planta -> mundo (Z invertida)
            transform.position = pos;
            if (dir.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(dir);

            float speed = 0f;
            if (hasLast && dt > 1e-4f) speed = Mathf.Min(2.5f, (pos - lastPos).magnitude / dt);
            lastPos = pos; hasLast = true;

            // Marcha: la cadencia sigue la velocidad real (una zancada = 0,7 de la altura de la pierna... aprox. 0,45 h por paso).
            phase += speed / Mathf.Max(0.3f, 0.45f * h) * Mathf.PI * dt;
            float walk = Mathf.Clamp01(speed / 0.5f) * pose.walk;
            float swing = 28f * walk, armSwing = 22f * walk;
            legL.localRotation = Quaternion.Euler(Mathf.Sin(phase) * swing, 0f, 0f);
            legR.localRotation = Quaternion.Euler(-Mathf.Sin(phase) * swing, 0f, 0f);
            bob = Mathf.Abs(Mathf.Sin(phase)) * 0.02f * h * walk;
            float breath = Mathf.Sin(time * 1.5f) * 0.002f * h * (1f - walk);
            body.localPosition = new Vector3(0f, bob + breath, 0f);

            // Actividad: brazos y cabeza van hacia su meta con suavizado (nunca saltan).
            float aL = Mathf.Sin(phase) * armSwing, aR = -Mathf.Sin(phase) * armSwing, hd = 0f;
            float slow = Mathf.Sin(time * 2f * Mathf.PI * 0.8f);   // 0,8 Hz
            switch (pose.activity)
            {
                case Activity.Idle: aL = 4f * slow; aR = -4f * slow; break;
                case Activity.Wave: aR = 150f + 18f * Mathf.Sin(time * 2f * Mathf.PI * 1.2f); aL = 4f; break;
                case Activity.Point: aR = 85f; aL = 5f; hd = 0f; break;
                case Activity.Tinker: aL = 55f + 8f * slow; aR = 55f - 8f * slow; hd = 12f; break;
                case Activity.LookUp: aL = 4f; aR = 4f; hd = -35f; break;
                case Activity.Cheer: aL = 155f + 10f * slow; aR = 155f - 10f * slow; break;
                case Activity.Hold: aL = 60f; aR = 60f; break;
            }
            armLTarget = aL; armRTarget = aR; headTarget = hd;
            float k = 1f - Mathf.Exp(-6f * Mathf.Max(dt, 0.0001f));
            armLNow = Mathf.Lerp(armLNow, armLTarget, k); armRNow = Mathf.Lerp(armRNow, armRTarget, k); headNow = Mathf.Lerp(headNow, headTarget, k);
            armL.localRotation = Quaternion.Euler(-armLNow, 0f, 4f);
            armR.localRotation = Quaternion.Euler(-armRNow, 0f, -4f);
            head.localRotation = Quaternion.Euler(headNow, Mathf.Sin(time * 0.43f) * 7f * (1f - walk), 0f);
        }
    }
}
