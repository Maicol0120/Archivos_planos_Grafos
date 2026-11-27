# Archivos planos y grafos - delivery routes

Console application in C#/.NET that loads a directed weighted city map and package pickup/delivery tasks. Dijkstra computes shortest paths; a heuristic orders the stops.

## Run

From this folder:

```powershell
dotnet run --project .\Backend\Backend.csproj -- .\city.txt .\packages.txt D
```

Small example from the assignment:

```powershell
dotnet run --project .\Backend\Backend.csproj -- .\city_mini.txt .\packages_mini.txt A
```

With no arguments, the program prompts for the two file paths and the starting location.

## Strategy

The loader represents streets as directed edges. `TwoWay` adds one edge in each direction; `OneWay` adds only the specified direction. Dijkstra runs from the starting point and each location with a task. The initial route greedily selects a nearby available action, where a delivery becomes available only after its pickup. The program then tries pair relocation and precedence-preserving single-stop moves. It repeats the process with randomized greedy starts and keeps the shortest route found. This is a heuristic and does not guarantee the global optimum; checking every valid order for 30 packages is computationally infeasible.

The program validates file formats, duplicate streets and tasks, actions, package IDs, locations, and reachability. It prints each stop, the street-by-street path, and the total distance.

## Small example output

```text
Starting location: A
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

## Full input output (starting at D)

```text
Starting location: D
Packages: 30 Locations: 100 Streets: 142 (30 one-way)
1. Go from D to BE (620 m): pick up package 7.
Path: D -> BT -> BE
2. Go from BE to AR (1110 m): pick up package 20.
Path: BE -> BT -> P -> CB -> AD -> AR
3. Go from AR to BB (150 m): pick up package 16.
Path: AR -> BB
4. Go from BB to AJ (400 m): pick up package 23 and pick up package 26.
Path: BB -> AJ
5. Go from AJ to D (1660 m): pick up package 18.
Path: AJ -> BB -> AR -> AD -> CB -> P -> BT -> D
6. Go from D to X (440 m): pick up package 12.
Path: D -> E -> X
7. Go from X to AP (540 m): pick up package 5.
Path: X -> B -> AP
8. Go from AP to AQ (550 m): pick up package 9.
Path: AP -> AT -> AQ
9. Go from AQ to CR (770 m): deliver package 20.
Path: AQ -> BS -> CT -> CR
10. Go from CR to CH (680 m): pick up package 10.
Path: CR -> BO -> CJ -> CH
11. Go from CH to CS (770 m): pick up package 19.
Path: CH -> CJ -> CT -> BS -> CS
12. Go from CS to AE (400 m): deliver package 26.
Path: CS -> AE
13. Go from AE to AM (760 m): pick up package 30.
Path: AE -> AP -> AM
14. Go from AM to BU (350 m): pick up package 8.
Path: AM -> BU
15. Go from BU to CN (430 m): pick up package 1 and pick up package 2 and pick up package 3.
Path: BU -> CN
16. Go from CN to BU (430 m): pick up package 28.
Path: CN -> BU
17. Go from BU to BF (790 m): deliver package 18 and deliver package 23.
Path: BU -> AU -> AG -> BF
18. Go from BF to Q (1010 m): pick up package 22 and pick up package 29.
Path: BF -> AG -> BA -> BG -> BY -> Q
19. Go from Q to BY (390 m): deliver package 16.
Path: Q -> BY
20. Go from BY to BI (920 m): pick up package 13.
Path: BY -> O -> I -> BI
21. Go from BI to AI (1760 m): pick up package 24.
Path: BI -> CO -> AZ -> V -> O -> I -> AF -> H -> AI
22. Go from AI to AO (170 m): deliver package 3 and pick up package 11.
Path: AI -> AO
23. Go from AO to BM (720 m): deliver package 2 and deliver package 10.
Path: AO -> AI -> AS -> BM
24. Go from BM to BN (1600 m): deliver package 7.
Path: BM -> AS -> CG -> AV -> Y -> BN
25. Go from BN to CL (450 m): pick up package 14.
Path: BN -> CL
26. Go from CL to R (360 m): pick up package 6 and pick up package 21.
Path: CL -> R
27. Go from R to BW (630 m): deliver package 30.
Path: R -> CL -> BW
28. Go from BW to AX (1440 m): pick up package 17.
Path: BW -> N -> K -> S -> AK -> AX
29. Go from AX to BV (630 m): deliver package 19.
Path: AX -> F -> BV
30. Go from BV to AB (470 m): pick up package 4.
Path: BV -> AB
31. Go from AB to AP (1760 m): deliver package 11.
Path: AB -> BV -> F -> AX -> AK -> AM -> AP
32. Go from AP to AT (350 m): pick up package 27.
Path: AP -> AT
33. Go from AT to AQ (200 m): deliver package 6.
Path: AT -> AQ
34. Go from AQ to BS (250 m): pick up package 25.
Path: AQ -> BS
35. Go from BS to CT (100 m): deliver package 4.
Path: BS -> CT
36. Go from CT to CU (1140 m): pick up package 15.
Path: CT -> BK -> CV -> BX -> CU
37. Go from CU to CV (360 m): deliver package 28.
Path: CU -> CV
38. Go from CV to M (700 m): deliver package 1.
Path: CV -> W -> CM -> M
39. Go from M to AP (800 m): deliver package 22.
Path: M -> CM -> AE -> AP
40. Go from AP to AT (350 m): deliver package 14 and deliver package 15.
Path: AP -> AT
41. Go from AT to T (1890 m): deliver package 24 and deliver package 27.
Path: AT -> AP -> AE -> CM -> W -> CF -> T
42. Go from T to BE (440 m): deliver package 21.
Path: T -> BE
43. Go from BE to AC (820 m): deliver package 17.
Path: BE -> E -> X -> AC
44. Go from AC to CD (130 m): deliver package 25.
Path: AC -> CD
45. Go from CD to AA (1000 m): deliver package 12.
Path: CD -> CK -> CI -> Z -> AA
46. Go from AA to CP (1030 m): deliver package 9.
Path: AA -> Z -> CA -> BT -> CP
47. Go from CP to AD (670 m): deliver package 5 and deliver package 13.
Path: CP -> BT -> P -> CB -> AD
48. Go from AD to AR (280 m): deliver package 8.
Path: AD -> AR
49. Go from AR to AJ (550 m): deliver package 29.
Path: AR -> BB -> AJ
All packages have been picked up and delivered.
Total distance: 34,22 km
```

