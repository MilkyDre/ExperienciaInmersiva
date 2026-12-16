using System.IO;
using System.Linq;
using CentroInnovacion.Core;
using NUnit.Framework;
using UnityEngine;

namespace CentroInnovacion.Tests
{
    // Espejo reducido de tools/LayoutCheck/Hito6Checks.cs.
    public class Hito6Tests
    {
        static LayoutDto Layout() { return JsonUtility.FromJson<LayoutDto>(File.ReadAllText("Assets/_Project/Data/layout.json")); }
        static PropsFile Props() { return JsonUtility.FromJson<PropsFile>(File.ReadAllText("Assets/_Project/Data/props.json")); }

        [Test]
        public void Personas_PlanValido()
        {
            var d = Layout(); var path = TourPlanner.Build(d); var props = Props();
            var plan = PeoplePlanner.Plan(d, path, props);
            var issues = PeopleValidator.Validate(d, path, props, plan);
            Assert.IsFalse(issues.Any(i => i.Severity == Severity.Error), string.Join("\n", issues.Select(i => i.ToString())));
        }

        [Test]
        public void Grupos_TienenGuiaYCuatroOCincoNinos()
        {
            var d = Layout();
            var plan = PeoplePlanner.Plan(d, TourPlanner.Build(d), Props());
            foreach (var g in plan.groups)
            {
                Assert.AreEqual(1, g.members.Count(m => m.look.adult));
                Assert.That(g.members.Count(m => !m.look.adult), Is.InRange(4, 5));
            }
        }

        [Test]
        public void InicioHabitado_GruposVisiblesEnDiferentesSalas()
        {
            var d = Layout(); var path = TourPlanner.Build(d);
            var plan = PeoplePlanner.Plan(d, path, Props());
            float time = PeopleSim.OccupiedStartTime(plan, path, 70f);
            foreach (var g in plan.groups)
                for (int m = 0; m < g.members.Count; m++)
                    Assert.IsTrue(PeopleSim.Pose(plan, path, g.id, m, time).visible);
            var rooms = plan.groups.Select(g => PeopleSim.Pose(plan, path, g.id, 0, time))
                .Select(p => RoomLocator.RoomAt(d, p.x, p.z)?.id ?? -1).Distinct();
            Assert.Greater(rooms.Count(), 1);
        }

        [Test]
        public void Simulacion_EsDeterminista()
        {
            var d = Layout(); var path = TourPlanner.Build(d);
            var plan = PeoplePlanner.Plan(d, path, Props());
            var a = PeopleSim.Pose(plan, path, 1, 2, 123f); var b = PeopleSim.Pose(plan, path, 1, 2, 123f);
            Assert.AreEqual(a.x, b.x); Assert.AreEqual(a.z, b.z);
        }
    }
}
