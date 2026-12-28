using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace CentroInnovacion
{
    /// <summary>
    /// Rueda del timón táctil (UI Toolkit, Painter2D). Un dedo la agarra y la gira; emite el cambio de ángulo en grados.
    /// El ángulo mostrado lo manda ShipHelmController (límites y vuelta al centro viven en Core/HelmModel).
    /// </summary>
    public class HelmWheel : VisualElement
    {
        public event Action Grabbed, Released;
        public event Action<float> Dragged;

        readonly float size;
        float angle;
        int pointer = -1;
        float lastAngle;

        public HelmWheel(float size)
        {
            this.size = size;
            style.width = size; style.height = size;
            pickingMode = PickingMode.Position;
            generateVisualContent += OnGenerate;
            RegisterCallback<PointerDownEvent>(OnDown);
            RegisterCallback<PointerMoveEvent>(OnMove);
            RegisterCallback<PointerUpEvent>(OnUp);
            RegisterCallback<PointerCaptureOutEvent>(OnCaptureOut);
        }

        public void SetAngle(float degrees)
        {
            if (Mathf.Approximately(angle, degrees)) return;
            angle = degrees;
            MarkDirtyRepaint();
        }

        float PointerAngle(Vector2 local)
        {
            var v = local - new Vector2(size / 2f, size / 2f);
            return Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;   // Y de pantalla va hacia abajo: crece en sentido horario
        }

        void OnDown(PointerDownEvent e)
        {
            if (pointer >= 0) return;
            pointer = e.pointerId;
            this.CapturePointer(pointer);
            lastAngle = PointerAngle(e.localPosition);
            if (Grabbed != null) Grabbed();
            e.StopPropagation();
        }

        void OnMove(PointerMoveEvent e)
        {
            if (e.pointerId != pointer) return;
            Vector2 v = (Vector2)e.localPosition - new Vector2(size / 2f, size / 2f);
            if (v.magnitude < size * 0.12f) return;   // muy cerca del centro el ángulo es inestable
            float a = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
            float d = Mathf.DeltaAngle(lastAngle, a);
            lastAngle = a;
            if (Mathf.Abs(d) > 0.01f && Dragged != null) Dragged(d);
            e.StopPropagation();
        }

        void OnUp(PointerUpEvent e)
        {
            if (e.pointerId != pointer) return;
            this.ReleasePointer(pointer);
            Finish();
            e.StopPropagation();
        }

        void OnCaptureOut(PointerCaptureOutEvent e)
        {
            if (pointer >= 0 && e.pointerId == pointer) Finish();
        }

        void Finish()
        {
            pointer = -1;
            if (Released != null) Released();
        }

        static Vector2 Polar(Vector2 c, float r, float deg)
        {
            float a = deg * Mathf.Deg2Rad;
            return c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
        }

        static void Circle(Painter2D p, Vector2 c, float r)
        {
            p.BeginPath();
            for (int i = 0; i <= 48; i++)
            {
                var pt = Polar(c, r, i * 7.5f);
                if (i == 0) p.MoveTo(pt); else p.LineTo(pt);
            }
            p.ClosePath();
        }

        void OnGenerate(MeshGenerationContext mgc)
        {
            var p = mgc.painter2D;
            var c = new Vector2(size / 2f, size / 2f);
            float rim = size * 0.36f;

            // Fondo.
            Circle(p, c, size * 0.495f); p.fillColor = new Color32(8, 20, 28, 150); p.Fill();

            // Aro de madera y borde interior.
            Circle(p, c, rim); p.strokeColor = new Color32(168, 112, 54, 255); p.lineWidth = size * 0.07f; p.Stroke();
            Circle(p, c, rim - size * 0.045f); p.strokeColor = new Color32(104, 66, 30, 255); p.lineWidth = size * 0.012f; p.Stroke();

            // Ocho rayos con empuñadura; el primero en ámbar para ver cuánto ha girado la rueda.
            for (int i = 0; i < 8; i++)
            {
                float a = angle - 90f + i * 45f;
                p.strokeColor = i == 0 ? new Color32(224, 168, 28, 255) : new Color32(168, 112, 54, 255);
                p.lineWidth = size * 0.035f;
                p.BeginPath(); p.MoveTo(Polar(c, size * 0.04f, a)); p.LineTo(Polar(c, rim + size * 0.1f, a)); p.Stroke();
                Circle(p, Polar(c, rim + size * 0.115f, a), size * 0.028f);
                p.fillColor = i == 0 ? new Color32(224, 168, 28, 255) : new Color32(120, 78, 36, 255); p.Fill();
            }

            // Eje.
            Circle(p, c, size * 0.07f); p.fillColor = new Color32(214, 170, 74, 255); p.Fill();
            p.strokeColor = new Color32(70, 44, 20, 255); p.lineWidth = size * 0.008f; p.Stroke();

            // Marca fija arriba (rueda al centro) para saber dónde está el "recto".
            p.fillColor = new Color32(255, 255, 255, 230);
            p.BeginPath();
            p.MoveTo(new Vector2(c.x, size * 0.125f));
            p.LineTo(new Vector2(c.x - size * 0.035f, size * 0.055f));
            p.LineTo(new Vector2(c.x + size * 0.035f, size * 0.055f));
            p.ClosePath(); p.Fill();
        }
    }
}
