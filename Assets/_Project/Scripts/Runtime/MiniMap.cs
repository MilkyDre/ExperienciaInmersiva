using System;
using CentroInnovacion.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace CentroInnovacion
{
    /// <summary>
    /// Minimapa con la planta (norte arriba, Aldunate a la izquierda). Se dibuja con Painter2D.
    /// Tocar una sala del recorrido pide saltar a ella; la geometría está en Core/MiniMapView.
    /// </summary>
    public class MiniMap : VisualElement
    {
        public event Action<int> StopTapped;

        readonly LayoutDto layoutData;
        readonly TourPath path;
        readonly MiniMapView view;
        float playerX, playerZ, playerYaw;
        int currentRoom = -1;
        int playerFloor, shownFloor;
        readonly System.Collections.Generic.Dictionary<Label, int> labelFloor = new System.Collections.Generic.Dictionary<Label, int>();

        /// <summary>Piso dibujado (0 = centro de un solo piso).</summary>
        public int Floor { get { return shownFloor; } }

        public MiniMap(LayoutDto layout, TourPath path, float width, float height)
        {
            layoutData = layout; this.path = path;
            style.width = width; style.height = height;
            view = MiniMapView.Fit(layout.shell.lengthX, layout.shell.widthZ, width, height, 6f);
            generateVisualContent += OnGenerate;
            RegisterCallback<PointerDownEvent>(OnPointerDown);

            foreach (var s in path.stops)
            {
                var room = layout.rooms.Find(r => r.id == s.roomId);
                var label = new Label(s.roomId.ToString());
                label.AddToClassList("minimap-label");
                if (room.lighting == Lighting.Dark || room.lighting == Lighting.Semidark) label.AddToClassList("minimap-label-dark");
                label.pickingMode = PickingMode.Ignore;
                label.style.left = view.PxX(s.x) - 45f;
                label.style.top = view.PxY(s.z) - 24f;
                labelFloor[label] = s.floor;
                Add(label);
            }
            if (layout.MultiFloor) ShowFloor(layout.floors[0].id);
        }

        /// <summary>yawDegrees: giro de la cámara en el mundo de Unity.</summary>
        public void SetPlayer(float planX, float planZ, float yawDegrees, int roomId, int floor = 0)
        {
            if (floor != playerFloor) { playerFloor = floor; ShowFloor(floor); }   // al cambiar de piso, el mapa lo sigue
            playerX = planX; playerZ = planZ; playerYaw = yawDegrees; currentRoom = roomId;
            MarkDirtyRepaint();
        }

        public void ShowFloor(int floor)
        {
            shownFloor = floor;
            foreach (var kv in labelFloor) kv.Key.style.display = kv.Value == 0 || kv.Value == floor ? DisplayStyle.Flex : DisplayStyle.None;
            MarkDirtyRepaint();
        }

        bool Shown(int floor) { return shownFloor == 0 || floor == 0 || floor == shownFloor; }

        void OnPointerDown(PointerDownEvent e)
        {
            int stop = view.StopAt(layoutData, path, e.localPosition.x, e.localPosition.y, shownFloor);
            if (stop >= 0 && StopTapped != null) StopTapped(stop);
            e.StopPropagation();
        }

        static Color Fill(RoomDto r)
        {
            if (r.kind != RoomKind.Route) return new Color32(150, 135, 115, 150);
            switch (r.lighting)
            {
                case Lighting.Dark: return new Color32(43, 54, 64, 255);
                case Lighting.Semidark: return new Color32(110, 125, 135, 255);
                case Lighting.Natural: return new Color32(232, 225, 200, 255);
                case Lighting.Passage: return new Color32(184, 201, 154, 255);
                default: return new Color32(200, 210, 215, 255);
            }
        }

        void Rect(Painter2D p, RectDto q)
        {
            p.BeginPath();
            p.MoveTo(new Vector2(view.PxX(q.x0), view.PxY(q.z0)));
            p.LineTo(new Vector2(view.PxX(q.x1), view.PxY(q.z0)));
            p.LineTo(new Vector2(view.PxX(q.x1), view.PxY(q.z1)));
            p.LineTo(new Vector2(view.PxX(q.x0), view.PxY(q.z1)));
            p.ClosePath();
        }

        void OnGenerate(MeshGenerationContext mgc)
        {
            var p = mgc.painter2D;

            foreach (var r in layoutData.rooms)
                if (Shown(r.floor)) foreach (var q in r.rects)
                {
                    Rect(p, q); p.fillColor = Fill(r); p.Fill();
                    p.strokeColor = new Color32(20, 30, 36, 255); p.lineWidth = 2f; p.Stroke();
                }

            // Recorrido.
            p.strokeColor = new Color32(224, 168, 28, 200); p.lineWidth = 4f;
            p.BeginPath();
            bool pen = false;
            for (int i = 0; i < path.xs.Length; i += path.floors == null ? 2 : 1)
            {
                if (path.floors != null && !Shown(path.floors[i])) { pen = false; continue; }
                var pt = new Vector2(view.PxX(path.xs[i]), view.PxY(path.zs[i]));
                if (!pen || (path.legs != null && path.legs[i] != path.legs[i - 1])) p.MoveTo(pt); else p.LineTo(pt);
                pen = true;
            }
            p.Stroke();

            // Sala actual.
            var cur = layoutData.rooms.Find(r => r.id == currentRoom);
            if (cur != null && Shown(cur.floor))
                foreach (var q in cur.rects)
                {
                    Rect(p, q); p.strokeColor = new Color32(255, 255, 255, 255); p.lineWidth = 6f; p.Stroke();
                }

            if (!Shown(playerFloor)) return;   // se está hojeando el otro piso

            // Visitante: círculo y cuña de dirección. Z_planta = -Z_mundo, así que la dirección en pantalla es (sen, -cos).
            var c = new Vector2(view.PxX(playerX), view.PxY(playerZ));
            float a = playerYaw * Mathf.Deg2Rad;
            var dir = new Vector2(Mathf.Sin(a), -Mathf.Cos(a));
            var perp = new Vector2(-dir.y, dir.x);
            p.fillColor = new Color32(217, 80, 31, 255);
            p.BeginPath();
            p.MoveTo(c + dir * 34f); p.LineTo(c + dir * 8f + perp * 15f); p.LineTo(c + dir * 8f - perp * 15f);
            p.ClosePath(); p.Fill();
            p.fillColor = new Color32(255, 255, 255, 255);
            p.BeginPath();
            for (int i = 0; i < 16; i++)
            {
                float t = i / 16f * Mathf.PI * 2f;
                var pt = c + new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * 12f;
                if (i == 0) p.MoveTo(pt); else p.LineTo(pt);
            }
            p.ClosePath(); p.Fill();
            p.strokeColor = new Color32(20, 30, 36, 255); p.lineWidth = 3f; p.Stroke();
        }
    }
}
