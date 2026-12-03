# Sistema de Optimización de Rutas para el Despacho de Ambulancias (911)

Proyecto integrador de **Programación con Estructuras de Datos (PED941)** — **Fase 3 (Producto Terminado y Presentación Formal)**, Universidad Don Bosco (UDB Virtual), Ciclo 02-2026.

* **Repositorio:** https://github.com/AndyAlvarado777/DespachoAmbulancias
* **Video de presentación y demo:** *(Agregar enlace público de YouTube / OneDrive antes de la entrega)*

---

## Integrantes — Grupo C

| Carnet | Nombre | Rol Principal |
| :--- | :--- | :--- |
| `AD262401` | Andy Alfredo Alvarado Diaz | Arquitectura POO, interfaz de consola e integración |
| `HH132104` | Eduardo Ernesto Henríquez Cañas | Capa de datos, topología vial y escenarios |
| `GG252398` | Jefferson André González Guillén | Gobernanza, documentación técnica y pruebas |
| `GZ221985` | Marvin Salvador Gonzalez Zetino | Estructuras de datos (`ColaTriaje` Min-Heap y `GrafoVial`) |
| `MV253544` | Juan Carlos Monge Ventura | Motor de Dijkstra (`BuscadorRutas`), Big-O y suite de pruebas |

---

## Estructuras de Datos y Algoritmos Implementados

1. **Grafo Dirigido Ponderado ($G$ y Grafo Transpuesto $G^T$)** (`DataStructures/GrafoVial.cs`): implementado con listas de adyacencia sobre tablas hash (`Dictionary`) para modelar intersecciones, calles de uno o doble sentido y actualización dinámica de tiempos por tráfico (`ActualizarPesoTramo`).
2. **Cola de Prioridad con Montículo Binario Manual (Min-Heap)** (`DataStructures/ColaTriaje.cs`): gestiona las llamadas al 911 por nivel de triaje clínico (`Rojo > Amarillo > Verde`) con desempate FIFO en $\mathcal{O}(\log N)$.
3. **Dijkstra con Terminación Temprana** (`Algorithms/BuscadorRutas.cs`): busca la ambulancia disponible más cercana sobre $G^T$ y el hospital con camas disponibles más cercano sobre $G$, deteniéndose al confirmar el primer objetivo óptimo en $\mathcal{O}((V + E) \log V)$.
4. **Pila LIFO (`Stack<string>`)**: reconstruye en orden de recorrido la ruta hacia el hospital (`ReconstruirRuta`) en $\mathcal{O}(k)$, complementando `SeguirPrevio` sobre $G^T$.
5. **Tablas Hash (`Dictionary` / `HashSet`)**: acceso $\mathcal{O}(1)$ promedio a vértices, distancias acumuladas, predecesores y nodos visitados.

---

## Arquitectura del Proyecto

```text
DespachoAmbulancias/
├── README.md
├── DespachoAmbulancias.sln
└── DespachoAmbulancias/
    ├── DespachoAmbulancias.csproj
    ├── Program.cs                         # Menú interactivo conectado de punta a punta
    ├── Models/                            # Entidades de dominio POO
    │   ├── Enums.cs
    │   ├── NodoVial.cs
    │   ├── Tramo.cs
    │   ├── Emergencia.cs
    │   ├── Ambulancia.cs
    │   ├── Hospital.cs
    │   └── Asignacion.cs
    ├── DataStructures/                    # Estructuras principales
    │   ├── GrafoVial.cs
    │   └── ColaTriaje.cs
    ├── Algorithms/                        # Motor de rutas óptimas
    │   └── BuscadorRutas.cs
    ├── Data/                              # Carga inicial de red vial y recursos
    │   └── InicializadorMapa.cs
    └── Tests/                             # Casos de prueba automatizados
        └── PruebasBuscadorRutas.cs
```

---

## Requisitos y Ejecución

* **SDK requerido:** `.NET 8.0` (compatible con `.NET 8.0+`).

### Compilar la solución
```bash
dotnet build DespachoAmbulancias.sln
```

### Ejecutar el sistema interactivo
```bash
dotnet run --project DespachoAmbulancias/DespachoAmbulancias.csproj
```

### Ejecutar la suite de pruebas automatizadas (`CP-01` a `CP-25`)
```bash
dotnet run --project DespachoAmbulancias/DespachoAmbulancias.csproj -- --test
```

---

## Funcionalidades del Menú Principal

1. **Registrar llamada de emergencia al 911:** valida nodo y nivel de triaje e inserta en el Min-Heap (`ColaTriaje`).
2. **Despachar siguiente emergencia:** extrae la emergencia más grave, calcula ambulancia óptima vía $G^T$, hospital con camas vía $G$, imprime rutas con métricas de exploración y actualiza flota/camas (con reencolado controlado si no hay recursos o ruta).
3. **Consultar estado de recursos:** muestra tabla de ambulancias, hospitales (camas libres) y cola de espera ordenada sin destruir el heap.
4. **Visualizar red vial:** muestra vértices, lista de adyacencia de $G$ y verificación del grafo transpuesto $G^T$.
5. **Actualizar tiempo de tramo:** modifica pesos en minutos para simular tráfico o congestión vial en vivo.
6. **Cerrar una calle:** bloquea temporalmente un tramo vial (uno o ambos sentidos) para probar desvíos o aislamiento.
7. **Dar de alta a un paciente:** libera una cama en el hospital indicado sin exceder su capacidad total.
8. **Ejecutar pruebas automatizadas:** corre las 40 verificaciones (`CP-01` a `CP-25`) directamente desde el menú.
9. **Salir del sistema.**
