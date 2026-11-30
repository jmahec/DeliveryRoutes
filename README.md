# DeliveryRoutes — Taller: Archivos Planos y Grafos

Programa de consola en C# / .NET 8 que lee el mapa de una ciudad (`city.txt`) y la lista de recogidas y entregas (`packages.txt`) y le arma al domiciliario la ruta más corta que encuentre para recoger y entregar todos los paquetes.

## Cómo ejecutarlo

```bash
dotnet build
dotnet run -- city.txt packages.txt D
dotnet run -- city_mini.txt packages_mini.txt A   # ejemplo pequeño
```

Si se ejecuta sin argumentos (`dotnet run`), el programa pide por consola las rutas de los dos archivos y la posición inicial. Si hay errores en los archivos, los muestra con su número de línea y termina sin calcular nada.

## Estrategia para ordenar las paradas

**¿Por qué no probamos todas las combinaciones?**
Con 30 paquetes hay 60 paradas (30 recogidas y 30 entregas). Aun respetando que un paquete se recoge antes de entregarse, quedan 60! / 2^30 órdenes posibles, un número de 73 cifras. Es imposible revisarlas todas, ni con el mejor computador del mundo. Este problema es una variante del agente viajero (Pickup and Delivery Problem) y no existe un algoritmo exacto que lo resuelva rápido para este tamaño, así que toca usar una heurística: no garantiza la ruta perfecta, pero da una muy buena en pocos segundos.

**Parte exacta: Dijkstra**
Primero resolví la parte que sí se puede hacer exacta: las distancias. Corro Dijkstra (con `PriorityQueue`) una vez desde la posición inicial y desde cada punto de recogida o entrega, y guardo en una tabla la distancia mínima entre cada par de puntos, más los predecesores para poder reconstruir el camino y mostrarlo. BFS no sirve porque cuenta calles, no metros, y el camino con menos calles no siempre es el más corto. Como el mapa es dirigido (calles de un solo sentido), ir de X a Y puede costar distinto que ir de Y a X, por eso la tabla guarda las dos direcciones. Después de esto el algoritmo ya no vuelve a tocar el grafo, solo trabaja con la tabla.

**Parte heurística: cómo se arma el orden**
1. **Inserción:** voy armando la ruta paquete por paquete. A cada paquete nuevo le pruebo todas las posiciones posibles para su recogida y su entrega (siempre la recogida antes) y lo meto donde menos alargue la ruta.
2. **Reubicar un paquete:** saco de la ruta la recogida y la entrega de un paquete y las vuelvo a insertar en su mejor posición. Hago esto con todos los paquetes mientras la ruta siga mejorando.
3. **Mover una parada:** agarro una sola parada y pruebo ponerla en otros lados, siempre cuidando que se siga cumpliendo "recoger antes de entregar".
4. **Reinicios:** el resultado depende del orden en que se prueban los paquetes, así que repito todo 400 veces con órdenes aleatorios distintos y me quedo con la mejor ruta. Uso `Random` con semilla fija (42) para que el resultado sea siempre el mismo al volver a correr el programa.

**Verificación**
Antes de imprimir, el programa comprueba que cada paquete se recoge y se entrega una sola vez (la entrega después de la recogida) y que el total mostrado es igual a la suma de los tramos.

## Estructura del proyecto

```
DeliveryRoutes/
|-- Program.cs            lee argumentos / consola, llama al backend, imprime
|-- Backend/
    |-- Edge.cs, Graph.cs     grafo dirigido con lista de adyacencia
    |-- DataFileException.cs  errores de validación (con número de línea)
    |-- CityFile.cs           carga y valida city.txt
    |-- PackageFile.cs        carga y valida packages.txt, agrupa por paquete
    |-- ShortestPaths.cs      Dijkstra y reconstrucción del camino
    |-- Package.cs, Stop.cs   modelos
    |-- RoutePlanner.cs       heurística de inserción + mejoras
    |-- RoutePrinter.cs       arma la salida de la sección 5
```

## Salida del ejemplo pequeño (`city_mini.txt`, `packages_mini.txt`, inicio `A`)

```
Posición inicial: A
Paquetes: 3 Ubicaciones: 7 Calles: 7 (1 de un solo sentido)

1. Ir de A a C (400 m): recoger paquete 1.
   Camino: A -> B -> C
2. Ir de C a E (350 m): recoger paquete 2.
   Camino: C -> B -> E
3. Ir de E a G (270 m): entregar paquete 1 y recoger paquete 3.
   Camino: E -> F -> G
4. Ir de G a A (820 m): entregar paquete 3.
   Camino: G -> F -> E -> B -> A
5. Ir de A a D (600 m): entregar paquete 2.
   Camino: A -> B -> C -> D

Todos los paquetes fueron recogidos y entregados.
Recorrido total: 2.44 km
```

Mismo total que la ruta óptima del enunciado (2.44 km); el orden es distinto pero de igual longitud.

## Salida completa (`city.txt`, `packages.txt`, inicio `D`)

