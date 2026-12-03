using System;
using System.Collections.Generic;
using DespachoAmbulancias.Algorithms;
using DespachoAmbulancias.Data;
using DespachoAmbulancias.DataStructures;
using DespachoAmbulancias.Models;

namespace DespachoAmbulancias.Tests;

// ============================================================
// CASOS DE PRUEBA DE INTEGRACIÓN Y RUTAS (PED941)
// Cada prueba indica ENTRADA -> SALIDA ESPERADA.
// Se ejecuta desde Main (--test o menú [8]).
// ============================================================
public static class PruebasBuscadorRutas
{
    private static int _pasadas = 0;
    private static int _falladas = 0;

    private static void Verificar(string nombre, bool condicion, string detalle = "")
    {
        if (condicion)
        {
            _pasadas++;
            Console.ForegroundColor = ConsoleColor.Green;
            Console.Write("[OK]    ");
            Console.ResetColor();
            Console.WriteLine(nombre);
        }
        else
        {
            _falladas++;
            Console.ForegroundColor = ConsoleColor.Red;
            Console.Write("[FALLO] ");
            Console.ResetColor();
            Console.WriteLine($"{nombre} {detalle}");
        }
    }

    private static bool Igual(double a, double b) => Math.Abs(a - b) < 1e-9;

    // Construye un grafo a partir de ids y calles (doble sentido o sentido único)
    private static GrafoVial Crear(string[] ids, params (string a, string b, int min, bool dobleSentido)[] calles)
    {
        var g = new GrafoVial();
        foreach (var id in ids)
            g.AgregarNodo(new NodoVial(id, id, TipoNodo.Interseccion));
        foreach (var c in calles)
        {
            g.AgregarTramo(c.a, c.b, c.min);
            if (c.dobleSentido) g.AgregarTramo(c.b, c.a, c.min);
        }
        return g;
    }

