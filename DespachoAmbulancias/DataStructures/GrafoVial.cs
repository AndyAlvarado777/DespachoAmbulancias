using System;
using System.Collections.Generic;
using DespachoAmbulancias.Models;

namespace DespachoAmbulancias.DataStructures;


public class GrafoVial
{
    private readonly Dictionary<string, NodoVial> _nodos;
    private readonly Dictionary<string, List<Tramo>> _listaAdyacencia;

  
    public GrafoVial()
    {
        _nodos = new Dictionary<string, NodoVial>(StringComparer.OrdinalIgnoreCase);
        _listaAdyacencia = new Dictionary<string, List<Tramo>>(StringComparer.OrdinalIgnoreCase);
    }

  
    public int CantidadNodos => _nodos.Count;

    public int CantidadTramos
    {
        get
        {
            int total = 0;
            foreach (var lista in _listaAdyacencia.Values)
            {
                total += lista.Count;
            }
            return total;
        }
    }

  
    public void AgregarNodo(NodoVial nodo)
    {
        if (nodo == null) throw new ArgumentNullException(nameof(nodo));

        if (!_nodos.ContainsKey(nodo.Id))
        {
            _nodos.Add(nodo.Id, nodo);
            _listaAdyacencia.Add(nodo.Id, new List<Tramo>());
        }
    }

    public void AgregarTramo(string origenId, string destinoId, int tiempoMinutos)
    {
        if (string.IsNullOrWhiteSpace(origenId)) throw new ArgumentException("Origen no válido.", nameof(origenId));
        if (string.IsNullOrWhiteSpace(destinoId)) throw new ArgumentException("Destino no válido.", nameof(destinoId));

        origenId = origenId.Trim().ToUpperInvariant();
        destinoId = destinoId.Trim().ToUpperInvariant();

        // Validar que ambos vértices existan en el grafo
        if (!_nodos.ContainsKey(origenId))
        {
            AgregarNodo(new NodoVial(origenId, $"Intersección {origenId}", TipoNodo.Interseccion));
        }

        if (!_nodos.ContainsKey(destinoId))
        {
            AgregarNodo(new NodoVial(destinoId, $"Intersección {destinoId}", TipoNodo.Interseccion));
        }

        Tramo nuevoTramo = new(origenId, destinoId, tiempoMinutos);
        _listaAdyacencia[origenId].Add(nuevoTramo);
    }

  
    public void AgregarTramoDobleSentido(string nodoA, string nodoB, int tiempoMinutos)
    {
        AgregarTramo(nodoA, nodoB, tiempoMinutos);
        AgregarTramo(nodoB, nodoA, tiempoMinutos);
    }

    /// <summary>
    /// Actualiza el peso (TiempoMinutos) de un tramo existente entre origen y destino.
    /// Retorna true si el tramo existía y se actualizó; false si no se encontró.
    /// </summary>
    public bool ActualizarPesoTramo(string origenId, string destinoId, int nuevoTiempoMinutos, bool dobleSentido = false)
    {
        if (string.IsNullOrWhiteSpace(origenId))
            throw new ArgumentException("Origen no válido.", nameof(origenId));
        if (string.IsNullOrWhiteSpace(destinoId))
            throw new ArgumentException("Destino no válido.", nameof(destinoId));

        Tramo.ValidarPesoNoNegativo(nuevoTiempoMinutos);

        origenId = origenId.Trim().ToUpperInvariant();
        destinoId = destinoId.Trim().ToUpperInvariant();

        bool actualizado = false;

        if (_listaAdyacencia.TryGetValue(origenId, out var tramosOrigen))
        {
            foreach (var tramo in tramosOrigen)
            {
                if (string.Equals(tramo.DestinoId, destinoId, StringComparison.OrdinalIgnoreCase))
                {
                    tramo.TiempoMinutos = nuevoTiempoMinutos;
                    actualizado = true;
                }
            }
        }

        if (dobleSentido && _listaAdyacencia.TryGetValue(destinoId, out var tramosDestino))
        {
            foreach (var tramo in tramosDestino)
            {
                if (string.Equals(tramo.DestinoId, origenId, StringComparison.OrdinalIgnoreCase))
                {
                    tramo.TiempoMinutos = nuevoTiempoMinutos;
                    actualizado = true;
                }
            }
        }

        return actualizado;
    }

