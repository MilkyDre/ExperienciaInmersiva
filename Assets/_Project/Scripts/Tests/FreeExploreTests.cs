using System.IO;
using CentroInnovacion.Core;
using NUnit.Framework;
using UnityEngine;

namespace CentroInnovacion.Tests
{
    // Espejo reducido de las pruebas de tools/LayoutCheck/FreeChecks.cs.
    public class FreeExploreTests
    {
        [Test]
        public void ToqueCorto_EsTap()
        {
            var g = new GestureRecognizer();
            g.Process(0f, new[] { new TouchSample(1, 100, 100, true, false) });
            g.Process(0.1f, new[] { new TouchSample(1, 101, 100, false, true) });
            Assert.IsTrue(g.Tapped);
        }

        [Test]
        public void Pellizco_NoGeneraToque()
        {
            var g = new GestureRecognizer();
            g.Process(0f, new[] { new TouchSample(1, 100, 500, true, false), new TouchSample(2, 300, 500, true, false) });
            g.Process(0.1f, new[] { new TouchSample(1, 50, 500, false, false), new TouchSample(2, 350, 500, false, false) });
            Assert.Greater(g.PinchRatio, 1f);
            g.Process(0.2f, new[] { new TouchSample(1, 50, 500, false, true), new TouchSample(2, 350, 500, false, true) });
            Assert.IsFalse(g.Tapped);
        }

        [Test]
        public void Minimapa_CadaSalaDevuelveSuParada()
        {
            var layout = JsonUtility.FromJson<LayoutDto>(File.ReadAllText("Assets/_Project/Data/layout.json"));
            var path = TourPlanner.Build(layout);
            var view = MiniMapView.Fit(layout.shell.lengthX, layout.shell.widthZ, 1900, 530, 6);
            for (int i = 0; i < path.stops.Count; i++)
                Assert.AreEqual(i, view.StopAt(layout, path, view.PxX(path.stops[i].x), view.PxY(path.stops[i].z)), "sala " + path.stops[i].roomId);
        }

        [Test]
        public void Libre_NoCambiaDeModoHastaElNegro()
        {
            var layout = JsonUtility.FromJson<LayoutDto>(File.ReadAllText("Assets/_Project/Data/layout.json"));
            var flow = new TourFlow(TourPlanner.Build(layout), new TourSettings());
            TourMode? seen = null;
            flow.Blackout += (m, s) => seen = m;
            flow.Tick(0.05f);
            flow.StartFree();
            flow.Tick(0.1f);
            Assert.AreEqual(TourMode.Attract, flow.Mode);
            for (float t = 0; t < 3; t += 0.05f) flow.Tick(0.05f);
            Assert.AreEqual(TourMode.Free, flow.Mode);
            Assert.AreEqual(TourMode.Free, seen);
        }
    }
}