    // Devuelve 0 si todas pasan, 1 si alguna falla
    public static int Ejecutar()
    {
        _pasadas = 0;
        _falladas = 0;

        Console.WriteLine("═════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine(" EJECUTANDO SUITE DE PRUEBAS AUTOMATIZADAS (CP-01 a CP-25)");
        Console.WriteLine("═════════════════════════════════════════════════════════════════════════════\n");

        // Red de la traza de ejemplo de la Fase 1 (calles de doble sentido)
        var red = Crear(new[] { "I", "X1", "X2", "X3", "A1", "A2" },
            ("I", "X1", 4, true), ("I", "X2", 2, true), ("X2", "X1", 1, true),
            ("X1", "X3", 5, true), ("X2", "X3", 8, true), ("X1", "A2", 10, true),
            ("X3", "A2", 2, true), ("X3", "A1", 3, true));
        Func<string, bool> hayAmbulancia = n => n == "A1" || n == "A2";

        // CP-01: traza de la Fase 1 -> A2, 10 min
        var r1 = BuscadorRutas.BuscarMasCercano(red, "I", hayAmbulancia);
        Verificar("CP-01 nodo encontrado es A2 (unidad U-02)", r1 != null && r1.NodoEncontrado == "A2");
        Verificar("CP-01 tiempo total es 10 min", r1 != null && Igual(r1.TiempoTotal, 10),
                  r1 == null ? "(null)" : $"(dio {r1.TiempoTotal})");

        // CP-02: ruta ambulancia -> incidente con SeguirPrevio
        var rutaIda = r1 != null ? BuscadorRutas.SeguirPrevio(r1.Previo, r1.NodoEncontrado) : new List<string>();
        Verificar("CP-02 SeguirPrevio da A2,X3,X1,X2,I",
                  string.Join(",", rutaIda) == "A2,X3,X1,X2,I", $"(dio {string.Join(",", rutaIda)})");

        // CP-03: la calle directa I-X1 (4) pierde contra I-X2-X1 (3)
        Verificar("CP-03 previo[X1] es X2", r1 != null && r1.Previo["X1"] == "X2");

        // CP-04: A2 por X1 costaría 13, por X3 son 10
        Verificar("CP-04 previo[A2] es X3 (no X1)", r1 != null && r1.Previo["A2"] == "X3");

        // CP-05: terminación temprana, A1 (11 min) no se elige
        Verificar("CP-05 no se elige A1 (11 min) porque A2 (10 min) es más cercana", r1 != null && r1.NodoEncontrado != "A1");

        // CP-06: ReconstruirRuta con pila (incidente -> hospital)
        var r2 = BuscadorRutas.BuscarMasCercano(red, "I", n => n == "A1");
        var rutaTraslado = r2 != null ? BuscadorRutas.ReconstruirRuta(r2.Previo, r2.NodoEncontrado) : new List<string>();
        Verificar("CP-06 ReconstruirRuta da I,X2,X1,X3,A1 (orden de viaje)",
                  string.Join(",", rutaTraslado) == "I,X2,X1,X3,A1", $"(dio {string.Join(",", rutaTraslado)})");
        Verificar("CP-06 tiempo de traslado es 11 min", r2 != null && Igual(r2.TiempoTotal, 11));

        // CP-07 (borde): el origen ya es el objetivo -> 0 min
        var r3 = BuscadorRutas.BuscarMasCercano(red, "A1", hayAmbulancia);
        Verificar("CP-07 origen ya es objetivo: 0 min", r3 != null && Igual(r3.TiempoTotal, 0) && r3.NodoEncontrado == "A1");
        Verificar("CP-07 ruta de un solo nodo",
                  r3 != null && string.Join(",", BuscadorRutas.ReconstruirRuta(r3.Previo, "A1")) == "A1");

        // CP-08 (borde): ningún objetivo alcanzable -> null
        Verificar("CP-08 sin objetivo alcanzable devuelve null",
                  BuscadorRutas.BuscarMasCercano(red, "I", n => false) == null);

        // CP-09 (borde): nodo aislado
        var aislado = Crear(new[] { "Z", "A1" });
        Verificar("CP-09 incidente en nodo aislado devuelve null",
                  BuscadorRutas.BuscarMasCercano(aislado, "Z", hayAmbulancia) == null);

        // CP-10 (borde): calle de un solo sentido
        var dirigido = Crear(new[] { "A", "B" }, ("A", "B", 3, false));
        Verificar("CP-10 A->B sí se alcanza",
                  Igual(BuscadorRutas.BuscarMasCercano(dirigido, "A", n => n == "B")?.TiempoTotal ?? -1, 3));
        Verificar("CP-10 B->A no se alcanza (un solo sentido)",
                  BuscadorRutas.BuscarMasCercano(dirigido, "B", n => n == "A") == null);

        // CP-11 (borde): tiempo negativo -> ArgumentException
        bool lanzo = false;
        try
        {
            var negativo = Crear(new[] { "A", "B" }, ("A", "B", -2, false));
            BuscadorRutas.BuscarMasCercano(negativo, "A", n => n == "B");
        }
        catch (ArgumentException)
        {
            lanzo = true;
        }
        Verificar("CP-11 tiempo negativo lanza ArgumentException", lanzo);

        // CP-12 (borde): origen vacío o inexistente -> ArgumentException
        bool e1 = false, e2 = false;
        try { BuscadorRutas.BuscarMasCercano(red, "", hayAmbulancia); } catch (ArgumentException) { e1 = true; }
        try { BuscadorRutas.BuscarMasCercano(red, "NO_EXISTE", hayAmbulancia); } catch (ArgumentException) { e2 = true; }
        Verificar("CP-12 origen vacío lanza ArgumentException", e1);
        Verificar("CP-12 origen inexistente lanza ArgumentException", e2);

        // CP-13: empate de tiempos -> devuelve una de las dos a 5 min
        var empate = Crear(new[] { "I", "A1", "A2" }, ("I", "A1", 5, true), ("I", "A2", 5, true));
        var r6 = BuscadorRutas.BuscarMasCercano(empate, "I", hayAmbulancia);
        Verificar("CP-13 empate: devuelve una unidad a 5 min",
                  r6 != null && Igual(r6.TiempoTotal, 5) && (r6.NodoEncontrado == "A1" || r6.NodoEncontrado == "A2"));

        // CP-14: rodeo de 2 min gana al directo de 10 min
        var rodeo = Crear(new[] { "I", "X1", "H" }, ("I", "H", 10, false), ("I", "X1", 1, false), ("X1", "H", 1, false));
        var r7 = BuscadorRutas.BuscarMasCercano(rodeo, "I", n => n == "H");
        Verificar("CP-14 elige el rodeo de 2 min sobre el directo de 10 min", r7 != null && Igual(r7.TiempoTotal, 2));
        Verificar("CP-14 ruta I,X1,H", r7 != null && string.Join(",", BuscadorRutas.ReconstruirRuta(r7.Previo, "H")) == "I,X1,H");

        // CP-15: mapa oficial del equipo (GrafoVial.CrearMapaEjemplo): traslado SALVADOR -> MQ-ISSS (11 min)
        var mapa = GrafoVial.CrearMapaEjemplo();
        var hosp = BuscadorRutas.BuscarMasCercano(mapa, "SALVADOR", n => n == "ROSALES" || n == "MQ-ISSS");
        Verificar("CP-15 hospital más cercano a SALVADOR en mapa oficial es MQ-ISSS en 11 min",
                  hosp != null && hosp.NodoEncontrado == "MQ-ISSS" && Igual(hosp.TiempoTotal, 11),
                  hosp == null ? "(null)" : $"(dio {hosp.NodoEncontrado} en {hosp.TiempoTotal})");
        var rutaHosp = hosp != null ? BuscadorRutas.ReconstruirRuta(hosp.Previo, hosp.NodoEncontrado) : new List<string>();
        Verificar("CP-15 ruta de traslado SALVADOR,ESCALON,MQ-ISSS",
                  string.Join(",", rutaHosp) == "SALVADOR,ESCALON,MQ-ISSS", $"(dio {string.Join(",", rutaHosp)})");

        // CP-16: grafo TRANSPUESTO en el mapa oficial (CRUZ-ROJA -> SALVADOR = 7 min vs COMANDOS -> SALVADOR = 8 min)
        var gt = mapa.ObtenerGrafoTranspuesto();
        var amb = BuscadorRutas.BuscarMasCercano(gt, "SALVADOR", n => n == "CRUZ-ROJA" || n == "COMANDOS");
        Verificar("CP-16 ambulancia más cercana a SALVADOR vía GT es CRUZ-ROJA en 7 min",
                  amb != null && amb.NodoEncontrado == "CRUZ-ROJA" && Igual(amb.TiempoTotal, 7),
                  amb == null ? "(null)" : $"(dio {amb.NodoEncontrado} en {amb.TiempoTotal})");
        var rutaAmb = amb != null ? BuscadorRutas.SeguirPrevio(amb.Previo, amb.NodoEncontrado) : new List<string>();
        Verificar("CP-16 ruta de la ambulancia CRUZ-ROJA,ROOSEVELT,SALVADOR",
                  string.Join(",", rutaAmb) == "CRUZ-ROJA,ROOSEVELT,SALVADOR", $"(dio {string.Join(",", rutaAmb)})");

        // CP-17: grafo dirigido de 1 sentido: N1 -> N2 (4) -> N4 (5); desde N4 en GT sí llega a N1, en G no
        var mapaDirigido = Crear(new[] { "N1", "N2", "N4" }, ("N1", "N2", 4, false), ("N2", "N4", 5, false));
        var ambDir = BuscadorRutas.BuscarMasCercano(mapaDirigido.ObtenerGrafoTranspuesto(), "N4", n => n == "N1");
        Verificar("CP-17 en mapa de 1 sentido, N4 alcanza N1 en GT (9 min) pero no en G",
                  ambDir != null && Igual(ambDir.TiempoTotal, 9) &&
                  BuscadorRutas.BuscarMasCercano(mapaDirigido, "N4", n => n == "N1") == null);

        // CP-18: ColaTriaje (Min-Heap manual): Rojo > Amarillo > Verde y desempate FIFO
        var cola = new ColaTriaje();
        var baseTime = DateTime.Now;
        cola.Insertar(new Emergencia("E-VERDE", "Paciente Verde", NivelTriaje.Verde, "SALVADOR", baseTime));
        cola.Insertar(new Emergencia("E-AMAR", "Paciente Amarillo", NivelTriaje.Amarillo, "SALVADOR", baseTime.AddSeconds(1)));
        cola.Insertar(new Emergencia("E-ROJO-2", "Paciente Rojo 2", NivelTriaje.Rojo, "SALVADOR", baseTime.AddSeconds(10)));
        cola.Insertar(new Emergencia("E-ROJO-1", "Paciente Rojo 1", NivelTriaje.Rojo, "SALVADOR", baseTime.AddSeconds(2)));

        Verificar("CP-18 ColaTriaje extrae primero ROJO más antiguo (E-ROJO-1)",
                  cola.ExtraerMinimo().Id == "E-ROJO-1");
        Verificar("CP-18 ColaTriaje extrae segundo ROJO (E-ROJO-2)",
                  cola.ExtraerMinimo().Id == "E-ROJO-2");
        Verificar("CP-18 ColaTriaje extrae AMARILLO antes que VERDE",
                  cola.ExtraerMinimo().Id == "E-AMAR" && cola.ExtraerMinimo().Id == "E-VERDE");

        // CP-19: ActualizarPesoTramo redirige hacia ruta alternativa cuando hay congestión
        var mapaTrafico = GrafoVial.CrearMapaEjemplo();
        bool actualizado = mapaTrafico.ActualizarPesoTramo("CRUZ-ROJA", "ROOSEVELT", 20, dobleSentido: true);
        var ambTrasTrafico = BuscadorRutas.BuscarMasCercano(
            mapaTrafico.ObtenerGrafoTranspuesto(),
            "SALVADOR",
            n => n == "CRUZ-ROJA" || n == "COMANDOS");
        Verificar("CP-19 congestión en CRUZ-ROJA<->ROOSEVELT redirige despacho hacia COMANDOS (8 min)",
                  actualizado && ambTrasTrafico != null &&
                  ambTrasTrafico.NodoEncontrado == "COMANDOS" && Igual(ambTrasTrafico.TiempoTotal, 8));

        // CP-20: EliminarTramo simula calle cerrada y obliga a buscar ruta alterna
        var mapaCierre = GrafoVial.CrearMapaEjemplo();
        bool cerrado = mapaCierre.EliminarTramo("ROOSEVELT", "SALVADOR", dobleSentido: true);
        var gtCierre = mapaCierre.ObtenerGrafoTranspuesto();
        var ambCierre = BuscadorRutas.BuscarMasCercano(gtCierre, "SALVADOR", n => n == "CRUZ-ROJA" || n == "COMANDOS");
        Verificar("CP-20 cerrar ROOSEVELT<->SALVADOR deja a COMANDOS como única opción (8 min)",
                  cerrado && ambCierre != null && ambCierre.NodoEncontrado == "COMANDOS" && Igual(ambCierre.TiempoTotal, 8),
                  ambCierre == null ? "(null)" : $"(dio {ambCierre.NodoEncontrado} en {ambCierre.TiempoTotal})");
        Verificar("CP-20 sin esa calle, CRUZ-ROJA ya no puede llegar a SALVADOR (null)",
                  BuscadorRutas.BuscarMasCercano(gtCierre, "SALVADOR", n => n == "CRUZ-ROJA") == null);

        // CP-21: EliminarTramo devuelve false si el tramo no existe y respeta sentido unico
        var mapaUnSentido = Crear(new[] { "A", "B" }, ("A", "B", 3, false));
        Verificar("CP-21 eliminar un tramo inexistente (B->A) devuelve false",
                  !mapaUnSentido.EliminarTramo("B", "A"));
        Verificar("CP-21 eliminar A->B devuelve true y B queda inalcanzable",
                  mapaUnSentido.EliminarTramo("A", "B") &&
                  BuscadorRutas.BuscarMasCercano(mapaUnSentido, "A", n => n == "B") == null);

        // CP-22: metricas de nodos explorados y tiempo en Dijkstra
        var mapaMetricas = GrafoVial.CrearMapaEjemplo();
        var resMetricas = BuscadorRutas.BuscarMasCercano(mapaMetricas, "SALVADOR", n => n == "ROSALES" || n == "MQ-ISSS");
        Verificar("CP-22 terminación temprana: explora menos nodos que el total del grafo",
                  resMetricas != null && resMetricas.NodosExplorados > 0 &&
                  resMetricas.NodosExplorados < mapaMetricas.CantidadNodos,
                  resMetricas == null ? "(null)" : $"(exploró {resMetricas.NodosExplorados} de {mapaMetricas.CantidadNodos})");
        Verificar("CP-22 el tiempo de ejecución medido no es negativo",
                  resMetricas != null && resMetricas.TiempoEjecucionMs >= 0);

        // CP-23: calles de sentido unico en InicializadorMapa
        var mapaOficial = InicializadorMapa.CrearMapaVial();
        var idaAmb = BuscadorRutas.BuscarMasCercano(mapaOficial.ObtenerGrafoTranspuesto(), "PLAZA-GB", n => n == "CRUZ-VERDE");
        var vueltaBase = BuscadorRutas.BuscarMasCercano(mapaOficial, "PLAZA-GB", n => n == "CRUZ-VERDE");
        Verificar("CP-23 CRUZ-VERDE llega a PLAZA-GB en 4 min (CONSTITUCION -> PLAZA-GB es de sentido único)",
                  idaAmb != null && Igual(idaAmb.TiempoTotal, 4),
                  idaAmb == null ? "(null)" : $"(dio {idaAmb.TiempoTotal})");
        Verificar("CP-23 volver de PLAZA-GB a CRUZ-VERDE toma 13 min (PLAZA-GB -> ROOSEVELT -> HEROES -> CONSTITUCION -> CRUZ-VERDE)",
                  vueltaBase != null && Igual(vueltaBase.TiempoTotal, 13),
                  vueltaBase == null ? "(null)" : $"(dio {vueltaBase.TiempoTotal})");

        // CP-24: Hospital no pasa de su capacidad total al liberar camas
        var hospitalPrueba = new Hospital("H-TEST", "Hospital de Prueba", 1, "ROSALES");
        bool ocupo = hospitalPrueba.OcuparCama();
        bool sinCamas = !hospitalPrueba.TieneCamasDisponibles();
        bool liberoUna = hospitalPrueba.LiberarCama();
        bool liberoOtra = hospitalPrueba.LiberarCama();
        Verificar("CP-24 ocupar la única cama deja al hospital sin camas", ocupo && sinCamas);
        Verificar("CP-24 liberar devuelve la cama, pero nunca más que la capacidad total",
                  liberoUna && !liberoOtra && hospitalPrueba.CamasDisponibles == 1);

        // CP-25: los datos iniciales apuntan a nodos validos del grafo
        var flota = InicializadorMapa.CrearFlotaAmbulancias();
        var redHospitalaria = InicializadorMapa.CrearRedHospitalaria();
        bool coherente = flota.Count == 3 && redHospitalaria.Count == 3;
        foreach (var a in flota) coherente &= mapaOficial.ContieneNodo(a.UbicacionActualNodoId);
        foreach (var hh in redHospitalaria) coherente &= mapaOficial.ContieneNodo(hh.UbicacionNodoId);
        Verificar("CP-25 hay 3 ambulancias y 3 hospitales, todos en nodos que existen en el grafo", coherente);

        Console.WriteLine();
        Console.WriteLine($"Resultado: {_pasadas} pasadas, {_falladas} falladas.");
        return _falladas == 0 ? 0 : 1;
    }
}
