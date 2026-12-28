using System.IO;
using System.Linq;
using CentroInnovacion.Core;
using NUnit.Framework;
using UnityEngine;

namespace CentroInnovacion.Tests
{
    // Espejo reducido de las pruebas de tools/LayoutCheck/TourChecks.cs.
    public class TourTests
    {
        const string LayoutPath = "Assets/_Project/Data/layout.json";
        const string InfoPath = "Assets/_Project/Data/room_info.json";

        [Test]
        public void Trayectoria_YFichas_SinErrores()
        {
            var layout = JsonUtility.FromJson<LayoutDto>(File.ReadAllText(LayoutPath));
            var info = JsonUtility.FromJson<RoomInfoFile>(File.ReadAllText(InfoPath));
            var path = TourPlanner.Build(layout);
            var errors = TourValidator.Validate(layout, path, info).Where(i => i.Severity == Severity.Error).ToList();
            Assert.IsEmpty(errors, string.Join("\n", errors.Select(e => e.ToString())));
            Assert.AreEqual(15, path.stops.Count);
        }

        [Test]
        public void ModoAtraccion_RecorreLas15SalasEnOrden()
        {
            var layout = JsonUtility.FromJson<LayoutDto>(File.ReadAllText(LayoutPath));
            var path = TourPlanner.Build(layout);
            var flow = new TourFlow(path, new TourSettings());
            var seen = new System.Collections.Generic.List<int>();
            int last = -2;
            for (float t = 0; t < 300 && seen.Count < 15; t += 0.05f)
            {
                flow.Tick(0.05f);
                if (flow.AtStop && flow.StopIndex != last) { seen.Add(flow.StopIndex); last = flow.StopIndex; }
            }
            CollectionAssert.AreEqual(Enumerable.Range(0, 15).ToList(), seen);
        }

        [Test]
        public void SinUso_VuelveAlModoAtraccion()
        {
            var layout = JsonUtility.FromJson<LayoutDto>(File.ReadAllText(LayoutPath));
            var flow = new TourFlow(TourPlanner.Build(layout), new TourSettings());
            flow.Tick(0.05f);
            flow.StartGuided();
            for (float t = 0; t < 70; t += 0.05f) flow.Tick(0.05f);
            Assert.AreEqual(TourMode.Attract, flow.Mode);
        }
    }
}