```
Posición inicial: D
Paquetes: 30 Ubicaciones: 100 Calles: 142 (30 de un solo sentido)

1. En D: recoger paquete 18.
2. Ir de D a BE (620 m): recoger paquete 7.
   Camino: D -> BT -> BE
3. Ir de BE a X (490 m): recoger paquete 12.
   Camino: BE -> E -> X
4. Ir de X a BU (560 m): recoger paquetes 28 y 8.
   Camino: X -> B -> BU
5. Ir de BU a CN (430 m): recoger paquetes 1, 3 y 2.
   Camino: BU -> CN
6. Ir de CN a AM (780 m): recoger paquete 30.
   Camino: CN -> BU -> AM
7. Ir de AM a AX (270 m): recoger paquete 17.
   Camino: AM -> AK -> AX
8. Ir de AX a AQ (170 m): recoger paquete 9.
   Camino: AX -> AQ
9. Ir de AQ a BS (250 m): recoger paquete 25.
   Camino: AQ -> BS
10. Ir de BS a CH (460 m): recoger paquete 10.
   Camino: BS -> CT -> CJ -> CH
11. Ir de CH a CS (770 m): recoger paquete 19.
   Camino: CH -> CJ -> CT -> BS -> CS
12. Ir de CS a AP (770 m): recoger paquete 5.
   Camino: CS -> AE -> AP
13. Ir de AP a AT (350 m): recoger paquete 27.
   Camino: AP -> AT
14. Ir de AT a BW (1630 m): entregar paquete 30.
   Camino: AT -> AQ -> AX -> S -> K -> N -> BW
15. Ir de BW a CL (270 m): recoger paquete 14.
   Camino: BW -> CL
16. Ir de CL a R (360 m): recoger paquetes 6 y 21.
   Camino: CL -> R
17. Ir de R a BN (810 m): entregar paquete 7.
   Camino: R -> CL -> BN
18. Ir de BN a BM (1600 m): entregar paquetes 2 y 10.
   Camino: BN -> Y -> AV -> CG -> AS -> BM
19. Ir de BM a AI (550 m): recoger paquete 24.
   Camino: BM -> AS -> AI
20. Ir de AI a AO (170 m): entregar paquete 3 y recoger paquete 11.
   Camino: AI -> AO
21. Ir de AO a BI (1460 m): recoger paquete 13.
   Camino: AO -> AI -> CG -> BH -> BL -> CO -> BI
22. Ir de BI a Q (1380 m): recoger paquetes 22 y 29.
   Camino: BI -> CO -> AZ -> V -> O -> BY -> Q
23. Ir de Q a AA (1450 m): entregar paquete 12.
   Camino: Q -> BJ -> CI -> Z -> AA
24. Ir de AA a CP (1030 m): entregar paquete 9.
   Camino: AA -> Z -> CA -> BT -> CP
25. Ir de CP a AD (670 m): entregar paquetes 13 y 5.
   Camino: CP -> BT -> P -> CB -> AD
26. Ir de AD a AR (280 m): entregar paquete 8 y recoger paquete 20.
   Camino: AD -> AR
27. Ir de AR a BB (150 m): recoger paquete 16.
   Camino: AR -> BB
28. Ir de BB a AJ (400 m): entregar paquete 29 y recoger paquetes 23 y 26.
   Camino: BB -> AJ
29. Ir de AJ a AC (2030 m): entregar paquete 17.
   Camino: AJ -> BB -> AR -> AD -> CB -> P -> BT -> D -> AC
30. Ir de AC a CD (130 m): entregar paquete 25.
   Camino: AC -> CD
31. Ir de CD a BY (810 m): entregar paquete 16.
   Camino: CD -> BA -> BG -> BY
32. Ir de BY a BF (1170 m): entregar paquetes 18 y 23.
   Camino: BY -> O -> I -> BG -> BA -> AG -> BF
33. Ir de BF a BE (710 m): entregar paquete 21.
   Camino: BF -> X -> E -> BE
34. Ir de BE a T (440 m): entregar paquetes 24 y 27.
   Camino: BE -> T
35. Ir de T a CV (820 m): entregar paquete 28.
   Camino: T -> CF -> W -> CV
36. Ir de CV a CU (540 m): recoger paquete 15.
   Camino: CV -> BX -> CU
37. Ir de CU a M (1060 m): entregar paquete 1.
   Camino: CU -> CV -> W -> CM -> M
38. Ir de M a AE (430 m): entregar paquete 26.
   Camino: M -> CM -> AE
39. Ir de AE a AP (370 m): entregar paquetes 22 y 11.
   Camino: AE -> AP
40. Ir de AP a AT (350 m): entregar paquetes 14 y 15.
   Camino: AP -> AT
41. Ir de AT a AQ (200 m): entregar paquete 6.
   Camino: AT -> AQ
42. Ir de AQ a BV (800 m): entregar paquete 19.
   Camino: AQ -> AX -> F -> BV
43. Ir de BV a AB (470 m): recoger paquete 4.
   Camino: BV -> AB
44. Ir de AB a CT (1620 m): entregar paquete 4.
   Camino: AB -> BV -> F -> AX -> AQ -> BS -> CT
45. Ir de CT a CR (420 m): entregar paquete 20.
   Camino: CT -> CR

Todos los paquetes fueron recogidos y entregados.
Recorrido total: 30.50 km
```
