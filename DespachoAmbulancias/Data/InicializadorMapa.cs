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
        grafo.AgregarNodo(new NodoVial("X4", "Boulevard Constitución y Calle Arce", TipoNodo.Interseccion));
        grafo.AgregarNodo(new NodoVial("BASE-A3", "Base Cruz Verde Santa Tecla", TipoNodo.BaseAmbulancia));
        grafo.AgregarNodo(new NodoVial("HOSP-03", "Hospital de Diagnóstico Escalón", TipoNodo.Hospital));
        grafo.AgregarNodo(new NodoVial("INC-02", "Plaza Gerardo Barrios", TipoNodo.PuntoInteres));

        // Calles de doble sentido de la zona nueva
        grafo.AgregarTramoDobleSentido("BASE-A3", "X4", 2);
        grafo.AgregarTramoDobleSentido("X4", "HOSP-03", 3);

        // Calles de un solo sentido para probar rutas dirigidas y grafo transpuesto
        grafo.AgregarTramo("X2", "X4", 3);      // X2 -> X4
        grafo.AgregarTramo("X4", "INC-02", 2);  // X4 -> INC-02
        grafo.AgregarTramo("INC-02", "X1", 3);  // INC-02 -> X1

        return grafo;
    }

    public static List<Ambulancia> CrearFlotaAmbulancias()
    {
        return new List<Ambulancia>
        {
            new Ambulancia("AMB-01", "AB-1020", "BASE-A1", EstadoAmbulancia.Disponible),
            new Ambulancia("AMB-02", "AB-3045", "BASE-A2", EstadoAmbulancia.Disponible),
            new Ambulancia("AMB-03", "AB-5078", "BASE-A3", EstadoAmbulancia.Disponible)
        };
    }

    public static List<Hospital> CrearRedHospitalaria()
    {
        return new List<Hospital>
        {
            new Hospital("HOSP-01", "Hospital Nacional Rosales", camasDisponibles: 4, ubicacionNodoId: "HOSP-01"),
            new Hospital("HOSP-02", "Hospital MQ ISSS", camasDisponibles: 2, ubicacionNodoId: "HOSP-02"),
            new Hospital("HOSP-03", "Hospital de Diagnóstico", camasDisponibles: 1, ubicacionNodoId: "HOSP-03")
        };
    }

    public static Emergencia CrearEmergenciaInicial()
    {
        return new Emergencia(
            id: "EMG-001",
            paciente: "Juan Carlos Pérez",
            nivelTriaje: NivelTriaje.Rojo,
            ubicacionNodoId: "INC-01",
            fechaHora: DateTime.Now.AddMinutes(-5));
    }
}
