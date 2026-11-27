# Taller: Archivos planos y grafos

Aplicación de consola en C#/.NET que carga el mapa de la ciudad y las tareas de recogida y entrega. Usa un grafo dirigido ponderado y Dijkstra para calcular caminos mínimos, y una heurística para ordenar las paradas.

## Cómo ejecutar

Abre CMD en esta carpeta o navega hasta ella:

```cmd
cd /d "C:\Repository\Archivos planos & Grafos"
dotnet run --project ".\Backend\Backend.csproj" -- ".\city.txt" ".\packages.txt" D
```

El programa también se puede ejecutar sin argumentos; pedirá la ruta de `city.txt`, la ruta de `packages.txt` y la ubicación inicial. Para el caso pequeño del enunciado:

```cmd
dotnet run --project ".\Backend\Backend.csproj" -- ".\city_mini.txt" ".\packages_mini.txt" A
```

La salida aparece en la consola y el resultado completo del caso principal está guardado en `salida.txt`. En Visual Studio, selecciona el perfil `Backend` y presiona **F5**: el perfil ya incluye los dos archivos y el inicio en `D`.

## Estrategia

Cada calle `TwoWay` se carga como dos aristas dirigidas y cada calle `OneWay` como una sola arista en el sentido permitido. Dijkstra se ejecuta desde la ubicación inicial y desde cada punto que tiene tareas; las distancias y caminos resultantes se reutilizan para evaluar las rutas.

La ruta inicial se construye eligiendo una tarea disponible cercana. Una entrega solo queda disponible después de recoger el paquete. Después, el programa intenta reubicar pares de recogida y entrega y mover paradas individuales, respetando la precedencia. Se prueban varias rutas iniciales, incluidas algunas aleatorias con semilla fija, y se conserva la de menor distancia encontrada. Es una heurística: no garantiza el óptimo global. Probar todas las órdenes posibles para 30 paquetes no es viable por su crecimiento combinatorio.

El cargador valida el formato de las líneas, las calles repetidas, acciones y paquetes duplicados o incompletos, ubicaciones desconocidas y alcanzabilidad. La salida detalla las paradas, los paquetes que se recogen o entregan, el camino entre ubicaciones y la distancia total.

## Salida del caso pequeño

```textStarting location: A
Packages: 3 Locations: 7 Streets: 7 (1 one-way)
1. Go from A to C (400 m): pick up package 1.
Path: A -> B -> C
2. Go from C to G (620 m): deliver package 1 and pick up package 3.
Path: C -> B -> E -> F -> G
3. Go from G to E (270 m): pick up package 2.
Path: G -> F -> E
4. Go from E to A (550 m): deliver package 3.
Path: E -> B -> A
5. Go from A to D (600 m): deliver package 2.
Path: A -> B -> C -> D
All packages have been picked up and delivered.
Total distance: 2,44 km
```

## Salida completa del caso principal (inicio en D)

