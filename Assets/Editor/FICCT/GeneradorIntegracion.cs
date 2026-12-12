using System;
using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using static FICCT.Editor.FICCTObjetos;
using Object = UnityEngine.Object;

namespace FICCT.Editor
{
    internal static class GeneradorIntegracion
    {
        public static void Referencia(Object componente, string campo, Object valor)
        {
            var serializado = new SerializedObject(componente);
            var propiedad = serializado.FindProperty(campo);
            if (propiedad == null) throw new InvalidOperationException("No existe el campo original: " + campo);
            propiedad.objectReferenceValue = valor;
            serializado.ApplyModifiedPropertiesWithoutUndo();
        }

        public static ControladorPrimeraPersona CopiarJugadorYHUD(Transform raiz)
        {
            Scene destino = raiz.gameObject.scene;
            Scene original = EditorSceneManager.OpenScene("Assets/Scenes/Escenario.unity", OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(destino);
                var controladorOriginal = original.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<ControladorPrimeraPersona>(true)).Single();
                var saludOriginal = controladorOriginal.GetComponent<SaludJugador>();
                if (saludOriginal == null) throw new InvalidOperationException("El jugador original no tiene SaludJugador.");
                var barra = new SerializedObject(saludOriginal).FindProperty("barraVida").objectReferenceValue as Component;
                if (barra == null) throw new InvalidOperationException("Falta la barra de vida en la escena original.");
                var hudOriginal = barra.transform.root.gameObject;
                var jugador = Object.Instantiate(controladorOriginal.gameObject, raiz);
                jugador.name = "Jugador";
                var hud = Object.Instantiate(hudOriginal, raiz);
                hud.name = "HUD";
                // Instantiate remapea referencias internas, pero las que cruzan Jugador/HUD se remapean aquí.
                var mapa = new Dictionary<Object, Object>();
                Mapear(controladorOriginal.transform, jugador.transform, mapa);
                Mapear(hudOriginal.transform, hud.transform, mapa);
                foreach (var componente in jugador.GetComponentsInChildren<Component>(true).Concat(hud.GetComponentsInChildren<Component>(true)))
                {
                    if (componente == null) continue;
                    var s = new SerializedObject(componente);
                    var p = s.GetIterator();
                    while (p.Next(true))
                        if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue != null && mapa.TryGetValue(p.objectReferenceValue, out var reemplazo))
                            p.objectReferenceValue = reemplazo;
                    s.ApplyModifiedPropertiesWithoutUndo();
                }
                var controlador = jugador.GetComponent<ControladorPrimeraPersona>();
                var cc = jugador.GetComponent<CharacterController>();
                cc.enabled = false;
                jugador.transform.localPosition = new Vector3(0, C.pisoInicialJugador * C.separacionPisos + 0.05f, 5);
                jugador.transform.localRotation = Quaternion.identity;
                cc.radius = 0.27f;
                cc.skinWidth = 0.035f;
                cc.stepOffset = 0.25f;
                cc.slopeLimit = 45;
                cc.enabled = true;
                var limite = jugador.GetComponent<LimiteEscenario>();
                Referencia(limite, "controlador", controlador);
                var l = new SerializedObject(limite);
                l.FindProperty("limites").boundsValue = new Bounds(new Vector3(0, 10, 20), new Vector3(112, 26, 118));
                l.ApplyModifiedPropertiesWithoutUndo();
                var camara = jugador.GetComponentInChildren<Camera>(true);
                camara.farClipPlane = 180;
                camara.nearClipPlane = 0.05f;
                jugador.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
                hud.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
                return controlador;
            }
            finally { EditorSceneManager.CloseScene(original, true); }
        }

        static void Mapear(Transform original, Transform copia, Dictionary<Object, Object> mapa)
        {
            mapa[original.gameObject] = copia.gameObject;
            var a = original.GetComponents<Component>();
            var b = copia.GetComponents<Component>();
            for (int i = 0; i < a.Length; i++)
                if (a[i] != null && b[i] != null) mapa[a[i]] = b[i];
            for (int i = 0; i < original.childCount; i++) Mapear(original.GetChild(i), copia.GetChild(i), mapa);
        }

        public static Transform Puntos(Transform raiz, ControladorPrimeraPersona jugador)
        {
            var puntos = Grupo("PuntosNavegacion", raiz);
            Punto(puntos, "InicioJugador", jugador.transform.position, "Inicio del recorrido");
            var encuentro = Punto(puntos, "PuntoEncuentroVirtual", new Vector3(18, -0.39f, -20), "Punto virtual, NO oficial");
            Letrero("PUNTO DE ENCUENTRO\nAdaptación virtual · NO ruta oficial", raiz, new Vector3(18, 1.5f, -21), 5, fondo: M["Verde"]);
            for (int nivel = 0; nivel < 5; nivel++)
            {
                float y = nivel * C.separacionPisos + 0.03f;
                for (int i = 0; i < 5; i++)
                    Punto(puntos, $"Circulacion_P{nivel}_{i}", new Vector3(0, y, i * 10), "Circulación / inicio configurable de NPC");
                Punto(puntos, "AccesoEscalera_P" + nivel, new Vector3(-C.anchoPasillo / 2 - 1, y, 0), "Acceso al descanso de escalera");
                Punto(puntos, "FocoPotencial_P" + nivel, new Vector3(-C.CentroAla, y, C.CentroModulo(0)), "Posible interactivo / emergencia, sin fuego activo");
            }
            foreach (var aula in raiz.GetComponentsInChildren<FICCTElemento>().Where(e => e.tipo == TipoElementoFICCT.Aula).ToArray())
                Punto(puntos, "Interior_Aula_" + aula.numero,
                    aula.transform.TransformPoint(new Vector3(0, 0.03f, -2)), "Punto interior para probar futura evacuación");
            return encuentro;
        }

        static Transform Punto(Transform padre, string nombre, Vector3 posicion, string descripcion)
        {
            var punto = Grupo(nombre, padre, posicion);
            Marca(punto, TipoElementoFICCT.Punto, descripcion: descripcion);
            return punto;
        }

        public static void Emergencia(Transform raiz, Light sol, Transform encuentro)
        {
            var emergencia = Grupo("Emergencia", raiz);
            var gestor = emergencia.gameObject.AddComponent<GestorEmergencia>();
            gestor.enabled = false; // El recorrido comienza como una facultad normal.
            var humo = emergencia.gameObject.AddComponent<HumoAmbiente>();
            var alarma = emergencia.gameObject.AddComponent<LucesAlarma>();
            var luces = new Light[5];
            for (int piso = 0; piso < 5; piso++)
            {
                var t = Grupo("LuzAlarma_P" + piso, emergencia, new Vector3(0, piso * C.separacionPisos + 2.6f, 8));
                luces[piso] = t.gameObject.AddComponent<Light>();
                luces[piso].color = Color.red;
                luces[piso].range = 8;
                luces[piso].intensity = 0;
                luces[piso].enabled = false;
                Caja("BalizaRoja", t, Vector3.zero, new Vector3(0.3f, 0.12f, 0.3f), M["Rojo"], false);
            }
            Referencia(alarma, "sol", sol);
            var so = new SerializedObject(alarma);
            var lista = so.FindProperty("luces");
            lista.arraySize = luces.Length;
            for (int i = 0; i < luces.Length; i++) lista.GetArrayElementAtIndex(i).objectReferenceValue = luces[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            var sirena = emergencia.gameObject.AddComponent<AudioSource>();
            sirena.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Alarma.wav");
            sirena.loop = true;
            sirena.playOnAwake = false;
            var prefabFuego = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Fuego.prefab");
            if (prefabFuego == null) throw new InvalidOperationException("No se encontró el prefab original Fuego.");
            var foco = Instancia(prefabFuego, emergencia, new Vector3(-C.CentroAla, 0, C.CentroModulo(2) + 2), "FocoPreparado_Inactivo");
            foreach (var particulas in foco.GetComponentsInChildren<ParticleSystem>(true))
            {
                var principal = particulas.main;
                principal.playOnAwake = false;
            }
            foco.gameObject.SetActive(false);
            var alIniciar = new UnityEvent();
            UnityEventTools.AddBoolPersistentListener(alIniciar, foco.gameObject.SetActive, true);
            UnityEventTools.AddPersistentListener(alIniciar, foco.GetComponent<Fuego>().Encender);
            UnityEventTools.AddPersistentListener(alIniciar, humo.Activar);
            UnityEventTools.AddPersistentListener(alIniciar, alarma.Activar);
            UnityEventTools.AddPersistentListener(alIniciar, sirena.Play);
            typeof(GestorEmergencia).GetField("alIniciarEmergencia", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(gestor, alIniciar);
            EditorUtility.SetDirty(gestor);
            var persona = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Persona.prefab");
            if (persona != null)
            {
                var plantilla = Instancia(persona, emergencia, new Vector3(0, 0, 7), "PlantillaPersona_Inactiva_RequiereNavMesh");
                plantilla.gameObject.SetActive(false);
                Referencia(plantilla.GetComponent<PersonaEvacuando>(), "puntoEncuentro", encuentro);
                plantilla.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            }
        }
    }
}
