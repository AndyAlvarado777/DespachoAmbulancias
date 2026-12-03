using System;
using System.Collections.Generic;
using DespachoAmbulancias.Algorithms;
using DespachoAmbulancias.Data;
using DespachoAmbulancias.DataStructures;
using DespachoAmbulancias.Models;
using DespachoAmbulancias.Tests;

namespace DespachoAmbulancias;

internal class Program
{
    // Red vial urbana representada como Grafo Dirigido Ponderado G = (V, E)
    private static GrafoVial _mapaVial = new();
    private static readonly List<Ambulancia> _ambulancias = new();
    private static readonly List<Hospital> _hospitales = new();

    // Cola de prioridad implementada con Min-Heap manual (1=Rojo, 2=Amarillo, 3=Verde)
    // Ordenada por IComparable<Emergencia> (Triaje asc, luego FechaHora asc).
    private static readonly ColaTriaje _colaEmergenciasPendientes = new();
    private static int _contadorEmergencias = 2;

    static int Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        if (args.Length > 0 && (args[0].Equals("--test", StringComparison.OrdinalIgnoreCase) ||
                                args[0].Equals("-t", StringComparison.OrdinalIgnoreCase)))
        {
            return PruebasBuscadorRutas.Ejecutar();
        }

        InicializarDatosSemilla();

        bool continuar = true;

        do
        {
            MostrarEncabezadoSistema();
            MostrarOpcionesMenu();

            Console.ForegroundColor = ConsoleColor.White;
            Console.Write(" ► Seleccione una opción [1 - 9]: ");
            string? entrada = Console.ReadLine();

            if (!int.TryParse(entrada, out int opcion))
            {
                MostrarMensajeError("Debe ingresar un número entero válido.");
                PausarConsola();
                continue;
            }

            Console.WriteLine();

            switch (opcion)
            {
                case 1:
                    RegistrarLlamada911();
                    break;

                case 2:
                    DespacharSiguienteEmergencia();
                    break;

                case 3:
                    ConsultarEstadoRecursos();
                    break;

                case 4:
                    VisualizarEstructuraMapaVial();
                    break;

                case 5:
                    ActualizarPesoTramoVial();
                    break;

                case 6:
                    CerrarTramoVial();
                    break;

                case 7:
                    DarAltaPaciente();
                    break;

                case 8:
                    PruebasBuscadorRutas.Ejecutar();
                    break;

                case 9:
                    continuar = false;
                    MostrarMensajeDespedida();
                    break;

                default:
                    MostrarMensajeError("Opción no válida. Por favor elija un número del 1 al 9.");
                    break;
            }

            if (continuar)
            {
                PausarConsola();
            }

        } while (continuar);

