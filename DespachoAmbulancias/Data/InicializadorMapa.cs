using System;
using System.Collections.Generic;
using DespachoAmbulancias.DataStructures;
using DespachoAmbulancias.Models;

namespace DespachoAmbulancias.Data;

// Carga los datos iniciales del sistema: mapa vial, ambulancias, hospitales y emergencia de ejemplo
public static class InicializadorMapa
{
    public static GrafoVial CrearMapaVial()
    {
        // Partimos del mapa base de 8 nodos
        GrafoVial grafo = GrafoVial.CrearMapaEjemplo();

        // Nodos nuevos para ampliar la red de prueba
        grafo.AgregarNodo(new NodoVial("CONSTITUCION", "Boulevard Constitución y Calle Arce", TipoNodo.Interseccion));
        grafo.AgregarNodo(new NodoVial("CRUZ-VERDE", "Base Cruz Verde Santa Tecla", TipoNodo.BaseAmbulancia));
        grafo.AgregarNodo(new NodoVial("DIAGNOSTICO", "Hospital de Diagnóstico Escalón", TipoNodo.Hospital));
        grafo.AgregarNodo(new NodoVial("PLAZA-GB", "Plaza Gerardo Barrios", TipoNodo.PuntoInteres));

        // Calles de doble sentido de la zona nueva
        grafo.AgregarTramoDobleSentido("CRUZ-VERDE", "CONSTITUCION", 2);
        grafo.AgregarTramoDobleSentido("CONSTITUCION", "DIAGNOSTICO", 3);

        // Calles de un solo sentido para probar rutas dirigidas y grafo transpuesto
        grafo.AgregarTramo("HEROES", "CONSTITUCION", 3);      // HEROES -> CONSTITUCION
        grafo.AgregarTramo("CONSTITUCION", "PLAZA-GB", 2);    // CONSTITUCION -> PLAZA-GB
        grafo.AgregarTramo("PLAZA-GB", "ROOSEVELT", 3);       // PLAZA-GB -> ROOSEVELT

        return grafo;
    }

    public static List<Ambulancia> CrearFlotaAmbulancias()
    {
        return new List<Ambulancia>
        {
            new Ambulancia("AMB-01", "AB-1020", "CRUZ-ROJA", EstadoAmbulancia.Disponible),
            new Ambulancia("AMB-02", "AB-3045", "COMANDOS", EstadoAmbulancia.Disponible),
            new Ambulancia("AMB-03", "AB-5078", "CRUZ-VERDE", EstadoAmbulancia.Disponible)
        };
    }

    public static List<Hospital> CrearRedHospitalaria()
    {
        return new List<Hospital>
        {
            new Hospital("ROSALES", "Hospital Nacional Rosales", camasDisponibles: 4, ubicacionNodoId: "ROSALES"),
            new Hospital("MQ-ISSS", "Hospital MQ ISSS", camasDisponibles: 2, ubicacionNodoId: "MQ-ISSS"),
            new Hospital("DIAGNOSTICO", "Hospital de Diagnóstico", camasDisponibles: 1, ubicacionNodoId: "DIAGNOSTICO")
        };
    }

    public static Emergencia CrearEmergenciaInicial()
    {
        return new Emergencia(
            id: "EMG-001",
            paciente: "Juan Carlos Pérez",
            nivelTriaje: NivelTriaje.Rojo,
            ubicacionNodoId: "SALVADOR",
            fechaHora: DateTime.Now.AddMinutes(-5));
    }
}
