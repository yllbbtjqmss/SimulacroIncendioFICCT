using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FICCT.Editor
{
    internal static class ValidadorRevision2FICCT
    {
        public static bool EstaAplicada(Transform raiz) => raiz.Find("Edificio/Escaleras")?.GetComponent<FICCTElemento>()?.tipo == TipoElementoFICCT.EscaleraFrontal;

        [MenuItem("FICCT/Heredado/Validar Correcciones Arquitectónicas 2", priority = 12)]
        static void Menu()
        {
            if (ReconstruccionDefinitivaFICCT.HerramientaHeredada()) return;
            var raiz = ValidadorFICCT.BuscarRaiz();
            if (raiz == null || !EstaAplicada(raiz)) { Debug.LogError("Abra FICCT236 y aplique primero la revisión 2."); return; }
            int errores = 0, pruebas = 0;
            Validar(raiz, (bien, mensaje, objeto) => { pruebas++; if (!bien) { errores++; Debug.LogError("[FICCT R2] " + mensaje, objeto); } });
            Debug.Log($"Revisión 2: {pruebas - errores}/{pruebas} verificaciones; {errores} errores. Falta prueba real en Play.", raiz);
        }

        public static void Validar(Transform raiz, Action<bool, string, Object> v)
        {
            var elementos = raiz.GetComponentsInChildren<FICCTElemento>(true);
            var c = elementos.First(e => e.tipo == TipoElementoFICCT.Nivel).configuracion;
            var temporal = new GameObject("FICCT_R2_SondaTemporal") { hideFlags = HideFlags.HideAndDontSave };
            temporal.transform.position = Vector3.down * 10000;
            var sonda = temporal.AddComponent<BoxCollider>();
            try
            {
                Physics.SyncTransforms();
                var fachadas = elementos.Where(e => e.tipo == TipoElementoFICCT.OficinaVidriada).ToArray();
                v(fachadas.Length == 8 && fachadas.All(e => e.piso >= 1 && e.piso <= 4), "Ocho frentes vidriados, ninguno nuevo en PB.", raiz);
                foreach (var fachada in fachadas)
                {
                    var oficina = fachada.transform.parent;
                    v(!oficina.Cast<Transform>().Any(t => t.name == "FrenteBlancoConAbertura"), "Sin bloque blanco sólido en frente de " + oficina.name + " P" + fachada.piso, oficina);
                    var vidrios = fachada.GetComponentsInChildren<Renderer>().Where(r => r.name == "VidrioLateralFijo").ToArray();
                    v(vidrios.Length == 2 && vidrios.All(r => Transparente(r.sharedMaterial)), "Dos paños laterales transparentes por oficina P" + fachada.piso, fachada);
                    var puerta = oficina.Find("PuertaVidrio");
                    v(puerta != null && oficina.Find("PanelSuperiorFijoVidrio") != null, "Puerta y panel superior originales conservados P" + fachada.piso, oficina);
                    if (puerta != null)
                        foreach (var movil in puerta.GetComponentsInChildren<Collider>())
                            foreach (var fijo in fachada.GetComponentsInChildren<Collider>())
                                SinPenetracion(movil, fijo, "Oficina P" + fachada.piso, v);
                    // Incluir TODOS los perfiles nuevos: omitirlos en la prueba
                    // independiente anterior ocultaba el cruce real con el chaflan.
                    foreach (var pieza in fachada.GetComponentsInChildren<Collider>())
                        ContraEntorno(pieza, raiz, fachada.transform, "Frente recto de oficina P" + fachada.piso, v);
                    var marca = oficina.GetComponent<FICCTElemento>();
                    var limites = GeneradorHallAscensores.LimitesOficina(c, marca.numero);
                    v(oficina.Find("ParedLateralBlanca") == null, "P" + fachada.piso + ": sin tabique corto creando bolsillo lateral en " + oficina.name, oficina);
                    foreach (string nombre in new[] { "CeramicaOficina", "TechoBlanco" })
                    {
                        var acabado = oficina.Find(nombre);
                        v(acabado != null && Mathf.Abs(acabado.localScale.x - (limites.y - limites.x)) < 0.001f &&
                            Mathf.Abs(acabado.localPosition.x - (limites.x + limites.y) / 2) < 0.001f,
                            "P" + fachada.piso + ": " + nombre + " prolongado hasta el cierre existente de " + oficina.name, oficina);
                    }
                    var montantes = fachada.GetComponentsInChildren<BoxCollider>().Where(col => col.name == "MontanteAluminioExterior").OrderBy(col => col.transform.localPosition.x).ToArray();
                    float signo = marca.numero == 1 ? -1 : 1;
                    var exterior = montantes.Length == 2 ? montantes[marca.numero == 1 ? 0 : 1] : null;
                    float extremo = exterior != null ? exterior.transform.localPosition.x + signo * exterior.size.x * exterior.transform.localScale.x / 2 : float.NaN;
                    v(exterior != null && Mathf.Abs(extremo - (marca.numero == 1 ? limites.x : limites.y)) < 0.001f,
                        "P" + fachada.piso + ": frente recto de " + oficina.name + " llega al cierre existente, sin hueco lateral.", oficina);
                    Ruta(raiz, sonda, v, "Oficina P" + fachada.piso,
                        oficina.TransformPoint(new Vector3(0, 0.015f, -1)), oficina.TransformPoint(new Vector3(0, 0.015f, 0.9f)));
                }
                var halls = elementos.Where(e => e.tipo == TipoElementoFICCT.HallRedistribuido).ToArray();
                v(halls.Length == 4 && halls.Select(e => e.piso).OrderBy(n => n).SequenceEqual(new[] { 1, 2, 3, 4 }), "Hall redistribuido sólo en pisos 1–4.", raiz);
                foreach (var hall in halls)
                {
                    var nivel = elementos.Single(e => e.tipo == TipoElementoFICCT.Nivel && e.piso == hall.piso).transform;
                    v(hall.transform.childCount == 0 && hall.GetComponentsInChildren<Collider>().Length == 0 && hall.GetComponentsInChildren<Renderer>().Length == 0,
                        "P" + hall.piso + ": hall libre de muros de relleno y colliders nuevos; marcador unico sin geometria.", hall);
                    v(!nivel.GetComponentsInChildren<Transform>(true).Any(t => t.name == "RetornoAchaflanado"),
                        "P" + hall.piso + ": ningun RetornoAchaflanado residual.", hall);
                    float borde = GeneradorZonaAscensores.PosicionFrente(c).x - 0.55f;
                    // Ensayar precisamente las esquinas que los chaflanes quitaban
                    // a la circulacion, no solo el recorrido central que ya pasaba.
                    Ruta(raiz, sonda, v, "Hall ampliado norte P" + hall.piso,
                        nivel.TransformPoint(new Vector3(3, 0, -1.2f)), nivel.TransformPoint(new Vector3(3, 0, 1.4f)),
                        nivel.TransformPoint(new Vector3(borde, 0, 1.4f)), nivel.TransformPoint(new Vector3(borde, 0, 0.6f)));
                    Ruta(raiz, sonda, v, "Hall ampliado sur P" + hall.piso,
                        nivel.TransformPoint(new Vector3(0, 0, -3.7f)), nivel.TransformPoint(new Vector3(3, 0, -3.7f)),
                        nivel.TransformPoint(new Vector3(3, 0, -11.4f)), nivel.TransformPoint(new Vector3(borde, 0, -11.4f)));
                    Ruta(raiz, sonda, v, "Hall P" + hall.piso, nivel.TransformPoint(new Vector3(4.8f, 0, -3.7f)), nivel.TransformPoint(new Vector3(0, 0, -3.7f)),
                        nivel.TransformPoint(new Vector3(0, 0, -1.2f)));
                    var mampara = nivel.GetComponentInChildren<FICCTMampara>();
                    if (mampara != null)
                    {
                        int par = mampara.ParAbierto(0) ? 0 : 1;
                        v(mampara.ParAbierto(par), "Un par abierto para conectar el hall con el pasillo académico P" + hall.piso, mampara);
                        if (mampara.ParAbierto(par))
                        {
                            float x = (par == 0 ? -1 : 1) * (GeneradorMamparas.CentroPerfil / 2 + GeneradorMamparas.Holgura + mampara.anchoHoja + GeneradorMamparas.Holgura / 2);
                            Ruta(raiz, sonda, v, "Hall hacia pasillo académico P" + hall.piso,
                                nivel.TransformPoint(new Vector3(0, 0, -1.2f)), mampara.transform.TransformPoint(new Vector3(x, 0, -1.85f)),
                                mampara.transform.TransformPoint(new Vector3(x, 0, 0.65f)), nivel.TransformPoint(new Vector3(0, 0, 2)));
                        }
                    }
                }
                Escaleras(raiz, c, elementos, sonda, v);
                Auditorio(raiz, elementos, sonda, v);
            }
            finally { Object.DestroyImmediate(temporal); Physics.SyncTransforms(); }
        }

        static bool Transparente(Material m) => m != null && m.HasProperty("_Surface") && m.GetFloat("_Surface") == 1 && m.GetColor("_BaseColor").a < 0.4f;

        static void SinPenetracion(Collider a, Collider b, string zona, Action<bool, string, Object> v)
        {
            if (a == null || b == null || a == b || !a.enabled || !b.enabled) return;
            if (Physics.ComputePenetration(a, a.transform.position, a.transform.rotation, b, b.transform.position, b.transform.rotation, out _, out float profundidad) && profundidad > 0.001f)
                v(false, zona + ": interpenetracion fisica real entre colliders (ComputePenetration, no solo Bounds).\n" +
                    "A: " + DatosCollider(a) + "\nB: " + DatosCollider(b) + $"\nProfundidad: {profundidad:F6} m. Revisar emplazamiento/dimensiones de las piezas indicadas.", a);
        }

        static string DatosCollider(Collider col) => GeometriaMamparasFICCT.Ruta(col.transform) +
            "; posicion objeto=" + col.transform.position.ToString("F4") + "; centro collider=" + col.bounds.center.ToString("F4");

        static void ContraEntorno(Collider pieza, Transform raiz, Transform conjunto, string zona, Action<bool, string, Object> v)
        {
            Physics.SyncTransforms();
            var bounds = pieza.bounds;
            foreach (var col in Physics.OverlapBox(bounds.center, bounds.extents + Vector3.one * 0.002f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                if (col.transform.IsChildOf(raiz) && !col.transform.IsChildOf(conjunto) && col.GetComponentInParent<ControladorPrimeraPersona>() == null)
                    SinPenetracion(pieza, col, zona, v);
        }

        static void Paso(Transform raiz, BoxCollider sonda, Action<bool, string, Object> v, string zona, Vector3 pie, Quaternion giro)
        {
            Physics.SyncTransforms();
            Vector3 arriba = giro * Vector3.up;
            bool apoyo = Physics.Raycast(pie + arriba * 0.3f, -arriba, out var hit, 0.65f, ~0, QueryTriggerInteraction.Ignore) &&
                hit.transform.IsChildOf(raiz) && Mathf.Abs(Vector3.Dot(hit.point - pie, arriba)) < 0.12f;
            v(apoyo, zona + ": falta apoyo a menos de 0.12 m del pie=" + pie.ToString("F4") + "; impacto=" +
                (hit.collider != null ? DatosCollider(hit.collider) + "; punto=" + hit.point.ToString("F4") : "ninguno"), raiz);
            // Comprobación central de cuerpo/cabeza; las rampas en contacto bajo los pies son apoyo, no obstáculo.
            Vector3 centro = pie + arriba * 1.325f;
            sonda.size = new Vector3(0.66f, 1.15f, 0.66f);
            bool libre = true;
            foreach (var col in Physics.OverlapBox(centro, sonda.size / 2, giro, ~0, QueryTriggerInteraction.Ignore))
                if (col.transform.IsChildOf(raiz) && col.GetComponentInParent<ControladorPrimeraPersona>() == null &&
                    Physics.ComputePenetration(sonda, centro, giro, col, col.transform.position, col.transform.rotation, out _, out float d) && d > 0.001f)
                {
                    libre = false;
                    v(false, zona + ": ruta obstruida. Sonda cuerpo/cabeza: pie=" + pie.ToString("F4") + ", centro=" + centro.ToString("F4") +
                        ", tamano=" + sonda.size.ToString("F4") + ".\nObstaculo: " + DatosCollider(col) +
                        $"\nPenetracion fisica: {d:F6} m (ComputePenetration).", col);
                }
            v(libre, zona + " volumen central libre (0.66 m de ancho, hasta 1.90 m sobre apoyo).", raiz);
        }

        static void Ruta(Transform raiz, BoxCollider sonda, Action<bool, string, Object> v, string zona, params Vector3[] puntos)
        {
            for (int j = 0; j + 1 < puntos.Length; j++)
            {
                int muestras = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(puntos[j], puntos[j + 1]) / 0.35f));
                for (int i = 0; i <= muestras; i++) Paso(raiz, sonda, v, zona, Vector3.Lerp(puntos[j], puntos[j + 1], (float)i / muestras), raiz.rotation);
            }
        }

        static void Escaleras(Transform raiz, FICCTConfiguracion c, FICCTElemento[] elementos, BoxCollider sonda, Action<bool, string, Object> v)
        {
            var escaleras = raiz.Find("Edificio/Escaleras");
            v(EstaAplicada(raiz), "Núcleo frontal reconocido.", escaleras);
            v(escaleras != null && !escaleras.GetComponentsInChildren<Transform>().Any(t => t.name == "SeparacionNucleoPasillo"), "Sin tabique lateral antiguo tapando la vista frontal.", escaleras);
            var rejillas = elementos.Where(e => e.tipo == TipoElementoFICCT.RejillaEscalera).ToArray();
            v(rejillas.Length == 3 && rejillas.Select(e => e.piso).OrderBy(n => n).SequenceEqual(new[] { 1, 2, 3 }), "Rejillas en 1, 2 y 3; ninguna añadida en PB/4.", escaleras);
            foreach (var rejilla in rejillas)
            {
                foreach (var paño in rejilla.GetComponentsInChildren<Collider>())
                    ContraEntorno(paño, raiz, rejilla.transform, "Rejilla P" + rejilla.piso, v);
                var superior = rejilla.transform.Find("RejaLevantada")?.GetComponent<BoxCollider>();
                v(superior != null && superior.transform.localPosition.y - superior.size.y / 2 >= 2.3f && rejilla.GetComponents<Collider>().Length == 0,
                    "Reja levantada con al menos 2.30 m libres, sin collider global P" + rejilla.piso, rejilla);
                float y = rejilla.piso * c.separacionPisos;
                foreach (float z in new[] { -3.7f, -7.2f })
                    Ruta(raiz, sonda, v, "Paso de rejilla P" + rejilla.piso,
                        raiz.TransformPoint(new Vector3(0, y, z)), raiz.TransformPoint(new Vector3(-c.anchoPasillo / 2 - 0.8f, y, z)));
            }
            foreach (var conexion in elementos.Where(e => e.tipo == TipoElementoFICCT.TramoEscalera))
            {
                var subida = conexion.transform.Find("TramoSubidaInicial");
                v(subida != null && Vector3.Dot(subida.forward, -raiz.right) > 0.99f, "Tramo de frente al hall, conexión " + conexion.piso, conexion);
                foreach (var mesh in conexion.GetComponentsInChildren<MeshCollider>())
                {
                    var vertices = mesh.sharedMesh.vertices;
                    Vector3 a = (vertices[0] + vertices[1]) / 2, b = (vertices[2] + vertices[3]) / 2;
                    for (int i = 0; i <= 10; i++)
                        Paso(raiz, sonda, v, "Rampa " + conexion.name + "/" + mesh.transform.parent.name,
                            mesh.transform.TransformPoint(Vector3.Lerp(a, b, i / 10f)), raiz.rotation);
                }
                var descanso = conexion.transform.Find("DescansoIntermedio");
                v(descanso != null && descanso.localScale.x >= 1.49f, "Descanso intermedio de al menos 1.5 m.", conexion);
                var vuelta = conexion.transform.Find("TramoRetorno/ColisionInclinada_NavMesh")?.GetComponent<MeshCollider>();
                var ida = conexion.transform.Find("TramoSubidaInicial/ColisionInclinada_NavMesh")?.GetComponent<MeshCollider>();
                if (descanso != null && ida != null && vuelta != null)
                {
                    var a = ida.sharedMesh.vertices; var b = vuelta.sharedMesh.vertices;
                    Vector3 fin = conexion.transform.InverseTransformPoint(ida.transform.TransformPoint((a[2] + a[3]) / 2));
                    Vector3 comienzo = conexion.transform.InverseTransformPoint(vuelta.transform.TransformPoint((b[0] + b[1]) / 2));
                    Vector3 centro = conexion.transform.InverseTransformPoint(descanso.TransformPoint(Vector3.up / 2));
                    Ruta(raiz, sonda, v, "Giro del descanso " + conexion.name, conexion.transform.TransformPoint(fin),
                        conexion.transform.TransformPoint(new Vector3(centro.x, fin.y, fin.z)),
                        conexion.transform.TransformPoint(new Vector3(centro.x, comienzo.y, comienzo.z)), conexion.transform.TransformPoint(comienzo));
                }
            }
        }

        internal static void Auditorio(Transform raiz, FICCTElemento[] elementos, BoxCollider sonda, Action<bool, string, Object> v)
        {
            var auditorios = elementos.Where(e => e.tipo == TipoElementoFICCT.Auditorio && e.piso == 4).ToArray();
            v(auditorios.Length == 1, "Un auditorio adicional en el cuarto piso, sin contar las 28 aulas.", raiz);
            if (auditorios.Length != 1) return;
            var aud = auditorios[0].transform;
            var datos = aud.GetComponentInChildren<FICCTAuditorio>();
            v(datos != null && datos.accesoConservado != null, "Datos de distribución y acceso de vidrio conservado.", aud);
            if (datos == null || datos.accesoConservado == null) return;
            var asientos = aud.GetComponentsInChildren<FICCTElemento>().Where(e => e.tipo == TipoElementoFICCT.AsientoAuditorio).ToArray();
            v(asientos.Length == datos.filas * datos.columnas, "Cantidad uniforme de asientos: " + datos.filas + " × " + datos.columnas, aud);
            foreach (var asiento in asientos)
            {
                int f = asiento.numero / 100 - 1, col = asiento.numero % 100 - 1;
                Vector3 esperado = new Vector3((col - (datos.columnas - 1) / 2f) * datos.pasoColumnas, 0, datos.primeraFila - f * datos.pasoFilas);
                v(Vector3.Distance(datos.transform.InverseTransformPoint(asiento.transform.position), esperado) < 0.01f && Vector3.Dot(asiento.transform.forward, aud.forward) > 0.99f,
                    "Filas uniformes mirando al frente, sin hueco central: " + asiento.name, asiento);
            }
            var mesas = aud.GetComponentsInChildren<FICCTElemento>().Where(e => e.tipo == TipoElementoFICCT.MesaCeremonias).ToArray();
            var podios = aud.GetComponentsInChildren<FICCTElemento>().Where(e => e.tipo == TipoElementoFICCT.PodioAuditorio).ToArray();
            v(mesas.Length == 1 && datos.transform.InverseTransformPoint(mesas[0].transform.position).x > 0, "Una mesa de madera a la derecha.", aud);
            v(podios.Length == 1 && datos.transform.InverseTransformPoint(podios[0].transform.position).x < 0, "Un atril de madera a la izquierda.", aud);
            var tarimas = aud.GetComponentsInChildren<FICCTElemento>().Where(e => e.tipo == TipoElementoFICCT.TarimaAuditorio).ToArray();
            v(tarimas.Length == 1 && tarimas[0].transform.localScale.y >= 0.12f && tarimas[0].transform.localScale.y <= 0.24f, "Una tarima frontal baja.", aud);
            v(datos.transform.Find("ZonaExposicion/CortinasRojasFrontales") != null && datos.transform.Find("ZonaExposicion/Pizarra") != null, "Telón rojo y zona de proyección frontal.", aud);
            var zona = datos.transform.Find("ZonaExposicion");
            var sillasBlancas = zona == null ? Array.Empty<Transform>() : zona.Cast<Transform>().Where(t => t.name.StartsWith("SillaBlanca_")).ToArray();
            v(sillasBlancas.Length == 2, "Dos sillas blancas junto a la mesa.", aud);
            v(datos.accesoConservado.GetComponentsInChildren<Renderer>().Any(r => Transparente(r.sharedMaterial)), "Acceso de vidrio institucional, no madera.", aud);
            foreach (var hoja in datos.accesoConservado.Cast<Transform>().Where(t => t.name.StartsWith("PuertaVidrio_")))
                foreach (var col in hoja.GetComponentsInChildren<Collider>())
                    ContraEntorno(col, raiz, hoja, "Hoja del acceso al auditorio", v);

            var colliders = aud.GetComponentsInChildren<Collider>().Where(c => c.enabled && !c.isTrigger && c.transform != aud.Find("Piso")).ToArray();
            foreach (var mueble in asientos.Concat(mesas).Concat(podios).Select(e => e.transform).Concat(sillasBlancas))
                foreach (var a in mueble.GetComponentsInChildren<Collider>())
                    foreach (var b in colliders.Where(b => !b.transform.IsChildOf(mueble)))
                        SinPenetracion(a, b, "Auditorio " + mueble.name, v);

            Vector3 entrada = aud.InverseTransformPoint(datos.accesoConservado.position);
            float detras = datos.primeraFila - (datos.filas - 1) * datos.pasoFilas - 1.05f;
            bool sectorSur = GeneradorSectorSurFICCT.EstaAplicada(aud.parent);
            Ruta(raiz, sonda, v, "Ingreso auditorio",
                datos.accesoConservado.TransformPoint(new Vector3(0, 0, -0.45f)), datos.accesoConservado.TransformPoint(new Vector3(0, 0, 0.65f)),
                aud.TransformPoint(new Vector3(sectorSur ? entrada.x : -2, 0, sectorSur ? -datos.fondo / 2 + 2 : entrada.z)),
                aud.TransformPoint(new Vector3(-2, 0, sectorSur ? -datos.fondo / 2 + 2 : entrada.z)), aud.TransformPoint(new Vector3(-2, 0, detras)),
                aud.TransformPoint(new Vector3(-datos.ancho / 2 + 0.5f, 0, detras)), aud.TransformPoint(new Vector3(-datos.ancho / 2 + 0.5f, 0, datos.primeraFila + 1)));
            Ruta(raiz, sonda, v, "Perímetro derecho auditorio",
                aud.TransformPoint(new Vector3(-2, 0, sectorSur ? -datos.fondo / 2 + 2 : entrada.z)), aud.TransformPoint(new Vector3(datos.ancho / 2 - 0.5f, 0, sectorSur ? -datos.fondo / 2 + 2 : entrada.z)),
                aud.TransformPoint(new Vector3(datos.ancho / 2 - 0.5f, 0, datos.primeraFila + 1)));
            var rampa = datos.transform.Find("RampaTarima")?.GetComponent<MeshCollider>();
            v(rampa != null, "Rampa de acceso a la tarima baja.", aud);
            if (rampa != null)
            {
                var vertices = rampa.sharedMesh.vertices;
                Vector3 inicio = rampa.transform.TransformPoint((vertices[0] + vertices[1]) / 2);
                Vector3 fin = rampa.transform.TransformPoint((vertices[2] + vertices[3]) / 2);
                Ruta(raiz, sonda, v, "Acceso a tarima", aud.TransformPoint(new Vector3(-datos.ancho / 2 + 0.5f, 0, datos.primeraFila + 1)),
                    inicio, fin, fin + aud.forward * 0.6f);
            }
        }
    }
}