        return 0;
    }

    // MÉTODOS DE RENDERIZADO DEL MENÚ

    private static void MostrarEncabezadoSistema()
    {
        try
        {
            if (!Console.IsOutputRedirected)
            {
                Console.Clear();
            }
        }
        catch (Exception)
        {
        }

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("╔═══════════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║            SISTEMA DE OPTIMIZACIÓN DE RUTAS DE AMBULANCIAS 911            ║");
        Console.WriteLine("║            Universidad Don Bosco - Programación con Estructuras           ║");
        Console.WriteLine("╚═══════════════════════════════════════════════════════════════════════════╝");
        Console.ResetColor();

        // Banner del estado actual
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine($" [Emergencias en espera: {_colaEmergenciasPendientes.Cantidad()}] | [Ambulancias: {_ambulancias.Count}] | [Hospitales: {_hospitales.Count}] | [Vértices V: {_mapaVial.CantidadNodos}]");
        Console.WriteLine("─────────────────────────────────────────────────────────────────────────────");
        Console.ResetColor();
    }

    private static void MostrarOpcionesMenu()
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine(" MENÚ DE CONTROL PRINCIPAL:");
        Console.ResetColor();
        Console.WriteLine("  [1] Registrar llamada de emergencia al 911");
        Console.WriteLine("  [2] Despachar siguiente emergencia (Dijkstra + Grafo Transpuesto)");
        Console.WriteLine("  [3] Consultar estado de ambulancias y hospitales");
        Console.WriteLine("  [4] Visualizar estructura de la red vial (Grafo G y Grafo Transpuesto GT)");
        Console.WriteLine("  [5] Actualizar tiempo de tramo (Simular tráfico / congestión)");
        Console.WriteLine("  [6] Cerrar una calle (Bloquear tramo vial)");
        Console.WriteLine("  [7] Dar de alta a un paciente (Liberar cama de hospital)");
        Console.WriteLine("  [8] Ejecutar pruebas automatizadas del sistema");
        Console.WriteLine("  [9] Salir del sistema");
        Console.WriteLine("─────────────────────────────────────────────────────────────────────────────");
    }

    // Registrar emergencia 911
    private static void RegistrarLlamada911()
    {
        MostrarSubencabezado("MÓDULO DE RECEPCIÓN 911 - REGISTRO DE EMERGENCIA");

        Console.WriteLine(" Ingrese los datos clínicos y de ubicación del incidente:");
        Console.WriteLine();
        string paciente = SolicitarCadenaNoVacia(" ► Nombre del paciente / reportante: ");
        Console.WriteLine("\n Nodos viales disponibles en el mapa:");
        Console.ForegroundColor = ConsoleColor.DarkCyan;
        foreach (var nodo in _mapaVial.GetNodos().Values)
        {
            Console.WriteLine($"   • {nodo.Id} ({nodo.Nombre})");
        }
        Console.ResetColor();

        string nodoUbicacionId;
        while (true)
        {
            nodoUbicacionId = SolicitarCadenaNoVacia("\n ► Ingrese el ID del nodo del incidente: ").ToUpperInvariant();
            if (_mapaVial.ContieneNodo(nodoUbicacionId))
            {
                break;
            }
            MostrarMensajeError($"El nodo '{nodoUbicacionId}' no existe en la red vial. Seleccione uno de la lista.");
        }
        Console.WriteLine("\n Nivel de Emergencia Médica:");
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine("   [1] ROJO     - Emergencia crítica (Riesgo vital inmediato)");
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("   [2] AMARILLO - Urgencia médica (Potencialmente grave)");
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("   [3] VERDE    - Condición leve (No urgente)");
        Console.ResetColor();

        int triajeOpcion = SolicitarEnteroEnRango(" ► Seleccione el nivel de triaje [1 - 3]: ", 1, 3);
        NivelTriaje nivelTriaje = (NivelTriaje)triajeOpcion;

        // Creación de Id y registro de entidad
        string idEmergencia = $"EMG-{_contadorEmergencias:D3}";
        _contadorEmergencias++;

        Emergencia nuevaEmergencia = new(idEmergencia, paciente, nivelTriaje, nodoUbicacionId, DateTime.Now);

        // Se inserta en el Min-Heap según IComparable<Emergencia> (Triaje asc, luego FechaHora asc)
        _colaEmergenciasPendientes.Insertar(nuevaEmergencia);

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\n ✔ Emergencia registrada exitosamente en la Cola de Prioridad (Min-Heap):");
        Console.ResetColor();
        Console.WriteLine($"   {nuevaEmergencia}");
        Console.WriteLine($"   Total en cola: {_colaEmergenciasPendientes.Cantidad()} | Siguiente a atender: {_colaEmergenciasPendientes.VerMinimo().Id}");
    }

    // DESPACHAR SIGUIENTE EMERGENCIA (INTEGRACIÓN REAL CON DIJKSTRA + G^T + PILA)
    private static void DespacharSiguienteEmergencia()
    {
        MostrarSubencabezado("DESPACHO INTELIGENTE - ASIGNACIÓN ÓPTIMA CON DIJKSTRA");

        if (_colaEmergenciasPendientes.Cantidad() == 0)
        {
            Console.ForegroundColor = ConsoleColor.DarkYellow;
            Console.WriteLine(" ⓘ No hay emergencias pendientes en la cola de prioridad.");
            Console.ResetColor();
            return;
        }

        // 1. Extraer la emergencia de mayor prioridad clínica (Raíz del Min-Heap)
        Emergencia emergencia = _colaEmergenciasPendientes.ExtraerMinimo();

        Console.WriteLine(" Procesando emergencia más prioritaria extraída de la cola:");
        Console.ForegroundColor = ConsoleColor.Magenta;
        Console.WriteLine($" ► {emergencia}\n");
        Console.ResetColor();

        // Verificar previamente disponibilidad de flota y camas
        if (!_ambulancias.Exists(a => a.HayDisponible()))
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine(" ✖ ALERTA: No hay ambulancias disponibles en este momento.");
            Console.WriteLine(" ⓘ La emergencia ha sido reingresada a la cola de espera.");
            Console.ResetColor();
            _colaEmergenciasPendientes.Insertar(emergencia);
            return;
        }

        if (!_hospitales.Exists(h => h.TieneCamasDisponibles()))
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine(" ✖ ALERTA CRÍTICA: No hay camas disponibles en ningún hospital de la red.");
            Console.WriteLine(" ⓘ La emergencia ha sido reingresada a la cola de espera.");
            Console.ResetColor();
            _colaEmergenciasPendientes.Insertar(emergencia);
            return;
        }

        // 2. Búsqueda de la ambulancia disponible más cercana usando Dijkstra sobre el Grafo Transpuesto G^T
        GrafoVial grafoTranspuesto = _mapaVial.ObtenerGrafoTranspuesto();
        ResultadoBusqueda? resAmbulancia = BuscadorRutas.BuscarMasCercano(
            grafoTranspuesto,
            emergencia.UbicacionNodoId,
            nodoId => _ambulancias.Exists(a => a.HayDisponible() &&
                string.Equals(a.UbicacionActualNodoId, nodoId, StringComparison.OrdinalIgnoreCase)));

        if (resAmbulancia == null)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($" ✖ ALERTA: Ninguna ambulancia disponible tiene ruta hacia el nodo '{emergencia.UbicacionNodoId}'.");
            Console.WriteLine(" ⓘ La emergencia ha sido reingresada a la cola de espera.");
            Console.ResetColor();
            _colaEmergenciasPendientes.Insertar(emergencia);
            return;
        }

        // 3. Búsqueda del hospital con camas disponibles más cercano usando Dijkstra sobre el Grafo Original G
        ResultadoBusqueda? resHospital = BuscadorRutas.BuscarMasCercano(
            _mapaVial,
            emergencia.UbicacionNodoId,
            nodoId => _hospitales.Exists(h => h.TieneCamasDisponibles() &&
                string.Equals(h.UbicacionNodoId, nodoId, StringComparison.OrdinalIgnoreCase)));

        if (resHospital == null)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($" ✖ ALERTA CRÍTICA: Ningún hospital con camas disponibles es alcanzable desde '{emergencia.UbicacionNodoId}'.");
            Console.WriteLine(" ⓘ La emergencia ha sido reingresada a la cola de espera.");
            Console.ResetColor();
            _colaEmergenciasPendientes.Insertar(emergencia);
            return;
        }

        // 4. Obtener entidades exactas y reconstruir rutas reales
        Ambulancia ambulancia = _ambulancias.Find(a => a.HayDisponible() &&
            string.Equals(a.UbicacionActualNodoId, resAmbulancia.NodoEncontrado, StringComparison.OrdinalIgnoreCase))!;
        Hospital hospital = _hospitales.Find(h => h.TieneCamasDisponibles() &&
            string.Equals(h.UbicacionNodoId, resHospital.NodoEncontrado, StringComparison.OrdinalIgnoreCase))!;

        List<string> rutaIda = BuscadorRutas.SeguirPrevio(resAmbulancia.Previo, resAmbulancia.NodoEncontrado);
        List<string> rutaHospital = BuscadorRutas.ReconstruirRuta(resHospital.Previo, resHospital.NodoEncontrado);

        // Actualizar estado de recursos solo cuando ambas rutas están garantizadas
        ambulancia.TomarDisponible();
        hospital.OcuparCama();

        Asignacion despacho = new(
            emergencia: emergencia,
            ambulancia: ambulancia,
            rutaIda: rutaIda,
            tiempoLlegada: (int)Math.Round(resAmbulancia.TiempoTotal),
            hospital: hospital,
            rutaHospital: rutaHospital,
            tiempoTraslado: (int)Math.Round(resHospital.TiempoTotal)
        );

        despacho.ImprimirResumenDespacho();

        // Muestra cuantos nodos reviso Dijkstra y cuanto tardo
        Console.ForegroundColor = ConsoleColor.DarkCyan;
        Console.WriteLine(" ► MÉTRICAS DE DIJKSTRA (terminación temprana):");
        Console.WriteLine($"   Ambulancia (sobre G^T): {resAmbulancia.NodosExplorados} de {grafoTranspuesto.CantidadNodos} nodos explorados en {resAmbulancia.TiempoEjecucionMs:F3} ms");
        Console.WriteLine($"   Hospital   (sobre G)  : {resHospital.NodosExplorados} de {_mapaVial.CantidadNodos} nodos explorados en {resHospital.TiempoEjecucionMs:F3} ms");
        Console.ResetColor();
        Console.WriteLine();

        // Preguntar si se desea finalizar el servicio para liberar recursos
        Console.Write(" ¿Desea simular la finalización del servicio y liberar la ambulancia en el hospital? (S/N): ");
        string? resp = Console.ReadLine();
        if (resp?.Trim().ToUpperInvariant() == "S")
        {
            ambulancia.Liberar(hospital.UbicacionNodoId);
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($" ✔ Unidad {ambulancia.Id} liberada y estacionada en {hospital.UbicacionNodoId}. Estado: Disponible.");
            Console.ResetColor();
        }
    }

    // VER ESTADO DE RECURSOS
    private static void ConsultarEstadoRecursos()
    {
        MostrarSubencabezado("MONITOR DE RECURSOS: AMBULANCIAS, HOSPITALES Y COLA DE ESPERA");

        // Sección Ambulancias
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine(" ► FLOTA DE AMBULANCIAS:");
        Console.ResetColor();
        Console.WriteLine(" ┌──────────┬────────────┬──────────────────┬────────────────────────┐");
        Console.WriteLine(" │ ID       │ Placa      │ Ubicación        │ Estado                 │");
        Console.WriteLine(" ├──────────┼────────────┼──────────────────┼────────────────────────┤");
        foreach (var amb in _ambulancias)
        {
            string estadoTxt = amb.Estado switch
            {
                EstadoAmbulancia.Disponible => "Disponible  ",
                EstadoAmbulancia.EnRuta     => "En Ruta     ",
                EstadoAmbulancia.Ocupada    => "Ocupada     ",
                _ => amb.Estado.ToString()
            };
            Console.WriteLine($" │ {amb.Id,-8} │ {amb.Placa,-10} │ {amb.UbicacionActualNodoId,-16} │ {estadoTxt,-22} │");
        }
        Console.WriteLine(" └──────────┴────────────┴──────────────────┴────────────────────────┘");

        // Sección Hospitales
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("\n ► RED HOSPITALARIA:");
        Console.ResetColor();
        Console.WriteLine(" ┌──────────────┬────────────────────────────┬──────────────┬───────────────┐");
        Console.WriteLine(" │ ID           │ Nombre                     │ Nodo Vial    │ Camas Libres  │");
        Console.WriteLine(" ├──────────────┼────────────────────────────┼──────────────┼───────────────┤");
        foreach (var hosp in _hospitales)
        {
            Console.WriteLine($" │ {hosp.Id,-12} │ {hosp.Nombre,-26} │ {hosp.UbicacionNodoId,-12} │ {hosp.CamasDisponibles,13} │");
        }
        Console.WriteLine(" └──────────────┴────────────────────────────┴──────────────┴───────────────┘");

        // Sección Emergencias Pendientes
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("\n ► COLA DE EMERGENCIAS PENDIENTES (Ordenada por Triaje clínico - Min-Heap):");
        Console.ResetColor();
        if (_colaEmergenciasPendientes.Cantidad() == 0)
        {
            Console.ForegroundColor = ConsoleColor.DarkGreen;
            Console.WriteLine("   ✔ No hay llamadas en cola. Todas las emergencias han sido atendidas.");
            Console.ResetColor();
        }
        else
        {
            List<Emergencia> extraidas = new();
            int pos = 1;
            while (_colaEmergenciasPendientes.Cantidad() > 0)
            {
                Emergencia emg = _colaEmergenciasPendientes.ExtraerMinimo();
                extraidas.Add(emg);
                Console.WriteLine($"   [{pos++}] {emg}");
            }
            foreach (var emg in extraidas)
            {
                _colaEmergenciasPendientes.Insertar(emg);
            }
        }
    }

    // VER MAPA
    private static void VisualizarEstructuraMapaVial()
    {
        MostrarSubencabezado("TOPOLOGÍA DE LA RED VIAL - GRAFO DIRIGIDO Y PONDERADO G = (V, E)");

        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($" ► VÉRTICES / NODOS DEL GRAFO ({_mapaVial.CantidadNodos} vértices):");
        Console.ResetColor();
        Console.WriteLine(" ┌──────────────┬────────────────────────────────────────┬──────────────────────┐");
        Console.WriteLine(" │ ID Nodo      │ Nombre o Intersección                  │ Tipo                 │");
        Console.WriteLine(" ├──────────────┼────────────────────────────────────────┼──────────────────────┤");
        foreach (var nodo in _mapaVial.GetNodos().Values)
        {
            Console.WriteLine($" │ {nodo.Id,-12} │ {nodo.Nombre,-38} │ {nodo.Tipo,-20} │");
        }
        Console.WriteLine(" └──────────────┴────────────────────────────────────────┴──────────────────────┘");

        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"\n ► LISTA DE ADYACENCIA DEL GRAFO ORIGINAL G ({_mapaVial.CantidadTramos} tramos dirigidos):");
        Console.ResetColor();
        Console.WriteLine(" ┌──────────────────────┬──────────────────────┬───────────────────────────────┐");
        Console.WriteLine(" │ Origen               │ Destino              │ Peso (Tiempo en Minutos)      │");
        Console.WriteLine(" ├──────────────────────┼──────────────────────┼───────────────────────────────┤");
        foreach (var origenId in _mapaVial.GetNodos().Keys)
        {
            var vecinos = _mapaVial.ObtenerVecinos(origenId);
            foreach (var tramo in vecinos)
            {
                Console.WriteLine($" │ {tramo.OrigenId,-20} │ {tramo.DestinoId,-20} │ {tramo.TiempoMinutos,25} min │");
            }
        }
        Console.WriteLine(" └──────────────────────┴──────────────────────┴───────────────────────────────┘");

        // Demostración didáctica del Grafo Transpuesto G^T
        Console.ForegroundColor = ConsoleColor.Magenta;
        Console.WriteLine("\n ► DEMOSTRACIÓN: GRAFO TRANSPUESTO G^T (Sentido de aristas invertido):");
        Console.ResetColor();
        Console.WriteLine(" ⓘ Calculado en O(V + E) para permitir la búsqueda de ambulancias hacia el incidente:");
        var grafoT = _mapaVial.ObtenerGrafoTranspuesto();
        Console.WriteLine($"   Total aristas invertidas en G^T: {grafoT.CantidadTramos}");
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("   Ejemplo de inversión: En G existe CRUZ-ROJA ──> ROOSEVELT, en G^T existe ROOSEVELT ──> CRUZ-ROJA.");
        Console.ResetColor();
    }

    // ACTUALIZAR PESO DE TRAMO (TRÁFICO / CONGESTIÓN)
    private static void ActualizarPesoTramoVial()
    {
        MostrarSubencabezado("ACTUALIZACIÓN DE TRÁFICO VIAL - MODIFICAR PESO DE TRAMO");

        ListarTramosActuales();

        string origen = SolicitarCadenaNoVacia("\n ► Ingrese ID del nodo origen: ").ToUpperInvariant();
        string destino = SolicitarCadenaNoVacia(" ► Ingrese ID del nodo destino: ").ToUpperInvariant();
        int nuevoTiempo = SolicitarEnteroEnRango(" ► Nuevo tiempo estimado en minutos [0 - 120]: ", 0, 120);

        Console.Write(" ► ¿Aplicar en ambos sentidos (ida y vuelta)? (S/N): ");
        bool dobleSentido = Console.ReadLine()?.Trim().ToUpperInvariant() == "S";

        bool actualizado = _mapaVial.ActualizarPesoTramo(origen, destino, nuevoTiempo, dobleSentido);
        if (actualizado)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"\n ✔ Tramo {origen} -> {destino} actualizado a {nuevoTiempo} min.");
            Console.ResetColor();
        }
        else
        {
            MostrarMensajeError($"No existe un tramo directo entre '{origen}' y '{destino}'.");
        }
    }

    // Lista los tramos actuales (se usa al cambiar pesos y al cerrar calles)
    private static void ListarTramosActuales()
    {
        Console.WriteLine(" Tramos actuales disponibles:");
        foreach (var origenId in _mapaVial.GetNodos().Keys)
        {
            foreach (var tramo in _mapaVial.ObtenerVecinos(origenId))
            {
                Console.WriteLine($"   • {tramo}");
            }
        }
    }

    // Opcion 6: cerrar una calle temporalmente
    private static void CerrarTramoVial()
    {
        MostrarSubencabezado("CIERRE DE CALLE - BLOQUEAR TRAMO VIAL");

        ListarTramosActuales();

        string origen = SolicitarCadenaNoVacia("\n ► Ingrese ID del nodo origen: ").ToUpperInvariant();
        string destino = SolicitarCadenaNoVacia(" ► Ingrese ID del nodo destino: ").ToUpperInvariant();

        Console.Write(" ► ¿Cerrar en ambos sentidos (ida y vuelta)? (S/N): ");
        bool dobleSentido = Console.ReadLine()?.Trim().ToUpperInvariant() == "S";

        bool cerrado = _mapaVial.EliminarTramo(origen, destino, dobleSentido);
        if (cerrado)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"\n ✔ Calle {origen} -> {destino} cerrada. Los próximos despachos calcularán rutas sin ese tramo.");
            Console.ResetColor();
        }
        else
        {
            MostrarMensajeError($"No existe un tramo directo entre '{origen}' y '{destino}'.");
        }
    }

    // Opcion 7: registrar alta medica para recuperar una cama libre
    private static void DarAltaPaciente()
    {
        MostrarSubencabezado("ALTA DE PACIENTE - LIBERAR CAMA HOSPITALARIA");

        Console.WriteLine(" Hospitales de la red:");
        foreach (var h in _hospitales)
        {
            Console.WriteLine($"   • {h}");
        }

        string idHospital = SolicitarCadenaNoVacia("\n ► Ingrese el ID del hospital: ").ToUpperInvariant();
        Hospital? hospital = _hospitales.Find(h => h.Id == idHospital);

        if (hospital == null)
        {
            MostrarMensajeError($"El hospital '{idHospital}' no existe en la red hospitalaria.");
            return;
        }

        if (hospital.LiberarCama())
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"\n ✔ Alta registrada en {hospital.Nombre}. Camas libres ahora: {hospital.CamasDisponibles} de {hospital.CamasTotales}.");
            Console.ResetColor();
        }
        else
        {
            MostrarMensajeError($"{hospital.Nombre} no tiene camas ocupadas (ya está en su capacidad total de {hospital.CamasTotales}).");
        }
    }

    // MÉTODOS DE VALIDACIÓN DE ENTRADA Y FORMATO

    private static string SolicitarCadenaNoVacia(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string? entrada = Console.ReadLine();
            if (!string.IsNullOrWhiteSpace(entrada))
            {
                return entrada.Trim();
            }
            MostrarMensajeError("El texto no puede ser vacío o contener solo espacios.");
        }
    }

    private static int SolicitarEnteroEnRango(string prompt, int min, int max)
    {
        while (true)
        {
            Console.Write(prompt);
            string? entrada = Console.ReadLine();
            if (int.TryParse(entrada, out int valor) && valor >= min && valor <= max)
            {
                return valor;
            }
            MostrarMensajeError($"Debe ingresar un número entero válido entre {min} y {max}.");
        }
    }

    private static void MostrarSubencabezado(string titulo)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"\n═════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine($" {titulo}");
        Console.WriteLine($"═════════════════════════════════════════════════════════════════════════════\n");
        Console.ResetColor();
    }

    private static void MostrarMensajeError(string mensaje)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($" ✖ Error: {mensaje}");
        Console.ResetColor();
    }

    private static void PausarConsola()
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("\n Presione cualquier tecla para volver al menú principal...");
        Console.ResetColor();

        try
        {
            if (!Console.IsInputRedirected)
            {
                Console.ReadKey(intercept: true);
            }
        }
        catch (Exception)
        {
        }
    }

    private static void MostrarMensajeDespedida()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n╔═══════════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║                 CERRANDO SISTEMA DE DESPACHO DE AMBULANCIAS               ║");
        Console.WriteLine("║               ¡Gracias por utilizar el optimizador de rutas!              ║");
        Console.WriteLine("╚═══════════════════════════════════════════════════════════════════════════╝\n");
        Console.ResetColor();
    }

    // Carga la red vial, flota y hospitales desde InicializadorMapa
    private static void InicializarDatosSemilla()
    {
        _mapaVial = InicializadorMapa.CrearMapaVial();
        _ambulancias.AddRange(InicializadorMapa.CrearFlotaAmbulancias());
        _hospitales.AddRange(InicializadorMapa.CrearRedHospitalaria());
        _colaEmergenciasPendientes.Insertar(InicializadorMapa.CrearEmergenciaInicial());
    }
}
