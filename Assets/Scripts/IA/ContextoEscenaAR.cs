using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Vuforia;

namespace IA
{
    /// <summary>
    /// Extrae el estado en tiempo real y el historial independiente de operaciones
    /// de Pila, Cola y Árbol Binario para inyectarlo en el tutor Gemini.
    /// </summary>
    public class ContextoEscenaAR : MonoBehaviour
    {
        [Header("Controladores de Estructuras")]
        public PilaController pila;
        public ColaController cola;
        public ArbolController arbol;

        [Header("Marcadores Vuforia (Image Targets)")]
        public ObserverBehaviour marcadorPila;
        public ObserverBehaviour marcadorCola;
        public ObserverBehaviour marcadorArbol;

        [Header("Configuración de Historial")]
        [Tooltip("Cantidad máxima de operaciones recientes que recuerda por cada estructura")]
        [SerializeField] private int maxOperacionesPorEstructura = 20;

        public enum TipoEstructura { Ninguna, Pila, Cola, Arbol }

        private readonly List<string> historialPila = new List<string>();
        private readonly List<string> historialCola = new List<string>();
        private readonly List<string> historialArbol = new List<string>();

        /// <summary>
        /// Registra una operación en el historial exclusivo de la estructura indicada.
        /// </summary>
        public void RegistrarAccion(TipoEstructura tipo, string descripcion)
        {
            List<string> lista = ObtenerListaHistorial(tipo);
            if (lista == null) return;

            lista.Add(descripcion);
            if (lista.Count > maxOperacionesPorEstructura)
            {
                lista.RemoveAt(0);
            }
        }

        /// <summary>
        /// Limpia únicamente el historial de la estructura que fue reiniciada.
        /// </summary>
        public void LimpiarHistorial(TipoEstructura tipo)
        {
            List<string> lista = ObtenerListaHistorial(tipo);
            if (lista != null)
            {
                lista.Clear();
            }
        }

        private List<string> ObtenerListaHistorial(TipoEstructura tipo)
        {
            switch (tipo)
            {
                case TipoEstructura.Pila: return historialPila;
                case TipoEstructura.Cola: return historialCola;
                case TipoEstructura.Arbol: return historialArbol;
                default: return null;
            }
        }

        private string FormatearHistorial(List<string> lista)
        {
            if (lista.Count == 0)
                return "Ninguna operación manual todavía (solo valores iniciales por defecto al detectar el QR)";

            List<string> anadidos = new List<string>();
            List<string> eliminados = new List<string>();

            foreach (string op in lista)
            {
                if (op.StartsWith("Se añadió ") || op.StartsWith("Se insertó "))
                {
                    string val = op.Replace("Se añadió ", "").Replace("Se insertó ", "").Split('(')[0].Trim();
                    anadidos.Add(val);
                }
                else if (op.StartsWith("Se eliminó "))
                {
                    string val = op.Replace("Se eliminó ", "").Split('(')[0].Trim();
                    eliminados.Add(val);
                }
            }

            string txtAnadidos = anadidos.Count > 0 ? string.Join(", ", anadidos) : "Ninguno";
            string txtEliminados = eliminados.Count > 0 ? string.Join(", ", eliminados) : "Ninguno";

            return $"VALORES AÑADIDOS (en orden): [{txtAnadidos}] | VALORES ELIMINADOS (en orden): [{txtEliminados}] | SECUENCIA COMPLETA: {string.Join(" -> ", lista)}";
        }

        private static bool EstaRastreado(ObserverBehaviour obs)
        {
            if (obs == null) return false;
            Status s = obs.TargetStatus.Status;
            return s == Status.TRACKED || s == Status.EXTENDED_TRACKED;
        }

        /// <summary>
        /// Genera el reporte completo del estado 3D actual e historial de la estructura enfocada.
        /// </summary>
        public string GenerarReporteEstadoAR()
        {
            if (EstaRastreado(marcadorPila) && pila != null)
            {
                List<string> vals = pila.Valores();
                string detalle = vals.Count > 0
                    ? $"Elementos (de base a cima): [{string.Join(", ", vals)}] | Tope actual (Top): {vals.Last()} | Base: {vals.First()} | Total: {vals.Count}"
                    : "La pila está actualmente vacía (0 elementos).";

                return $"ESTRUCTURA ACTIVA EN CÁMARA AR: Pila (Stack - LIFO)\n" +
                       $"VALORES ACTUALES EN ESCENA 3D: {detalle}\n" +
                       $"HISTORIAL DE OPERACIONES EN ESTA PILA (últimas {historialPila.Count}): {FormatearHistorial(historialPila)}";
            }

            if (EstaRastreado(marcadorCola) && cola != null)
            {
                List<string> vals = cola.Valores();
                string detalle = vals.Count > 0
                    ? $"Elementos (de frente a final): [{string.Join(" -> ", vals)}] | Frente (Front): {vals.First()} | Final (Rear): {vals.Last()} | Total: {vals.Count}"
                    : "La cola está actualmente vacía (0 elementos).";

                return $"ESTRUCTURA ACTIVA EN CÁMARA AR: Cola (Queue - FIFO)\n" +
                       $"VALORES ACTUALES EN ESCENA 3D: {detalle}\n" +
                       $"HISTORIAL DE OPERACIONES EN ESTA COLA (últimas {historialCola.Count}): {FormatearHistorial(historialCola)}";
            }

            if (EstaRastreado(marcadorArbol) && arbol != null)
            {
                List<int> inorden = arbol.Valores();
                string detalle = inorden.Count > 0
                    ? $"Nodos actuales (Inorden / menor a mayor): [{string.Join(", ", inorden)}] | Total de nodos: {inorden.Count}"
                    : "El árbol binario está actualmente vacío (0 nodos).";

                string textoPantalla = (arbol.textoRecorrido != null && !string.IsNullOrWhiteSpace(arbol.textoRecorrido.text))
                    ? $"\nTEXTO VISIBLE EN PANTALLA DEL ÁRBOL: {arbol.textoRecorrido.text}"
                    : "";

                return $"ESTRUCTURA ACTIVA EN CÁMARA AR: Árbol Binario de Búsqueda (ABB)\n" +
                       $"VALORES ACTUALES EN ESCENA 3D: {detalle}{textoPantalla}\n" +
                       $"HISTORIAL DE OPERACIONES EN ESTE ÁRBOL (últimas {historialArbol.Count}): {FormatearHistorial(historialArbol)}";
            }

            return "ESTRUCTURA ACTIVA EN CÁMARA AR: Ningún marcador QR está siendo enfocado en este instante.";
        }
    }
}