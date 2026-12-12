using System;
using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace FICCT.Editor
{
    internal static class GeometriaMamparasFICCT
    {
        const float Tolerancia = 0.0005f; // 0.5 mm: contactos numéricos, no holguras de circulación.
        const float PasoMuestreo = 0.004f;
        const float GrosorSonda = 0.002f;
        const float SalidaPasillo = 0.30f;

        internal static string Ruta(Transform t)
        {
            return t.parent == null ? t.name : Ruta(t.parent) + "/" + t.name;
        }

        static bool Arquitectura(Collider c, Transform raiz)
        {
            return c != null && c.enabled && c.gameObject.activeInHierarchy && !c.isTrigger &&
                c.transform.IsChildOf(raiz) && c.GetComponentInParent<ControladorPrimeraPersona>() == null;
        }

        static bool Penetra(Collider a, Collider b, out float profundidad)
        {
            // Poses del COLLIDER real, no la pose supuesta de su pivote padre.
            return Physics.ComputePenetration(a, a.transform.position, a.transform.rotation,
                b, b.transform.position, b.transform.rotation, out _, out profundidad) && profundidad > Tolerancia;
        }

        public static void Validar(Transform raiz, FICCTElemento acceso, FICCTMampara m, Action<bool, string, Object> v)
        {
            var t = m.transform;
            var estado = m.apertura;
            var rotaciones = m.pivotes.Select(p => p.localRotation).ToArray();
            var hojas = m.pivotes.Select(p => p.GetComponentsInChildren<Collider>(true).Where(c => c.enabled && !c.isTrigger).ToArray()).ToArray();
            float altura = 1.8f, radio = 0.3f;
            foreach (var cc in raiz.GetComponentsInChildren<CharacterController>(true))
            {
                altura = Mathf.Max(altura, cc.height);
                radio = Mathf.Max(radio, cc.radius + cc.skinWidth);
            }
            var superficie = raiz.GetComponent<NavMeshSurface>();
            if (superficie != null)
            {
                var agente = NavMesh.GetSettingsByID(superficie.agentTypeID);
                if (agente.agentTypeID != -1)
                {
                    altura = Mathf.Max(altura, agente.agentHeight);
                    radio = Mathf.Max(radio, agente.agentRadius);
                }
            }
            radio += 0.02f; // Margen de paso adicional al radio del controlador/agente.
            altura = Mathf.Max(altura, radio * 2);
            float requerido = Mathf.Max(1.3f, radio * 2 + 0.10f);
            // Sonda temporal fuera del edificio. No es hija de la escena generada ni se guarda.
            var temporal = new GameObject("FICCT_SondaGeometrica_Temporal") { hideFlags = HideFlags.HideAndDontSave };
            temporal.transform.position = new Vector3(0, -10000, 0);
            var sonda = temporal.AddComponent<BoxCollider>();
            try
            {
                for (int configuracion = 0; configuracion < 4; configuracion++)
                {
                    m.apertura = (AperturaMampara)configuracion;
                    m.AplicarApertura();
                    Physics.SyncTransforms();
                    char letra = "ABCD"[configuracion];
                    string contexto = $"Piso {acceso.piso}, configuración {letra}";
                    float altoBusqueda = Mathf.Max(altura, m.alturaHoja + 0.04f);
                    var cercanos = Physics.OverlapBox(t.TransformPoint(new Vector3(0, altoBusqueda / 2 + 0.05f, -0.15f)),
                        new Vector3(GeneradorMamparas.Semiancho(m.anchoHoja) + 0.6f, altoBusqueda / 2 + 0.04f, m.anchoHoja + 1.0f),
                        t.rotation, ~0, QueryTriggerInteraction.Ignore).Where(c => Arquitectura(c, raiz)).ToArray();
                    var fijos = cercanos.Where(c => !m.pivotes.Any(p => c.transform.IsChildOf(p))).ToArray();
                    for (int i = 0; i < 4; i++)
                    {
                        bool sinCruces = true;
                        foreach (var a in hojas[i])
                        {
                            // Uniones entre vidrio, marco y manija de LA MISMA hoja son constructivas.
                            // Entre hojas distintas o contra paredes no se omiten colisiones.
                            for (int j = i + 1; j < 4; j++)
                                foreach (var b in hojas[j])
                                    if (Penetra(a, b, out float d))
                                    {
                                        sinCruces = false;
                                        v(false, $"{contexto}, puerta {i + 1} contra puerta {j + 1}: {Ruta(a.transform)} / {Ruta(b.transform)}; penetración {d:F4} m.", a);
                                    }
                            foreach (var fijo in fijos)
                                if (Penetra(a, fijo, out float d))
                                {
                                    sinCruces = false;
                                    v(false, $"{contexto}, puerta {i + 1}: {Ruta(a.transform)} contra {Ruta(fijo.transform)}; penetración {d:F4} m.", fijo);
                                }
                        }
                        v(sinCruces, $"{contexto}, puerta {i + 1}: hoja y manija sin penetraciones ajenas.", m.pivotes[i]);
                    }

                    for (int par = 0; par < 2; par++)
                    {
                        var paso = MedirPaso(t, m, par, altura, cercanos, sonda);
                        string detalle = $"{contexto}, par {par + 1} (puertas {par * 2 + 1}/{par * 2 + 2}): " +
                            $"ancho libre verificado {paso.ancho:F3} m; requerido {requerido:F3} m; " +
                            $"límites X [{paso.inicio:F3}, {paso.fin:F3}]; obstáculos: {paso.obstaculos}.";
                        if (m.ParAbierto(par))
                        {
                            v(paso.ancho >= requerido, detalle, acceso);
                            bool capsula = false;
                            string objeto = "ancho insuficiente para cápsula";
                            if (paso.ancho >= radio * 2)
                                capsula = CapsulaTransitable(raiz, t, (paso.inicio + paso.fin) / 2, m.anchoHoja, altura, radio, out objeto);
                            v(capsula, $"{contexto}, par {par + 1}: recorrido de cápsula H={altura:F2}, R={radio:F3} m. Bloqueo: {objeto}.", acceso);
                            Debug.Log("[FICCT PASO] " + detalle, acceso);
                        }
                        else v(paso.ancho < radio * 2, $"{contexto}, par {par + 1} cerrado: impide atravesar las hojas. " + detalle, acceso);
                    }
                }
            }
            finally
            {
                m.apertura = estado; // En la aplicación localizada es B; respeta estados elegidos en Inspector.
                m.AplicarApertura();
                for (int i = 0; i < 4; i++) m.pivotes[i].localRotation = rotaciones[i];
                Object.DestroyImmediate(temporal);
                Physics.SyncTransforms();
            }
        }

        struct Paso
        {
            public float inicio, fin, ancho;
            public string obstaculos;
        }

        static Vector2 ExtremosX(BoxCollider caja, Transform espacio)
        {
            float minimo = float.PositiveInfinity, maximo = float.NegativeInfinity;
            foreach (int x in new[] { -1, 1 })
                foreach (int y in new[] { -1, 1 })
                    foreach (int z in new[] { -1, 1 })
                    {
                        Vector3 p = caja.center + Vector3.Scale(caja.size / 2, new Vector3(x, y, z));
                        float px = espacio.InverseTransformPoint(caja.transform.TransformPoint(p)).x;
                        minimo = Mathf.Min(minimo, px);
                        maximo = Mathf.Max(maximo, px);
                    }
            return new Vector2(minimo, maximo);
        }

        static Paso MedirPaso(Transform t, FICCTMampara m, int par, float altura, Collider[] candidatos, BoxCollider sonda)
        {
            var central = t.Find("MarcoCentral").GetComponentInChildren<BoxCollider>();
            var postes = t.Find("MarcoExterior").GetComponentsInChildren<BoxCollider>()
                .Where(c => c.name == "MontanteExterior").OrderBy(c => t.InverseTransformPoint(c.transform.position).x).ToArray();
            Vector2 centro = ExtremosX(central, t), exterior = ExtremosX(postes[par], t);
            float desde = par == 0 ? exterior.y : centro.y;
            float hasta = par == 0 ? centro.x : exterior.x;
            float zMin = -m.anchoHoja - 0.12f;
            sonda.size = new Vector3(GrosorSonda, altura + 0.03f, SalidaPasillo - zMin);
            var observados = new HashSet<string>();
            Func<float, bool> libre = x =>
            {
                Vector3 posicion = t.TransformPoint(new Vector3(x, 0.05f + (altura + 0.03f) / 2, (zMin + SalidaPasillo) / 2));
                foreach (var c in candidatos)
                    if (Physics.ComputePenetration(sonda, posicion, t.rotation, c, c.transform.position, c.transform.rotation, out _, out float d) && d > Tolerancia)
                    {
                        observados.Add(Ruta(c.transform));
                        return false;
                    }
                return true;
            };
            int pasos = Mathf.Max(1, Mathf.CeilToInt((hasta - desde) / PasoMuestreo));
            float mejorA = desde, mejorB = desde, inicio = desde, anterior = desde;
            bool anteriorLibre = false;
            for (int i = 0; i <= pasos; i++)
            {
                float x = Mathf.Lerp(desde, hasta, (float)i / pasos);
                bool actualLibre = libre(x);
                if (actualLibre && !anteriorLibre) inicio = i == 0 ? x : Refinar(anterior, x, libre, true);
                if (anteriorLibre && (!actualLibre || i == pasos))
                {
                    float fin = actualLibre ? x : Refinar(anterior, x, libre, false);
                    if (fin - inicio > mejorB - mejorA) { mejorA = inicio; mejorB = fin; }
                }
                anteriorLibre = actualLibre;
                anterior = x;
            }
            // Cota conservadora: no sumar el grosor de sonda ni la tolerancia para conseguir 1.3 m.
            return new Paso { inicio = mejorA, fin = mejorB, ancho = Mathf.Max(0, mejorB - mejorA - 2 * Tolerancia),
                obstaculos = observados.Count == 0 ? "ninguno" : string.Join("; ", observados.Take(6)) };
        }

        static float Refinar(float a, float b, Func<float, bool> libre, bool haciaLibre)
        {
            for (int i = 0; i < 8; i++)
            {
                float medio = (a + b) / 2;
                if (libre(medio) == haciaLibre) b = medio; else a = medio;
            }
            return haciaLibre ? b : a;
        }

        static bool CapsulaTransitable(Transform raiz, Transform t, float x, float ancho, float altura, float radio, out string bloqueo)
        {
            float z = -ancho - 0.12f;
            Vector3 abajo = t.TransformPoint(new Vector3(x, radio + 0.05f, z));
            Vector3 arriba = t.TransformPoint(new Vector3(x, altura - radio + 0.05f, z));
            var inicial = Physics.OverlapCapsule(abajo, arriba, radio, ~0, QueryTriggerInteraction.Ignore).FirstOrDefault(c => Arquitectura(c, raiz));
            if (inicial != null) { bloqueo = Ruta(inicial.transform); return false; }
            var hit = Physics.CapsuleCastAll(abajo, arriba, radio, t.forward, SalidaPasillo - z, ~0, QueryTriggerInteraction.Ignore)
                .FirstOrDefault(h => Arquitectura(h.collider, raiz));
            bloqueo = hit.collider == null ? "ninguno" : Ruta(hit.collider.transform);
            return hit.collider == null;
        }
    }
}
