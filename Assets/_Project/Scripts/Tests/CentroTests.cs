using System.IO;
using System.Linq;
using CentroInnovacion.Core;
using NUnit.Framework;
using UnityEngine;

namespace CentroInnovacion.Tests
{
    /// <summary>Recorrido del centro de dos pisos (Data/centro_layout.json, generado desde el IFC por CentroTourBuilder).</summary>
    public class CentroTests
    {
        LayoutDto layout; TourPath path; RoomInfoFile info;

        [SetUp]
        public void Load()
        {
            layout = JsonUtility.FromJson<LayoutDto>(File.ReadAllText("Assets/_Project/Data/centro_layout.json"));
            info = JsonUtility.FromJson<RoomInfoFile>(File.ReadAllText("Assets/_Project/Data/centro_info.json"));
            path = TourPlanner.Build(layout);
        }

        [Test]
        public void EveryRoomHasStopInsideItAndCompleteCard()
        {
            var errors = TourValidator.Validate(layout, path, info).Where(i => i.Severity == Severity.Error).Select(i => i.Code + " " + i.Message).ToArray();
            Assert.IsEmpty(errors, string.Join("\n", errors));
            Assert.AreEqual(14, path.stops.Count);
            Assert.AreEqual(0, path.stops[0].roomId, "parte en la recepción");
            Assert.AreEqual(13, path.stops.Last().roomId, "termina en la sala de exposiciones");
        }

        [Test]
        public void ImmersiveFloorComesFirstAfterReception()
        {
            var floors = path.stops.Skip(1).Select(s => s.floor).ToArray();
            CollectionAssert.AreEqual(floors.OrderBy(f => f).ToArray(), floors);
            Assert.AreEqual(6, floors.Count(f => f == 1));
        }

        [Test]
        public void StopsAreOnTheirFloorLevel()
        {
            foreach (var s in path.stops)
            {
                Assert.AreEqual(s.floor, layout.FloorAt(s.y), "sala " + s.roomId);
                Assert.AreEqual(s.y, path.SampleY(s.distance), 0.02f);
            }
            Assert.AreEqual(2, layout.FloorAt(0.6f), "el sector elevado de Melgarejo sigue siendo Piso 2");
        }

        [Test]
        public void RoomsThatOverlapInPlanAreToldApartByFloor()
        {
            var stop = path.stops.First(s => s.roomId == 8);
            Assert.AreEqual(8, RoomLocator.RoomAt(layout, stop.x, stop.z, 1).id);
            var above = RoomLocator.RoomAt(layout, stop.x, stop.z, 2);
            Assert.IsTrue(above == null || above.floor == 2);
        }

        [Test]
        public void OnlyFloorChangeAndSolidWallCutTheWalk()
        {
            int cuts = 0;
            for (int i = 1; i < path.stops.Count; i++) if (!path.SameLeg(path.stops[i - 1].distance, path.stops[i].distance)) cuts++;
            Assert.AreEqual(3, cuts, "bajada desde la recepción, muro de x = 22,6 (Piso 1) y cambio de piso; el resto se recorre caminando");
        }

        [Test]
        public void CameraFadesInsteadOfFlyingThroughTheSlab()
        {
            var flow = new TourFlow(path, new TourSettings { idleSeconds = 9999f });
            flow.StartGuided();
            bool faded = false; int jumps = 0;
            for (int n = 0; n < path.stops.Count - 1; n++)
            {
                Settle(flow);
                float from = flow.Distance; bool same = path.SameLeg(from, path.stops[n + 1].distance);
                flow.Next();
                float last = flow.Distance;
                for (int k = 0; k < 4000 && !(flow.AtStop && flow.StopIndex == n + 1); k++)
                {
                    flow.Tick(0.02f);
                    if (Mathf.Abs(flow.Distance - last) > 0.5f) { jumps++; faded = flow.FadeAlpha >= 0.99f; Assert.IsTrue(faded, "salto visible"); }
                    last = flow.Distance;
                }
                Assert.AreEqual(n + 1, flow.StopIndex);
                if (same) Assert.IsFalse(flow.Fading);
            }
            Assert.AreEqual(3, jumps);
        }

        [Test]
        public void AttractModeVisitsBothFloorsWithoutVisibleJumps()
        {
            var flow = new TourFlow(path, new TourSettings { idleSeconds = 9999f });
            float last = flow.Distance; var visited = new System.Collections.Generic.HashSet<int>();
            for (int k = 0; k < 60000 && visited.Count < path.stops.Count; k++)
            {
                flow.Tick(0.02f);
                if (Mathf.Abs(flow.Distance - last) > 0.5f) Assert.GreaterOrEqual(flow.FadeAlpha, 0.99f, "salto visible en " + last);
                last = flow.Distance;
                if (flow.AtStop) visited.Add(flow.CurrentRoomId);
            }
            Assert.AreEqual(path.stops.Count, visited.Count);
        }

        static void Settle(TourFlow f) { for (int k = 0; k < 500 && !f.AtStop; k++) f.Tick(0.02f); }

        [Test]
        public void OldSingleFloorTourIsUnchanged()
        {
            var old = JsonUtility.FromJson<LayoutDto>(File.ReadAllText("Assets/_Project/Data/layout.json"));
            var p = TourPlanner.Build(old);
            Assert.IsFalse(old.MultiFloor);
            Assert.IsNull(p.floors);
            Assert.AreEqual(0f, p.SampleY(10f));
            Assert.IsTrue(p.SameLeg(0f, p.Length));
        }
    }
}
