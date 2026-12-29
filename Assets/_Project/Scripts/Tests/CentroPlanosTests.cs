using System.IO;
using System.Linq;
using CentroInnovacion.Core;
using NUnit.Framework;
using UnityEngine;

namespace CentroInnovacion.Tests
{
    /// <summary>Recorrido según los planos 2026 (Data/centro_planos_layout.json, generado por tools/planos/recorrido.py).</summary>
    public class CentroPlanosTests
    {
        LayoutDto layout; TourPath path; RoomInfoFile info;

        [SetUp]
        public void Load()
        {
            layout = JsonUtility.FromJson<LayoutDto>(File.ReadAllText("Assets/_Project/Data/centro_planos_layout.json"));
            info = JsonUtility.FromJson<RoomInfoFile>(File.ReadAllText("Assets/_Project/Data/centro_planos_info.json"));
            path = TourPlanner.Build(layout);
        }

        [Test]
        public void EveryRoomHasStopInsideItAndCompleteCard()
        {
            var errors = TourValidator.Validate(layout, path, info).Where(i => i.Severity == Severity.Error).Select(i => i.Code + " " + i.Message).ToArray();
            Assert.IsEmpty(errors, string.Join("\n", errors));
            Assert.AreEqual(15, path.stops.Count);
            Assert.AreEqual(0, path.stops[0].roomId, "parte en la recepción");
            Assert.AreEqual(9, path.stops.Last().roomId, "termina en el Hub de Innovación");
        }

        [Test]
        public void EachStopIsLocatedInItsOwnRoom()
        {
            foreach (var s in path.stops)
            {
                Assert.AreEqual(s.floor, layout.FloorAt(s.y), "sala " + s.roomId);
                Assert.AreEqual(s.roomId, RoomLocator.RoomAt(layout, s.x, s.z, s.floor).id);
            }
        }

        [Test]
        public void OnlyTheFloorChangeAndTheMelgarejoWallCutTheWalk()
        {
            int cuts = 0;
            for (int i = 1; i < path.stops.Count; i++) if (!path.SameLeg(path.stops[i - 1].distance, path.stops[i].distance)) cuts++;
            Assert.AreEqual(2, cuts);
        }
    }
}
