using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FICCT.Editor
{
    internal static class ValidadorCorreccionesFICCT
    {
        public static void Validar(Transform raiz, FICCTElemento[] elementos, FICCTConfiguracion c, Action<bool, string, Object> v)
        {
            v(!raiz.GetComponentsInChildren<TMP_Text>(true).Any(t => CorreccionesArquitectonicasFICCT.EsLetreroIncorrecto(t.text)),
                "Sin letreros PB / ESCALERAS… ni NO USAR EN INCENDIO; otras señales se conservan.", raiz);
            var frentes = elementos.Where(e => e.tipo == TipoElementoFICCT.FrenteAscensor).ToArray();
            var oficinas = elementos.Where(e => e.tipo == TipoElementoFICCT.OficinaLateral).ToArray();
            var mamparas = elementos.Where(e => e.tipo == TipoElementoFICCT.MamparaAcademica).ToArray();
            v(frentes.Length == 10, "Diez frentes de dos ascensores, exactamente dos por nivel.", raiz);
            v(oficinas.Length == 8, "Ocho oficinas laterales nuevas, ninguna en PB.", raiz);
            v(mamparas.Length == 4, "Cuatro mamparas académicas, ninguna en PB.", raiz);
            v(elementos.Count(e => e.tipo == TipoElementoFICCT.BotoneraAscensor) == 10, "Diez botoneras de llamada, dos por nivel.", raiz);
            var grupoAscensores = raiz.Find("Edificio/Ascensores");
            v(grupoAscensores != null && !grupoAscensores.GetComponentsInChildren<Transform>(true).Any(t => t.name == "ParedGris" || t.name == "Botonera"),
                "Sin paredes ni botoneras de la ubicación antigua de los ascensores.", raiz);
            var admin = raiz.Find("Edificio/PlantaBaja/Oficinas");
            v(admin != null && admin.Find("Recepcion") != null && admin.Find("OficinaAdministrativa") != null,
                "Se conservan recepción y oficinas administrativas originales de PB.", raiz);

            foreach (var nivel in elementos.Where(e => e.tipo == TipoElementoFICCT.Nivel))
            {
                var piso = nivel.transform;
                int n = nivel.piso;
                var zona = piso.Find(GeneradorZonaAscensores.NombreZona);
                v(piso.Cast<Transform>().Count(t => t.name == GeneradorZonaAscensores.NombreZona) == 1, "Sin zona de ascensores duplicada en piso " + n, piso);
                var marco = zona != null ? zona.Find("FrenteComun") : null;
                var par = frentes.Where(e => e.piso == n).OrderBy(e => e.numero).ToArray();
                v(par.Length == 2 && par.Select(e => e.numero).SequenceEqual(new[] { 1, 2 }), "Ascensores 1 y 2 únicos en piso " + n, piso);
                var paredes = elementos.Where(e => e.tipo == TipoElementoFICCT.ParedAscensores && e.piso == n).ToArray();
                v(paredes.Length == 1, "Una única pared gris continua compartida por ambos ascensores, piso " + n, piso);
                if (paredes.Length == 1)
                {
                    var pared = paredes[0];
                    var col = pared.GetComponent<BoxCollider>();
                    var renderer = pared.GetComponent<Renderer>();
                    v(col != null && pared.transform.localScale.x >= GeneradorZonaAscensores.AnchoBloque - 0.01f &&
                        renderer != null && renderer.sharedMaterial == AssetDatabase.LoadAssetAtPath<Material>(FICCTObjetos.Carpeta + "/Materiales/Oscuro.mat"),
                        "Pared gris compartida de ancho completo y con colisión, piso " + n, pared);
                }
                if (marco != null && par.Length == 2)
                {
                    v(Vector3.Distance(marco.localPosition, GeneradorZonaAscensores.PosicionFrente(c)) < 0.01f &&
                        Quaternion.Angle(marco.localRotation, Quaternion.Euler(0, 90, 0)) < 0.1f,
                        "Frente reubicado hacia el núcleo este, mirando a la zona común, piso " + n, marco);
                    for (int i = 0; i < 2; i++)
                    {
                        Vector3 p = marco.InverseTransformPoint(par[i].transform.position);
                        v(Vector3.Distance(p, new Vector3((i == 0 ? -1 : 1) * GeneradorZonaAscensores.SeparacionCentros / 2, 0, 0)) < 0.01f &&
                            Quaternion.Angle(marco.rotation, par[i].transform.rotation) < 0.1f,
                            "Frentes coplanares e integrados, ascensor " + (i + 1) + " piso " + n, par[i]);
                        var baseFrente = frentes.FirstOrDefault(e => e.piso == 0 && e.numero == i + 1);
                        Vector3 posicion = raiz.InverseTransformPoint(par[i].transform.position);
                        Vector3 basePos = baseFrente != null ? raiz.InverseTransformPoint(baseFrente.transform.position) : Vector3.positiveInfinity;
                        v(Mathf.Abs(posicion.x - basePos.x) < 0.01f && Mathf.Abs(posicion.z - basePos.z) < 0.01f,
                            "Alineación vertical con PB, ascensor " + (i + 1) + " piso " + n, par[i]);
                        v(par[i].transform.Cast<Transform>().Count(t => t.name == "HojaDeslizanteBeige") == 2,
                            "Dos hojas beige por ascensor, piso " + n, par[i]);
                        v(par[i].GetComponentsInChildren<TMP_Text>(true).Count(t => t.text == (n == 0 ? "PB" : n.ToString())) == 1,
                            "Indicador de piso conservado sobre cada puerta, piso " + n, par[i]);
                    }
                    var botones = elementos.Where(e => e.tipo == TipoElementoFICCT.BotoneraAscensor && e.piso == n).OrderBy(e => e.numero).ToArray();
                    v(botones.Length == 2 && botones.Select(e => e.numero).SequenceEqual(new[] { 1, 2 }), "Dos botoneras únicas, piso " + n, piso);
                    foreach (var boton in botones)
                    {
                        Vector3 p = marco.InverseTransformPoint(boton.transform.position);
                        // Bordes interiores de los marcos: +/-0.4 m. Todo el panel debe quedar dentro.
                        v(Mathf.Abs(p.x) + 0.065f < 0.4f && p.y >= 1.1f && p.y <= 1.3f && Mathf.Abs(p.z + 0.05f) < 0.01f &&
                            Mathf.Abs(p.x - (boton.numero == 1 ? -0.17f : 0.17f)) < 0.01f,
                            "Botonera central, sin panel exterior, altura 1.1–1.3 m, piso " + n, boton);
                    }
                    var laterales = oficinas.Where(e => e.piso == n).OrderBy(e => e.numero).ToArray();
                    v(laterales.Length == (n == 0 ? 0 : 2), "Oficinas laterales sólo en pisos superiores, piso " + n, piso);
                    foreach (var oficina in laterales)
                    {
                        Vector3 p = marco.InverseTransformPoint(oficina.transform.position);
                        v(Mathf.Abs(p.z) < 0.01f && Quaternion.Angle(oficina.transform.rotation, marco.rotation) < 0.1f &&
                            Mathf.Abs(p.x - (oficina.numero == 1 ? -1 : 1) * (GeneradorZonaAscensores.AnchoBloque / 2 + c.anchoOficinaLateral / 2)) < 0.01f,
                            "Oficina inmediatamente al extremo correcto y en el mismo frente: " + oficina.name, oficina);
                        ValidarOficina(raiz, oficina, v);
                    }
                }
                var accesos = mamparas.Where(e => e.piso == n).ToArray();
                v(accesos.Length == (n == 0 ? 0 : 1), "Mampara sólo en transición académica superior, piso " + n, piso);
                v(piso.Cast<Transform>().Count(t => t.name == "MamparaAccesoPasillo") == (n == 0 ? 0 : 1), "Sin mamparas duplicadas, piso " + n, piso);
                foreach (var acceso in accesos) ValidarMampara(raiz, acceso, v);
                if (n > 0)
                    v(piso.Find("Losas_SinCerrarHuecoEscalera/VentanalCoreEste") == null && zona != null && zona.Find("CierreExteriorNucleoEste") != null,
                        "Abertura del frente este sustituida por cerramiento, sin duplicar el ventanal, piso " + n, piso);
            }
        }

        static bool VidrioTransparente(Transform t)
        {
            var r = t != null ? t.GetComponent<Renderer>() : null;
            var m = r != null ? r.sharedMaterial : null;
            return m != null && m.HasProperty("_Surface") && m.GetFloat("_Surface") == 1 &&
                m.HasProperty("_BaseColor") && m.GetColor("_BaseColor").a > 0 && m.GetColor("_BaseColor").a < 0.4f;
        }

        static void ValidarOficina(Transform raiz, FICCTElemento oficina, Action<bool, string, Object> v)
        {
            var puertas = oficina.GetComponentsInChildren<FICCTElemento>(true).Where(e => e.tipo == TipoElementoFICCT.PuertaVidrioOficina).ToArray();
            v(puertas.Length == 1 && VidrioTransparente(puertas[0].transform.Find("Vidrio")), "Puerta transparente de oficina, no de madera: " + oficina.name, oficina);
            v(VidrioTransparente(oficina.transform.Find("PanelSuperiorFijoVidrio")), "Vidrio superior fijo en oficina: " + oficina.name, oficina);
            var t = oficina.transform;
            var bloqueos = Physics.OverlapBox(t.TransformPoint(new Vector3(0, 1.05f, 0)), new Vector3(0.4f, 0.9f, 0.18f), t.rotation, ~0, QueryTriggerInteraction.Ignore)
                .Where(x => x.transform.IsChildOf(raiz)).ToArray();
            v(bloqueos.Length == 0, "Abertura real transitable de oficina, sin pared detrás de la puerta: " + oficina.name, oficina);
            v(Physics.Raycast(t.TransformPoint(new Vector3(0, 0.6f, 1)), -t.up, out _, 1, ~0, QueryTriggerInteraction.Ignore), "Piso interior real detrás de la puerta: " + oficina.name, oficina);
        }

        static void ValidarMampara(Transform raiz, FICCTElemento acceso, Action<bool, string, Object> v)
        {
            var t = acceso.transform;
            var m = acceso.GetComponent<FICCTMampara>();
            var hojas = acceso.GetComponentsInChildren<FICCTElemento>(true).Where(e => e.tipo == TipoElementoFICCT.HojaMampara).OrderBy(e => e.numero).ToArray();
            v(acceso.configuracion != null && Vector3.Distance(t.localPosition, GeneradorMamparas.Posicion(acceso.configuracion)) < 0.01f,
                "Mampara en la transición de zona común, antes de la primera aula, piso " + acceso.piso, acceso);
            v(hojas.Length == 4 && hojas.Select(e => e.numero).SequenceEqual(new[] { 1, 2, 3, 4 }), "Cuatro hojas móviles únicas, no dos puertas con paneles laterales fijos.", acceso);
            v(m != null && m.pivotes != null && m.pivotes.Length == 4 && m.pivotes.All(p => p != null) && m.pivotes.Distinct().Count() == 4,
                "Cuatro pivotes individuales configurables desde Inspector.", acceso);
            v(t.Find("ParIzquierdo") != null && t.Find("ParIzquierdo").childCount == 2 && t.Find("ParDerecho") != null && t.Find("ParDerecho").childCount == 2,
                "Dos pares independientes, cada uno con dos puertas.", acceso);
            v(t.GetComponents<Collider>().Length == 0, "Sin collider global atravesando la mampara.", acceso);
            v(t.Find("MarcoExterior") != null && t.Find("MarcoExterior").GetComponentsInChildren<BoxCollider>(true).Count(b => b.enabled && !b.isTrigger) >= 4 &&
                t.Find("MarcoCentral") != null && t.Find("MarcoCentral").GetComponentInChildren<BoxCollider>() != null,
                "Perfiles fijos exteriores y central con colisiones.", acceso);
            if (m == null || hojas.Length != 4 || m.pivotes == null || m.pivotes.Length != 4 || m.pivotes.Any(p => p == null)) return;
            bool medidasValidas = m.anchoHoja >= 0.8f && m.anchoHoja <= 0.9f && m.alturaHoja >= 2.1f && m.alturaHoja <= 2.2f &&
                m.anguloApertura >= 85 && m.anguloApertura <= 90;
            v(medidasValidas, "Dimensiones y ángulo de mampara dentro de los rangos arquitectónicos acordados, piso " + acceso.piso, acceso);
            if (!medidasValidas) return;
            float interior = GeneradorMamparas.CentroPerfil / 2 + GeneradorMamparas.Holgura;
            float extremo = interior + 2 * m.anchoHoja + GeneradorMamparas.Holgura;
            float[] posiciones = { -extremo, -interior, interior, extremo };
            for (int i = 0; i < 4; i++)
            {
                var pivote = hojas[i].transform;
                float signo = i % 2 == 0 ? 1 : -1;
                v(m.pivotes[i] == pivote && Mathf.Abs(pivote.localPosition.x - posiciones[i]) < 0.005f && Mathf.Abs(pivote.localPosition.z) < 0.005f,
                    "Pivote en borde de bisagras " + (signo > 0 ? "izquierdas" : "derechas") + ", puerta " + (i + 1), pivote);
                var manija = pivote.Find("Manija");
                v(manija != null && Mathf.Abs(manija.localPosition.x - signo * (m.anchoHoja - 0.12f)) < 0.005f,
                    "Manija en borde opuesto, cercana a la otra manija de su par, puerta " + (i + 1), pivote);
                v(VidrioTransparente(pivote.Find("Vidrio")), "Hoja transparente de vidrio, puerta " + (i + 1), pivote);
                var cuerpo = pivote.Find("Collider")?.GetComponent<BoxCollider>();
                var tirador = pivote.Find("Manija")?.GetComponent<BoxCollider>();
                v(cuerpo != null && !cuerpo.isTrigger && cuerpo.enabled &&
                    Vector3.Distance(cuerpo.center, new Vector3(signo * m.anchoHoja / 2, m.alturaHoja / 2, 0)) < 0.005f &&
                    Mathf.Abs(cuerpo.size.x - m.anchoHoja) < 0.005f && Mathf.Abs(cuerpo.size.y - m.alturaHoja) < 0.005f &&
                    Mathf.Abs(cuerpo.size.z - 0.06f) < 0.005f,
                    "Collider de hoja que acompaña el pivote y bloquea el vidrio cerrado, puerta " + (i + 1), pivote);
                v(tirador != null && tirador.enabled && !tirador.isTrigger, "Manija con envolvente física propia, puerta " + (i + 1), pivote);
                bool abierto = m.apertura == AperturaMampara.AmbosParesAbiertos ||
                    (i < 2 && m.apertura == AperturaMampara.ParIzquierdoAbierto) || (i >= 2 && m.apertura == AperturaMampara.ParDerechoAbierto);
                v(Quaternion.Angle(pivote.localRotation, Quaternion.Euler(0, abierto ? signo * m.anguloApertura : 0, 0)) < 0.1f,
                    "Rotación coherente con configuración de apertura, puerta " + (i + 1), pivote);
            }
            bool geometriaCompleta = m.pivotes.All(p => p.Find("Collider")?.GetComponent<BoxCollider>() != null) && t.Find("MarcoExterior") != null &&
                t.Find("MarcoCentral")?.GetComponentInChildren<BoxCollider>() != null &&
                t.Find("MarcoExterior").GetComponentsInChildren<BoxCollider>().Count(b => b.name == "MontanteExterior") == 2;
            v(geometriaCompleta, "Geometría completa para medir ambos pasos y probar A–D, piso " + acceso.piso, acceso);
            if (geometriaCompleta) GeometriaMamparasFICCT.Validar(raiz, acceso, m, v);
        }
    }
}
