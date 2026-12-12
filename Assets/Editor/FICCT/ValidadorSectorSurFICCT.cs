using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FICCT.Editor
{
    internal static class ValidadorSectorSurFICCT
    {
        [MenuItem("FICCT/Heredado/Validar Sector Sur Ascensores", priority = 13)]
        static void Menu()
        {
            if (ReconstruccionDefinitivaFICCT.HerramientaHeredada()) return;
            var raiz = ValidadorFICCT.BuscarRaiz();
            if (raiz == null) { Debug.LogError("Abra FICCT236."); return; }
            int pruebas = 0, errores = 0;
            Validar(raiz, (bien, mensaje, objeto) => { pruebas++; if (!bien) { errores++; Debug.LogError("[FICCT SUR] " + mensaje, objeto); } });
            Debug.Log($"Sector sur: {pruebas - errores}/{pruebas} verificaciones; {errores} errores. Pendiente recorrido real en Play.", raiz);
        }

        public static void Validar(Transform raiz, Action<bool, string, Object> v)
        {
            var elementos = raiz.GetComponentsInChildren<FICCTElemento>(true);
            var c = elementos.FirstOrDefault(e => e.tipo == TipoElementoFICCT.Nivel)?.configuracion;
            v(c != null, "Configuracion presente.", raiz);
            if (c == null) return;
            FICCTObjetos.C = c;
            var sectores = elementos.Where(e => e.tipo == TipoElementoFICCT.SectorSurAscensores).OrderBy(e => e.piso).ToArray();
            v(sectores.Length == 4 && sectores.Select(e => e.piso).SequenceEqual(new[] { 1, 2, 3, 4 }), "Cuatro sectores alineados P1-P4, ninguno en PB.", raiz);
            var exterior = raiz.Find("Exteriores");
            var mastiles = exterior == null ? Array.Empty<Transform>() : exterior.Cast<Transform>().Where(t => t.name == "MastilBandera").OrderBy(t => t.localPosition.x).ToArray();
            v(mastiles.Length == 3, "Tres mastiles en la explanada.", raiz);
            for (int i = 0; i < mastiles.Length; i++)
            {
                var bandera = exterior.Find("BanderaDecorativa_" + i);
                v(Vector3.Distance(mastiles[i].localPosition, new Vector3(-17 + 7 * i, 2.6f, -28)) < 0.01f && Vector3.Distance(mastiles[i].localScale, new Vector3(0.06f, 6, 0.06f)) < 0.001f &&
                    bandera != null && Vector3.Distance(bandera.localPosition, new Vector3(-16.4f + 7 * i, 4.6f, -28)) < 0.01f,
                    "Bandera " + i + ": fila alineada y equidistante de 7 m, misma altura/apariencia; fuera de la terraza.", mastiles[i]);
            }
            var temporal = new GameObject("FICCT_Sur_Sonda") { hideFlags = HideFlags.HideAndDontSave };
            temporal.transform.position = Vector3.down * 10000;
            var sonda = temporal.AddComponent<BoxCollider>(); sonda.size = new Vector3(0.66f, 1.15f, 0.66f);
            try
            {
                Physics.SyncTransforms();
                foreach (var sector in sectores)
                {
                    int n = sector.piso;
                    var piso = sector.transform.parent;
                    v(piso.GetComponent<FICCTElemento>()?.piso == n && sector.name == GeneradorSectorSurFICCT.Nombre && sector.transform.localPosition.sqrMagnitude < 0.000001f && Quaternion.Angle(sector.transform.localRotation, Quaternion.identity) < 0.01f && Vector3.Distance(sector.transform.localScale, Vector3.one) < 0.001f,
                        "P" + n + ": sector en coordenadas originales del nivel.", sector);
                    v(piso.Find("Losas_SinCerrarHuecoEscalera/VentanalSurCoreEste") == null, "P" + n + ": ventanal sur sustituido por portal; sin vidrio invisible tapando el acceso.", piso);
                    var losa = sector.transform.Find("LosaAmpliacion")?.GetComponent<BoxCollider>();
                    var centro = new Vector3(GeneradorSectorSurFICCT.CentroX, -0.07f, (GeneradorSectorSurFICCT.Norte + GeneradorSectorSurFICCT.Sur) / 2);
                    var tamano = new Vector3(GeneradorSectorSurFICCT.Este - GeneradorSectorSurFICCT.Oeste, 0.14f, GeneradorSectorSurFICCT.Norte - GeneradorSectorSurFICCT.Sur);
                    v(losa != null && losa.enabled && !losa.isTrigger && Vector3.Distance(losa.transform.localPosition, centro) < 0.001f && Vector3.Distance(losa.transform.localScale, tamano) < 0.001f,
                        "P" + n + ": losa sur completa y alineada, fuera del corredor academico.", sector);
                    float alto = c.alturaInterior - 0.05f, finB = GeneradorSectorSurFICCT.Este - 0.08f;
                    v(CajaReconocida(sector.transform.Find("CierreOficinaB"), new Vector3((GeneradorSectorSurFICCT.PortalDer + finB) / 2, alto / 2, -12), new Vector3(finB - GeneradorSectorSurFICCT.PortalDer, alto, 0.08f)) &&
                        CajaReconocida(sector.transform.Find("DintelPortalHall"), new Vector3((GeneradorSectorSurFICCT.PortalIzq + GeneradorSectorSurFICCT.PortalDer) / 2, (2.5f + alto) / 2, -12), new Vector3(GeneradorSectorSurFICCT.PortalDer - GeneradorSectorSurFICCT.PortalIzq, alto - 2.5f, 0.08f)),
                        "P" + n + ": oficina B sigue cerrada; portal solo frente al hall.", sector);
                    var oficinas = sector.GetComponentsInChildren<FICCTElemento>(true).Where(e => e.tipo == TipoElementoFICCT.OficinaSectorSur).ToArray();
                    var terrazas = sector.GetComponentsInChildren<FICCTElemento>(true).Where(e => e.tipo == TipoElementoFICCT.TerrazaSectorSur).ToArray();
                    v(oficinas.Length == (n == 2 || n == 3 ? 2 : 0) && oficinas.All(e => e.piso == n) &&
                        (!(n == 2 || n == 3) || oficinas.Select(e => e.numero).OrderBy(x => x).SequenceEqual(new[] { 1, 2 })) &&
                        terrazas.Length == (n == 1 ? 1 : 0),
                        "P" + n + ": uso exclusivo correcto (P1 terraza; P2/P3 oficinas; P4 vestibulo y salon auditorio).", sector);
                    if (n == 1)
                        v(sector.transform.Find("TerrazaAbierta")?.GetComponentsInChildren<Collider>().Length > 0 && sector.transform.Find("CubiertaSector") == null && sector.transform.Find("CierreLateral") == null,
                            "P1: terraza con barandas, sin paredes laterales ni mobiliario de aula/oficina.", sector);
                    float x = (GeneradorSectorSurFICCT.PortalIzq + GeneradorSectorSurFICCT.PortalDer) / 2;
                    Ruta(raiz, piso, sonda, v, "P" + n + " hall -> vestibulo sur", new Vector3(x, 0, -10.8f), new Vector3(x, 0, -13.5f));
                    if (n < 4)
                    {
                        Ruta(raiz, piso, sonda, v, "P" + n + " galeria/terraza sur", new Vector3(x, 0, -13.5f), new Vector3(GeneradorSectorSurFICCT.Oeste + 1.2f, 0, -13.5f),
                            new Vector3(GeneradorSectorSurFICCT.Oeste + 1.2f, 0, GeneradorSectorSurFICCT.Sur + 1));
                        foreach (var oficina in oficinas)
                        {
                            var puerta = oficina.transform.Find("AccesoOficinaSur/PuertaOficinaSur");
                            v(puerta != null && oficina.GetComponentsInChildren<Collider>().Length > 0, "P" + n + ": oficina sur con puerta y colision.", oficina);
                            float z = piso.InverseTransformPoint(oficina.transform.position).z;
                            Ruta(raiz, piso, sonda, v, "P" + n + " acceso " + oficina.name, new Vector3(GeneradorSectorSurFICCT.Oeste + 1.2f, 0, z), new Vector3(GeneradorSectorSurFICCT.Oeste + 3.8f, 0, z));
                            if (puerta != null)
                                foreach (var col in puerta.GetComponentsInChildren<Collider>()) ContraPreservados(raiz, puerta, col, n, v);
                        }
                    }
                    foreach (var pieza in sector.GetComponentsInChildren<Collider>())
                        ContraPreservados(raiz, sector.transform, pieza, n, v);
                }
                var auds = elementos.Where(e => e.tipo == TipoElementoFICCT.Auditorio && e.piso == 4).ToArray();
                v(auds.Length == 1, "Un unico salon auditorio en P4.", raiz);
                if (auds.Length == 1)
                {
                    var aud = auds[0].transform;
                    var piso = aud.parent;
                    var esperado = new Vector3(GeneradorSectorSurFICCT.CentroX, 0, GeneradorSectorSurFICCT.FrenteAuditorio - GeneradorAuditorioPiso4.Fondo / 2);
                    v(Vector3.Distance(aud.localPosition, esperado) < 0.01f && Quaternion.Angle(aud.localRotation, Quaternion.Euler(0, 180, 0)) < 0.01f,
                        "P4: auditorio al sur de ascensores, NO en modulos academicos junto a LAB 46.", aud);
                    var datos = aud.GetComponentInChildren<FICCTAuditorio>();
                    var acceso = datos != null ? datos.accesoConservado : null;
                    var entrada = acceso != null ? piso.InverseTransformPoint(acceso.position) : Vector3.zero;
                    v(acceso != null && Mathf.Abs(entrada.z - GeneradorSectorSurFICCT.FrenteAuditorio) < 0.01f && entrada.x > GeneradorSectorSurFICCT.PortalIzq && entrada.x < GeneradorSectorSurFICCT.PortalDer,
                        "P4: acceso posterior desde vestibulo sur, no desde corredor de laboratorios.", aud);
                    if (acceso != null)
                        Ruta(raiz, piso, sonda, v, "P4 vestibulo -> salon auditorio", new Vector3(entrada.x, 0, -13.5f), entrada + new Vector3(0, 0, -1.5f));
                    foreach (var pieza in aud.GetComponentsInChildren<Collider>()) ContraPreservados(raiz, aud, pieza, 4, v);
                    v(piso.Find("ApoyoLaboratorios_2") != null && piso.Find("ApoyoLaboratorios_3") != null,
                        "P4: modulos originales de apoyo recuperados, sin auditorio en esa linea.", piso);
                    var lab46 = piso.Find("Aula_46")?.GetComponent<FICCTElemento>();
                    v(lab46 != null && lab46.laboratorio && lab46.tipo == TipoElementoFICCT.Aula,
                        "LAB 46 permanece independiente, con uso de laboratorio.", piso);
                }
                ValidadorRevision2FICCT.Auditorio(raiz, elementos, sonda, v);
            }
            finally { Object.DestroyImmediate(temporal); Physics.SyncTransforms(); }
        }

        static string Datos(Collider c)
        {
            var caja = c as BoxCollider;
            return GeometriaMamparasFICCT.Ruta(c.transform) + "; posicion=" + c.transform.position.ToString("F4") +
                "; centro=" + c.bounds.center.ToString("F4") + "; bounds.size=" + c.bounds.size.ToString("F4") +
                "; escala local=" + c.transform.localScale.ToString("F4") + "; escala global=" + c.transform.lossyScale.ToString("F4") +
                (caja != null ? "; BoxCollider.size=" + caja.size.ToString("F4") + "; center local=" + caja.center.ToString("F4") : "");
        }

        static bool CajaReconocida(Transform t, Vector3 centro, Vector3 tamano)
        {
            var col = t != null ? t.GetComponent<BoxCollider>() : null;
            return col != null && col.enabled && !col.isTrigger && t.gameObject.activeInHierarchy && col.center.sqrMagnitude < 0.000001f && Vector3.Distance(col.size, Vector3.one) < 0.001f &&
                Vector3.Distance(t.localPosition, centro) < 0.001f && Vector3.Distance(t.localScale, tamano) < 0.001f && Quaternion.Angle(t.localRotation, Quaternion.identity) < 0.01f;
        }

        static bool ApoyoAcabadoAuditorio(Transform raiz, Collider a, Collider b, int piso)
        {
            // La consulta recorre primero la losa y despues el auditorio: el
            // mismo par debe clasificarse igual en AMBOS sentidos. No basta
            // con que dos colliders se llamen Piso/LosaAmpliacion.
            if (piso != 4) return false;
            var nivel = raiz.Find("Edificio/Piso_4");
            var sector = nivel != null ? nivel.Find(GeneradorSectorSurFICCT.Nombre) : null;
            var auditorio = nivel != null ? nivel.Find("Auditorio") : null;
            var losa = sector != null ? sector.Find("LosaAmpliacion")?.GetComponent<BoxCollider>() : null;
            var acabado = auditorio != null ? auditorio.Find("Piso")?.GetComponent<BoxCollider>() : null;
            if (losa == null || acabado == null || !((a == losa && b == acabado) || (a == acabado && b == losa))) return false;
            if (Vector3.Distance(nivel.lossyScale, Vector3.one) > 0.001f ||
                sector.localPosition.sqrMagnitude > 0.000001f || Quaternion.Angle(sector.localRotation, Quaternion.identity) > 0.01f ||
                Vector3.Distance(sector.localScale, Vector3.one) > 0.001f || Vector3.Distance(auditorio.localScale, Vector3.one) > 0.001f ||
                Vector3.Distance(auditorio.localPosition, new Vector3(GeneradorSectorSurFICCT.CentroX, 0,
                    GeneradorSectorSurFICCT.FrenteAuditorio - GeneradorAuditorioPiso4.Fondo / 2)) > 0.001f ||
                Quaternion.Angle(auditorio.localRotation, Quaternion.Euler(0, 180, 0)) > 0.01f) return false;
            // Losa: Y=-0.14..0. Acabado: Y=-0.005..0.015 del nivel.
            // Los 5 mm inferiores del acabado estan alojados en SU losa;
            // la huella del acabado queda contenida y no se corta ningun piso.
            return CajaReconocida(losa.transform,
                new Vector3(GeneradorSectorSurFICCT.CentroX, -0.07f, (GeneradorSectorSurFICCT.Norte + GeneradorSectorSurFICCT.Sur) / 2),
                new Vector3(GeneradorSectorSurFICCT.Este - GeneradorSectorSurFICCT.Oeste, 0.14f, GeneradorSectorSurFICCT.Norte - GeneradorSectorSurFICCT.Sur)) &&
                CajaReconocida(acabado.transform, new Vector3(0, 0.005f, 0), new Vector3(GeneradorSectorSurFICCT.AnchoAuditorio, 0.02f, GeneradorAuditorioPiso4.Fondo));
        }

        static void ContraPreservados(Transform raiz, Transform conjunto, Collider a, int piso, Action<bool, string, Object> v)
        {
            Physics.SyncTransforms();
            var b = a.bounds;
            foreach (var col in Physics.OverlapBox(b.center, b.extents + Vector3.one * 0.002f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
            {
                if (col == a || col.transform.IsChildOf(conjunto) || col.GetComponentInParent<ControladorPrimeraPersona>() != null) continue;
                if (Physics.ComputePenetration(a, a.transform.position, a.transform.rotation, col, col.transform.position, col.transform.rotation, out _, out float d) && d > 0.001f)
                {
                    bool acabadoSobreLosa = ApoyoAcabadoAuditorio(raiz, a, col, piso);
                    bool apoyoViga = a.name == "LosaAmpliacion" && col.name == "VigaTestero" && col.transform.parent == raiz.Find("Edificio/Fachada");
                    // Se conservan los limites anteriores: 6 mm para acabado,
                    // 141 mm para el apoyo losa/viga. No ampliar tolerancias.
                    v((acabadoSobreLosa && d <= 0.006f) || (apoyoViga && d <= 0.141f),
                        "P" + piso + ": interpenetracion fisica real, pieza sur contra geometria preservada/adyacente.\nA: " + Datos(a) + "\nB: " + Datos(col) +
                        $"\nProfundidad={d:F6} m; causa: volumenes solapados fuera del apoyo constructivo reconocido o con dimensiones/poses no reconocidas.", a);
                }
            }
        }

        static void Ruta(Transform raiz, Transform piso, BoxCollider sonda, Action<bool, string, Object> v, string zona, params Vector3[] puntos)
        {
            for (int j = 0; j < puntos.Length - 1; j++)
            {
                int muestras = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(puntos[j], puntos[j + 1]) / 0.3f));
                for (int i = 0; i <= muestras; i++)
                {
                    Physics.SyncTransforms();
                    var pie = piso.TransformPoint(Vector3.Lerp(puntos[j], puntos[j + 1], (float)i / muestras));
                    bool apoyo = Physics.Raycast(pie + piso.up * 0.3f, -piso.up, out var hit, 0.5f, ~0, QueryTriggerInteraction.Ignore) && hit.transform.IsChildOf(raiz) && Mathf.Abs(Vector3.Dot(hit.point - pie, piso.up)) < 0.05f;
                    v(apoyo, zona + ": apoyo continuo; pie=" + pie.ToString("F4") + "; impacto=" + (hit.collider != null ? Datos(hit.collider) : "ninguno"), piso);
                    var centro = pie + piso.up * 1.325f;
                    foreach (var col in Physics.OverlapBox(centro, sonda.size / 2, piso.rotation, ~0, QueryTriggerInteraction.Ignore))
                        if (col.GetComponentInParent<ControladorPrimeraPersona>() == null && Physics.ComputePenetration(sonda, centro, piso.rotation, col, col.transform.position, col.transform.rotation, out _, out float d) && d > 0.001f)
                            v(false, zona + ": ruta obstruida; pie=" + pie.ToString("F4") + "; centro sonda=" + centro.ToString("F4") + "\n" + Datos(col) + $"\nProfundidad={d:F6} m; causa: collider invade el paso.", col);
                }
            }
        }
    }
}
