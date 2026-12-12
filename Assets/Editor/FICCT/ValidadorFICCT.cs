using System;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FICCT.Editor
{
    public static class ValidadorFICCT
    {
        public static Transform BuscarRaiz()
        {
            return SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == "FICCT236")?.transform;
        }

        [MenuItem("FICCT/Validar Facultad", priority = 10)]
        public static void ValidarMenu()
        {
            var raiz = BuscarRaiz();
            if (raiz == null) { Debug.LogError("FICCT: abra y active la escena FICCT236 antes de validar."); return; }
            Validar(raiz);
        }

        public static bool Validar(Transform raiz)
        {
            if (ValidadorDefinitivoFICCT.EsDefinitiva(raiz)) return ValidadorDefinitivoFICCT.Validar(raiz);
            int errores = 0, pruebas = 0;
            Action<bool, string, UnityEngine.Object> verificar = (condicion, mensaje, contexto) =>
            {
                pruebas++;
                if (!condicion) { errores++; Debug.LogError("[FICCT ERROR] " + mensaje, contexto); }
            };
            var elementos = raiz.GetComponentsInChildren<FICCTElemento>(true);
            var niveles = elementos.Where(e => e.tipo == TipoElementoFICCT.Nivel).ToArray();
            var aulas = elementos.Where(e => e.tipo == TipoElementoFICCT.Aula).ToArray();
            var configuracion = niveles.FirstOrDefault()?.configuracion;
            verificar(configuracion != null, "Debe existir configuración del escenario.", raiz);
            if (configuracion == null) return false;
            verificar(niveles.Length == 5 && niveles.Select(e => e.piso).OrderBy(p => p).SequenceEqual(new[] { 0, 1, 2, 3, 4 }), "Cinco niveles únicos: PB, 1, 2, 3, 4.", raiz);
            verificar(aulas.Length == 28, "Deben existir exactamente 28 aulas.", raiz);
            verificar(aulas.Count(a => !a.laboratorio) == 22, "Deben existir 22 aulas normales.", raiz);
            verificar(aulas.Count(a => a.laboratorio) == 6, "Deben existir seis laboratorios.", raiz);
            for (int nivel = 0; nivel < 5; nivel++)
            {
                var habitaciones = aulas.Where(a => a.piso == nivel).ToArray();
                int cantidad = GeneradorEdificio.Cantidades[nivel];
                verificar(habitaciones.Length == cantidad, $"Piso {nivel}: cantidad esperada {cantidad}.", raiz);
                verificar(habitaciones.Select(a => a.numero).OrderBy(n => n).SequenceEqual(Enumerable.Range(nivel * 10 + 1, cantidad)), $"Piso {nivel}: numeración exacta sin duplicados.", raiz);
                var banos = elementos.Where(e => e.tipo == TipoElementoFICCT.Bano && e.piso == nivel).ToArray();
                verificar(banos.Length == (nivel == 0 ? 0 : 2), $"Piso {nivel}: dos baños superiores y ninguno de ese par en PB.", raiz);
                if (nivel > 0)
                {
                    var hombres = banos.FirstOrDefault(e => e.numero == 0);
                    var mujeres = banos.FirstOrDefault(e => e.numero == 1);
                    verificar(hombres != null && mujeres != null && hombres.transform.position.x < mujeres.transform.position.x,
                        "Hombres izquierda / mujeres derecha mirando hacia +Z, piso " + nivel, raiz);
                }
                int descansos = elementos.Count(e => e.tipo == TipoElementoFICCT.Descanso && e.piso == nivel);
                verificar(descansos == (nivel == 1 || nivel == 2 ? 1 : 0), "Áreas de descanso sólo en pisos 1 y 2: piso " + nivel, raiz);
            }
            verificar(elementos.Count(e => e.tipo == TipoElementoFICCT.Bano) == 8, "Ocho baños en total.", raiz);
            verificar(elementos.Count(e => e.tipo == TipoElementoFICCT.Ascensor) == 2, "Dos ascensores decorativos, no diez ascensores independientes.", raiz);
            var escaleras = elementos.Where(e => e.tipo == TipoElementoFICCT.TramoEscalera).ToArray();
            verificar(escaleras.Length == 4, "Cuatro conexiones de escaleras.", raiz);
            for (int nivel = 0; nivel < 4; nivel++)
            {
                var conexion = escaleras.FirstOrDefault(e => e.piso == nivel && e.numero == nivel + 1);
                verificar(escaleras.Count(e => e.piso == nivel && e.numero == nivel + 1) == 1 && conexion != null && conexion.GetComponentsInChildren<MeshCollider>().Length == 2,
                    $"Escalera {nivel} a {nivel + 1}: dos rampas de colisión presentes.", raiz);
            }
            verificar(elementos.Count(e => e.tipo == TipoElementoFICCT.SalidaVirtual) == 2, "Dos salidas virtuales.", raiz);
            verificar(elementos.Count(e => e.tipo == TipoElementoFICCT.Plazuela) == 1, "Una plazuela exterior.", raiz);
            verificar(raiz.GetComponent<NavMeshSurface>() != null, "Superficie NavMesh preparada.", raiz);
            var jugadores = raiz.GetComponentsInChildren<ControladorPrimeraPersona>(true);
            verificar(jugadores.Length == 1, "Un único jugador con el controlador original.", raiz);
            foreach (var jugador in jugadores)
            {
                foreach (string campo in new[] { "camara", "accionMover", "accionMirar", "accionCorrer" })
                    verificar(ReferenciaValida(jugador, campo, raiz), "Referencia del jugador: " + campo, jugador);
                var salud = jugador.GetComponent<SaludJugador>();
                verificar(salud != null && jugador.GetComponent<LimiteEscenario>() != null && jugador.GetComponent<CharacterController>() != null,
                    "Se conservan salud, límites y CharacterController.", jugador);
                if (salud != null)
                    foreach (string campo in new[] { "controlador", "barraVida", "pantallaRoja", "llamasEnVista", "sonidoQuemadura", "mensajeFinal" })
                        verificar(ReferenciaValida(salud, campo, raiz), "Referencia de salud sin enlaces a otra escena: " + campo, salud);
            }

            Physics.SyncTransforms();
            for (int nivel = 1; nivel < 5; nivel++)
            {
                Vector3 centroHueco = raiz.TransformPoint(new Vector3(-configuracion.BordeEdificio + 2.2f,
                    nivel * configuracion.separacionPisos + 0.035f, -5));
                var losas = Physics.OverlapBox(centroHueco, new Vector3(0.35f, 0.025f, 0.35f), raiz.rotation, ~0, QueryTriggerInteraction.Ignore)
                    .Where(c => c.transform.IsChildOf(raiz)).ToArray();
                verificar(losas.Length == 0, "Hueco de losa libre en el núcleo de escalera, piso " + nivel, raiz);
            }
            foreach (var aula in aulas)
            {
                var t = aula.transform;
                verificar(aula.laboratorio == (aula.piso == 4), "Computación únicamente en cuarto piso: " + aula.name, aula);
                verificar(t.parent.GetComponent<FICCTElemento>()?.piso == aula.piso, "El aula pertenece a su nivel correcto: " + aula.name, aula);
                var puertas = aula.GetComponentsInChildren<FICCTElemento>(true).Where(e => e.tipo == TipoElementoFICCT.PuertaAula).ToArray();
                verificar(puertas.Length == 1, "Una única puerta de aula: " + aula.name, aula);
                if (puertas.Length == 1)
                {
                    Vector3 p = t.InverseTransformPoint(puertas[0].transform.position);
                    verificar(Mathf.Abs(p.x - configuracion.anchoAula / 2) < 0.02f && Mathf.Abs(p.z + 4.1f) < 0.02f,
                        "Puerta en pared derecha posterior (X=ancho/2, Z=-4.1): " + aula.name, puertas[0]);
                    Vector3 centro = t.TransformPoint(new Vector3(configuracion.anchoAula / 2, 1.05f, -4.1f));
                    var bloqueos = Physics.OverlapBox(centro, new Vector3(0.25f, 0.95f, configuracion.anchoPuerta / 2 - 0.14f), t.rotation, ~0, QueryTriggerInteraction.Ignore)
                        .Where(c => c.transform.IsChildOf(raiz)).ToArray();
                    verificar(bloqueos.Length == 0, "Abertura libre de colliders: " + aula.name + (bloqueos.Length > 0 ? " bloqueada por " + bloqueos[0].name : ""), puertas[0]);
                    Vector3 fuera = t.TransformPoint(new Vector3(configuracion.anchoAula / 2 + 0.5f, 0.8f, -4.1f));
                    verificar(Physics.Raycast(fuera, Vector3.down, out _, 1, ~0, QueryTriggerInteraction.Ignore), "Piso al salir del aula: " + aula.name, aula);
                }
                var pizarras = aula.GetComponentsInChildren<FICCTElemento>(true).Where(e => e.tipo == TipoElementoFICCT.Pizarra).ToArray();
                verificar(pizarras.Length == 1, "Una pizarra frontal en " + aula.name, aula);
                if (pizarras.Length == 1)
                {
                    Vector3 p = t.InverseTransformPoint(pizarras[0].transform.position);
                    verificar(p.x > 0 && Mathf.Abs(p.z - configuracion.largoAula / 2) < 0.25f &&
                        Vector3.Dot(pizarras[0].transform.forward, t.forward) > 0.99f,
                        "Pizarra desplazada a la derecha, sobre +Z y mirando al interior: " + aula.name, pizarras[0]);
                }
                int equipos = aula.GetComponentsInChildren<FICCTElemento>(true).Count(e => e.tipo == TipoElementoFICCT.Computadora);
                verificar(equipos == (aula.laboratorio ? 10 * configuracion.sillasPorMesa + 1 : 0), "Equipos completos por puesto, sólo en laboratorios: " + aula.name, aula);
                foreach (string grupo in new[] { "Estructura", "Ventanas", "Puerta", "MobiliarioDocente", "MobiliarioEstudiantes", "Iluminacion", "Decoracion" })
                    verificar(t.Find(grupo) != null, "Grupo " + grupo + " en " + aula.name, aula);
                var escritorio = t.Find("MobiliarioDocente/EscritorioDocente");
                verificar(escritorio != null && Vector3.Distance(escritorio.localPosition, new Vector3(-2.5f, 0, 3.7f)) < 0.02f,
                    "Docente delante a la izquierda: " + aula.name, aula);
                var mesas = t.Find("MobiliarioEstudiantes");
                if (mesas != null)
                {
                    verificar(mesas.Cast<Transform>().Count(m => m.name.StartsWith("Mesa_")) == 10, "Dos bloques de cinco mesas: " + aula.name, aula);
                    verificar(mesas.Cast<Transform>().Where(m => m.name.StartsWith("Silla_")).All(s => Vector3.Dot(s.forward, t.forward) > 0.99f),
                        "Sillas mirando al frente local: " + aula.name, aula);
                }
            }

            ValidadorCorreccionesFICCT.Validar(raiz, elementos, configuracion, verificar);
            if (ValidadorRevision2FICCT.EstaAplicada(raiz)) ValidadorRevision2FICCT.Validar(raiz, verificar);
            if (raiz.GetComponentsInChildren<FICCTElemento>(true).Any(e => e.tipo == TipoElementoFICCT.SectorSurAscensores))
                ValidadorSectorSurFICCT.Validar(raiz, verificar);
            int faltantes = raiz.GetComponentsInChildren<Transform>(true).Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
            verificar(faltantes == 0, "Ningún Missing Script en objetos generados, incluido jugador/HUD y prefabs originales.", raiz);
            Debug.Log($"[FICCT] Validación estructural: {pruebas - errores}/{pruebas} verificaciones correctas; {errores} errores. " +
                "No sustituye la inspección visual, el horneado NavMesh ni la prueba real en Play.", raiz);
            return errores == 0;
        }

        static bool ReferenciaValida(Component componente, string campo, Transform raiz)
        {
            var propiedad = new SerializedObject(componente).FindProperty(campo);
            if (propiedad == null || propiedad.objectReferenceValue == null) return false;
            var referencia = propiedad.objectReferenceValue;
            if (referencia is Component c) return c.gameObject.scene == raiz.gameObject.scene;
            if (referencia is GameObject g) return g.scene == raiz.gameObject.scene;
            return EditorUtility.IsPersistent(referencia);
        }
    }
}