```text
Starting location: D
Packages: 30 Locations: 100 Streets: 142 (30 one-way)
1. Go from D to X (440 m): pick up package 12.
Path: D -> E -> X
2. Go from X to BE (490 m): pick up package 7.
Path: X -> E -> BE
3. Go from BE to D (620 m): pick up package 18.
Path: BE -> BT -> D
4. Go from D to AA (640 m): deliver package 12.
Path: D -> Z -> AA
5. Go from AA to Q (1450 m): pick up package 22 and pick up package 29.
Path: AA -> Z -> CI -> BJ -> Q
6. Go from Q to BI (1310 m): pick up package 13.
Path: Q -> BY -> O -> I -> BI
7. Go from BI to AP (2200 m): pick up package 5.
Path: BI -> CO -> AZ -> V -> O -> I -> BG -> BA -> AG -> BF -> X -> B -> AP
8. Go from AP to AT (350 m): pick up package 27.
Path: AP -> AT
9. Go from AT to AX (370 m): pick up package 17.
Path: AT -> AQ -> AX
10. Go from AX to AQ (170 m): pick up package 9.
Path: AX -> AQ
11. Go from AQ to CH (710 m): pick up package 10.
Path: AQ -> BS -> CT -> CJ -> CH
12. Go from CH to BS (460 m): pick up package 25.
Path: CH -> CJ -> CT -> BS
13. Go from BS to CS (310 m): pick up package 19.
Path: BS -> CS
14. Go from CS to AP (770 m): deliver package 22.
Path: CS -> AE -> AP
15. Go from AP to AM (390 m): pick up package 30.
Path: AP -> AM
16. Go from AM to BU (350 m): pick up package 8 and pick up package 28.
Path: AM -> BU
17. Go from BU to CN (430 m): pick up package 1 and pick up package 2 and pick up package 3.
Path: BU -> CN
18. Go from CN to AO (1330 m): deliver package 3 and pick up package 11.
Path: CN -> BU -> BC -> A -> AO
19. Go from AO to AI (170 m): pick up package 24.
Path: AO -> AI
20. Go from AI to BM (550 m): deliver package 2 and deliver package 10.
Path: AI -> AS -> BM
21. Go from BM to BN (1600 m): deliver package 7.
Path: BM -> AS -> CG -> AV -> Y -> BN
22. Go from BN to R (810 m): pick up package 6 and pick up package 21.
Path: BN -> CL -> R
23. Go from R to CL (360 m): pick up package 14.
Path: R -> CL
24. Go from CL to BW (270 m): deliver package 30.
Path: CL -> BW
25. Go from BW to BF (2400 m): deliver package 18.
Path: BW -> N -> K -> S -> BP -> BC -> BU -> AU -> AG -> BF
26. Go from BF to CP (1120 m): deliver package 9.
Path: BF -> X -> E -> D -> BT -> CP
27. Go from CP to AD (670 m): deliver package 5 and deliver package 13.
Path: CP -> BT -> P -> CB -> AD
28. Go from AD to AR (280 m): deliver package 8 and pick up package 20.
Path: AD -> AR
29. Go from AR to BB (150 m): pick up package 16.
Path: AR -> BB
30. Go from BB to AJ (400 m): deliver package 29 and pick up package 23 and pick up package 26.
Path: BB -> AJ
31. Go from AJ to BE (1660 m): deliver package 21.
Path: AJ -> BB -> AR -> AD -> CB -> P -> BT -> BE
32. Go from BE to T (440 m): deliver package 24 and deliver package 27.
Path: BE -> T
33. Go from T to AC (1260 m): deliver package 17.
Path: T -> BE -> E -> X -> AC
34. Go from AC to CD (130 m): deliver package 25.
Path: AC -> CD
35. Go from CD to BY (810 m): deliver package 16.
Path: CD -> BA -> BG -> BY
36. Go from BY to BF (1170 m): deliver package 23.
Path: BY -> O -> I -> BG -> BA -> AG -> BF
37. Go from BF to AP (760 m): deliver package 11.
Path: BF -> X -> B -> AP
38. Go from AP to CV (1120 m): deliver package 28.
Path: AP -> AE -> CM -> W -> CV
39. Go from CV to CU (540 m): pick up package 15.
Path: CV -> BX -> CU
40. Go from CU to M (1060 m): deliver package 1.
Path: CU -> CV -> W -> CM -> M
41. Go from M to AE (430 m): deliver package 26.
Path: M -> CM -> AE
42. Go from AE to AT (720 m): deliver package 14 and deliver package 15.
Path: AE -> AP -> AT
43. Go from AT to AQ (200 m): deliver package 6.
Path: AT -> AQ
44. Go from AQ to BV (800 m): deliver package 19.
Path: AQ -> AX -> F -> BV
45. Go from BV to AB (470 m): pick up package 4.
Path: BV -> AB
46. Go from AB to CT (1620 m): deliver package 4.
Path: AB -> BV -> F -> AX -> AQ -> BS -> CT
47. Go from CT to CR (420 m): deliver package 20.
Path: CT -> CR
All packages have been picked up and delivered.
Total distance: 35,18 km
```