    // Elimina el tramo origen -> destino para simular una calle cerrada o bloqueada
    public bool EliminarTramo(string origenId, string destinoId, bool dobleSentido = false)
    {
        if (string.IsNullOrWhiteSpace(origenId))
            throw new ArgumentException("Origen no válido.", nameof(origenId));
        if (string.IsNullOrWhiteSpace(destinoId))
            throw new ArgumentException("Destino no válido.", nameof(destinoId));

        origenId = origenId.Trim().ToUpperInvariant();
        destinoId = destinoId.Trim().ToUpperInvariant();

        bool eliminado = false;

        if (_listaAdyacencia.TryGetValue(origenId, out var tramosOrigen))
        {
            eliminado = tramosOrigen.RemoveAll(t =>
                string.Equals(t.DestinoId, destinoId, StringComparison.OrdinalIgnoreCase)) > 0;
        }

        if (dobleSentido && _listaAdyacencia.TryGetValue(destinoId, out var tramosDestino))
        {
            eliminado |= tramosDestino.RemoveAll(t =>
                string.Equals(t.DestinoId, origenId, StringComparison.OrdinalIgnoreCase)) > 0;
        }

        return eliminado;
    }

  
    public List<Tramo> ObtenerVecinos(string idNodo)
    {
        if (!string.IsNullOrWhiteSpace(idNodo) && _listaAdyacencia.TryGetValue(idNodo.Trim(), out var vecinos))
        {
            return vecinos;
        }
        return new List<Tramo>();
    }

  
    public Dictionary<string, NodoVial> GetNodos() => _nodos;

    
    public bool ContieneNodo(string idNodo) => !string.IsNullOrWhiteSpace(idNodo) && _nodos.ContainsKey(idNodo.Trim());

    
    public NodoVial? ObtenerNodo(string idNodo)
    {
        if (!string.IsNullOrWhiteSpace(idNodo) && _nodos.TryGetValue(idNodo.Trim(), out var nodo))
        {
            return nodo;
        }
        return null;
    }

   
    public GrafoVial ObtenerGrafoTranspuesto()
    {
        GrafoVial grafoT = new();

        // 1. Clonar todos los vértices
        foreach (var nodo in _nodos.Values)
        {
            grafoT.AgregarNodo(new NodoVial(nodo.Id, nodo.Nombre, nodo.Tipo));
        }

        // 2. Invertir cada arista (u -> v pasa a ser v -> u)
        foreach (var origen in _listaAdyacencia.Keys)
        {
            foreach (var tramo in _listaAdyacencia[origen])
            {
                grafoT.AgregarTramo(tramo.DestinoId, tramo.OrigenId, tramo.TiempoMinutos);
            }
        }

        return grafoT;
    }

    
    public static GrafoVial CrearMapaEjemplo()
    {
        GrafoVial grafo = new();

        // Vértices clave
        grafo.AgregarNodo(new NodoVial("CRUZ-ROJA", "Base Cruz Roja San Salvador", TipoNodo.BaseAmbulancia));
        grafo.AgregarNodo(new NodoVial("COMANDOS", "Base Comandos de Salvamento", TipoNodo.BaseAmbulancia));
        grafo.AgregarNodo(new NodoVial("ROSALES", "Hospital Nacional Rosales", TipoNodo.Hospital));
        grafo.AgregarNodo(new NodoVial("MQ-ISSS", "Hospital Médico Quirúrgico ISSS", TipoNodo.Hospital));
        grafo.AgregarNodo(new NodoVial("ROOSEVELT", "Alameda Roosevelt y 49 Av. Sur", TipoNodo.Interseccion));
        grafo.AgregarNodo(new NodoVial("HEROES", "Bulevar Los Héroes y Calle Gabriela Mistral", TipoNodo.Interseccion));
        grafo.AgregarNodo(new NodoVial("ESCALON", "Paseo General Escalón y Fuentes Beethoven", TipoNodo.Interseccion));
        grafo.AgregarNodo(new NodoVial("SALVADOR", "Monumento al Salvador del Mundo", TipoNodo.PuntoInteres));

        // Tramos viales con tiempos en minutos
        grafo.AgregarTramoDobleSentido("CRUZ-ROJA", "ROOSEVELT", 4);
        grafo.AgregarTramoDobleSentido("COMANDOS", "ESCALON", 2);
        grafo.AgregarTramoDobleSentido("ROOSEVELT", "SALVADOR", 3);
        grafo.AgregarTramoDobleSentido("ROOSEVELT", "HEROES", 5);
        grafo.AgregarTramoDobleSentido("HEROES", "ROSALES", 4);
        grafo.AgregarTramoDobleSentido("ESCALON", "SALVADOR", 6);
        grafo.AgregarTramoDobleSentido("ESCALON", "MQ-ISSS", 5);

        return grafo;
    }
}
