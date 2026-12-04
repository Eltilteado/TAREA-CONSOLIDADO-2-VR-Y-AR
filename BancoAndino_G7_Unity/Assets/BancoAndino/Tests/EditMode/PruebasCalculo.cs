using NUnit.Framework;

namespace BancoAndino.Tests
{
    public class PruebasCalculo
    {
        [SetUp]
        public void Preparar()
        {
            GameManager.ReiniciarEnMemoria();   // no lee ni escribe el guardado del usuario
            SesionIncidente.Inicializar(EscenarioData.CrearPorDefecto());
        }

        static void Correcto(int dia)
        {
            var d = SesionIncidente.Escenario.dias[dia];
            SesionIncidente.Decidir(dia, d.acciones.FindIndex(o => o.correcta), d.responsables.FindIndex(o => o.correcta), d.plazos.FindIndex(o => o.correcta));
        }

        [Test]
        public void Ataque_UsaLaHoraDelCaso()
        {
            SesionIncidente.SetModo(ModoJuego.Ataque);
            var r = IncidentTimer.Calcular();
            Assert.AreEqual(5801, r.minutosPerdidos);
            Assert.AreEqual("4 d 00 h 41 min", IncidentTimer.Formatear(r.minutosPerdidos));
            StringAssert.Contains("9:11", r.momento);
        }

        [Test]
        public void Defensa_SinDecisiones_IgualAlCaso()
        {
            SesionIncidente.SetModo(ModoJuego.Defensa);
            Assert.AreEqual(5801, IncidentTimer.Calcular().minutosPerdidos);
            Assert.IsFalse(IncidentTimer.Calcular().fondosRetenidos);
        }

        [Test]
        public void Defensa_SoloLunes_CongelaElLunes()
        {
            SesionIncidente.SetModo(ModoJuego.Defensa);
            Correcto(2);
            var r = IncidentTimer.Calcular();
            Assert.AreEqual(4470, r.minutosPerdidos);
            Assert.IsTrue(r.horaEsSimulacion);
            Assert.IsFalse(r.fondosRetenidos);
        }

        [Test]
        public void Defensa_PlanCompleto_RetieneFondosElViernes()
        {
            SesionIncidente.SetModo(ModoJuego.Defensa);
            for (int i = 0; i < 4; i++) Correcto(i);
            var r = IncidentTimer.Calcular();
            Assert.IsTrue(r.fondosRetenidos);
            Assert.AreEqual(0, r.primerDiaCorrecto);
            Assert.AreEqual(150, r.minutosPerdidos);
        }

        [Test]
        public void Decision_ResponsableIncorrecto_NoCuenta()
        {
            SesionIncidente.SetModo(ModoJuego.Defensa);
            var d = SesionIncidente.Escenario.dias[0];
            SesionIncidente.Decidir(0, d.acciones.FindIndex(o => o.correcta), d.responsables.FindIndex(o => !o.correcta), d.plazos.FindIndex(o => o.correcta));
            Assert.IsFalse(SesionIncidente.DiaResuelto(0));
        }
    }
}
