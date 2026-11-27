using System.Globalization;

try
{
    var args2 = args;
    string cityPath, packagePath, start;
    if (args2.Length >= 3) { cityPath = args2[0]; packagePath = args2[1]; start = args2[2]; }
    else
    {
        Console.Write("City file path: "); cityPath = Console.ReadLine()?.Trim().Trim('"') ?? "";
        Console.Write("Package file path: "); packagePath = Console.ReadLine()?.Trim().Trim('"') ?? "";
        Console.Write("Starting location: "); start = Console.ReadLine()?.Trim() ?? "";
    }
    var city = CityGraph.Load(cityPath);
    if (!city.Vertices.Contains(start)) throw new InvalidDataException($"Starting location '{start}' does not exist in the map.");
    var packages = Package.Load(packagePath, city.Vertices);
    var planner = new Planner(city, packages, start);
    var route = planner.Plan();
    RoutePrinter.Print(city, packages, start, route, planner);
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Error: {ex.Message}");
    Environment.ExitCode = 1;
}

sealed class CityGraph
{
    public HashSet<string> Vertices { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, List<(string To, int Meters)>> Edges { get; } = new(StringComparer.Ordinal);
    public int Streets { get; private set; }
    public int OneWays { get; private set; }
    public static CityGraph Load(string path)
    {
        var graph = new CityGraph(); var seen = new HashSet<string>(StringComparer.Ordinal); int lineNo = 0;
        foreach (var raw in File.ReadLines(path))
        {
            lineNo++; var line = raw.Trim(); if (line.Length == 0 || line.StartsWith('#')) continue;
            var f = line.Split(',').Select(x => x.Trim()).ToArray();
            if (f.Length != 4) throw new InvalidDataException($"{path}, line {lineNo}: expected 4 fields.");
            if (!int.TryParse(f[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int distance) || distance <= 0)
                throw new InvalidDataException($"{path}, line {lineNo}: distance must be a positive integer.");
            bool twoWay = f[3].Equals("TwoWay", StringComparison.OrdinalIgnoreCase);
            bool oneWay = f[3].Equals("OneWay", StringComparison.OrdinalIgnoreCase);
            if (!twoWay && !oneWay) throw new InvalidDataException($"{path}, line {lineNo}: invalid direction '{f[3]}'.");
            string key = string.CompareOrdinal(f[0], f[1]) < 0 ? f[0] + "|" + f[1] : f[1] + "|" + f[0];
            if (f[0] == f[1] || !seen.Add(key)) throw new InvalidDataException($"{path}, line {lineNo}: duplicate street or self-loop.");
            graph.Vertices.Add(f[0]); graph.Vertices.Add(f[1]);
            graph.Add(f[0], f[1], distance); if (twoWay) graph.Add(f[1], f[0], distance); else graph.OneWays++;
            graph.Streets++;
        }
        if (graph.Vertices.Count == 0) throw new InvalidDataException("The city file contains no locations.");
        return graph;
    }
    void Add(string from, string to, int meters) { if (!Edges.TryGetValue(from, out var list)) Edges[from] = list = new(); list.Add((to, meters)); }
    public (Dictionary<string, long> Dist, Dictionary<string, string> Prev) Dijkstra(string source)
    {
        var dist = Vertices.ToDictionary(x => x, _ => long.MaxValue, StringComparer.Ordinal); var prev = new Dictionary<string, string>(StringComparer.Ordinal);
        dist[source] = 0; var q = new PriorityQueue<string, long>(); q.Enqueue(source, 0);
        while (q.TryDequeue(out var u, out var du))
        {
            if (du != dist[u]) continue;
            if (!Edges.TryGetValue(u, out var edges)) continue;
            foreach (var (v, w) in edges) if (du + w < dist[v]) { dist[v] = du + w; prev[v] = u; q.Enqueue(v, dist[v]); }
        }
        return (dist, prev);
    }
}

sealed record Package(int Id, string Pickup, string Delivery)
{
    public static List<Package> Load(string path, HashSet<string> vertices)
    {
        var tasks = new Dictionary<int, (string? P, string? D)>(); int lineNo = 0;
        foreach (var raw in File.ReadLines(path))
        {
            lineNo++; var line = raw.Trim(); if (line.Length == 0 || line.StartsWith('#')) continue;
            var f = line.Split(',').Select(x => x.Trim()).ToArray();
            if (f.Length != 3) throw new InvalidDataException($"{path}, line {lineNo}: expected 3 fields.");
            if (!vertices.Contains(f[0])) throw new InvalidDataException($"{path}, line {lineNo}: unknown location '{f[0]}'.");
            if (!int.TryParse(f[2], out int id) || id <= 0) throw new InvalidDataException($"{path}, line {lineNo}: invalid package ID.");
            if (!f[1].Equals("Pickup", StringComparison.OrdinalIgnoreCase) && !f[1].Equals("Delivery", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"{path}, line {lineNo}: invalid action '{f[1]}'.");
            tasks.TryGetValue(id, out var pair);
            if (f[1].Equals("Pickup", StringComparison.OrdinalIgnoreCase)) { if (pair.P != null) throw new InvalidDataException($"{path}, line {lineNo}: duplicate pickup for package {id}."); pair.P = f[0]; }
            else { if (pair.D != null) throw new InvalidDataException($"{path}, line {lineNo}: duplicate delivery for package {id}."); pair.D = f[0]; }
            tasks[id] = pair;
        }
        foreach (var (id, p) in tasks) if (p.P == null || p.D == null) throw new InvalidDataException($"Package {id} must have one pickup and one delivery.");
        if (tasks.Count == 0) throw new InvalidDataException("The package file contains no tasks.");
        return tasks.OrderBy(x => x.Key).Select(x => new Package(x.Key, x.Value.P!, x.Value.D!)).ToList();
    }
}

sealed record Stop(string Location, bool Pickup, int PackageId);

sealed class Planner
{
    readonly CityGraph city; readonly List<Package> packages; readonly string start;
    readonly Random random = new(42);
    readonly Dictionary<string, Dictionary<string, long>> distances = new(StringComparer.Ordinal);
    readonly Dictionary<string, Dictionary<string, string>> previous = new(StringComparer.Ordinal);
    public Planner(CityGraph c, List<Package> p, string s) { city = c; packages = p; start = s; }
    void Prepare()
    {
        var points = packages.SelectMany(p => new[] { p.Pickup, p.Delivery }).Append(start).Distinct(StringComparer.Ordinal);
        foreach (var point in points) { var result = city.Dijkstra(point); distances[point] = result.Dist; previous[point] = result.Prev; }
        foreach (var a in points) foreach (var b in points) if (distances[a][b] == long.MaxValue) throw new InvalidDataException($"No route exists from '{a}' to '{b}'.");
    }
    public List<Stop> Plan()
    {
        Prepare();
        if (packages.Count <= 7) return ExactSmall();
        List<Stop>? bestRoute = null; long bestCost = long.MaxValue;
        for (int attempt = 0; attempt < 80; attempt++)
        {
            var initial = attempt < 5 ? Greedy(attempt > 0) : RandomValidRoute();
            var candidate = Improve(initial); long cost = Cost(candidate);
            if (cost < bestCost) { bestCost = cost; bestRoute = candidate; }
        }
        return bestRoute!;
    }
    List<Stop> Improve(List<Stop> route)
    {
        bool changed = true; int passes = 0;
        while (changed && passes++ < 8)
        {
            changed = false;
            foreach (var pkg in packages.OrderBy(_ => random.Next()))
            {
                var reduced = route.Where(x => x.PackageId != pkg.Id).ToList(); long best = Cost(reduced); List<Stop>? bestRoute = null;
                for (int i = 0; i <= reduced.Count; i++) for (int j = i + 1; j <= reduced.Count + 1; j++)
                {
                    var candidate = new List<Stop>(reduced); candidate.Insert(i, new Stop(pkg.Pickup, true, pkg.Id)); candidate.Insert(j, new Stop(pkg.Delivery, false, pkg.Id));
                    long c = Cost(candidate); if (c < best) { best = c; bestRoute = candidate; }
                }
                if (bestRoute != null && best < Cost(route)) { route = bestRoute; changed = true; }
            }
        }
        // Relocate individual events as well; accept the best precedence-preserving improvement each round.
        for (int round = 0; round < 250; round++)
        {
            long best = Cost(route); List<Stop>? improved = null;
            for (int from = 0; from < route.Count; from++)
            {
                var moving = route[from]; var candidateBase = route.ToList(); candidateBase.RemoveAt(from);
                for (int to = 0; to <= candidateBase.Count; to++)
                {
                    if (to == from) continue;
                    var candidate = candidateBase.ToList(); candidate.Insert(to, moving);
                    if (!Valid(candidate)) continue;
                    long cost = Cost(candidate); if (cost < best) { best = cost; improved = candidate; }
                }
            }
            if (improved == null) break; route = improved;
        }
        return route;
    }
    static bool Valid(List<Stop> route)
    {
        var picked = new HashSet<int>(); var done = new HashSet<int>();
        foreach (var s in route) if (s.Pickup) { if (!picked.Add(s.PackageId)) return false; } else if (!picked.Contains(s.PackageId) || !done.Add(s.PackageId)) return false;
        return picked.Count == done.Count && route.Count == picked.Count * 2;
    }
    List<Stop> ExactSmall()
    {
        int all = (1 << packages.Count) - 1;
        var memo = new Dictionary<(int Picked, int Done, string At), long>();
        long Solve(int picked, int done, string at)
        {
            if (done == all) return 0;
            var key = (picked, done, at); if (memo.TryGetValue(key, out long cached)) return cached;
            long best = long.MaxValue;
            for (int i = 0; i < packages.Count; i++)
            {
                int bit = 1 << i; var p = packages[i];
                if ((picked & bit) == 0) best = Math.Min(best, Distance(at, p.Pickup) + Solve(picked | bit, done, p.Pickup));
                else if ((done & bit) == 0) best = Math.Min(best, Distance(at, p.Delivery) + Solve(picked, done | bit, p.Delivery));
            }
            memo[key] = best; return best;
        }
        var result = new List<Stop>(); int got = 0, delivered = 0; string here = start;
        while (delivered != all)
        {
            long best = long.MaxValue; Stop? choice = null;
            for (int i = 0; i < packages.Count; i++)
            {
                int bit = 1 << i; var p = packages[i];
                if ((got & bit) == 0) { long c = Distance(here, p.Pickup) + Solve(got | bit, delivered, p.Pickup); if (c < best) { best = c; choice = new Stop(p.Pickup, true, p.Id); } }
                else if ((delivered & bit) == 0) { long c = Distance(here, p.Delivery) + Solve(got, delivered | bit, p.Delivery); if (c < best) { best = c; choice = new Stop(p.Delivery, false, p.Id); } }
            }
            var next = choice!; result.Add(next); here = next.Location; int idx = packages.FindIndex(p => p.Id == next.PackageId); if (next.Pickup) got |= 1 << idx; else delivered |= 1 << idx;
        }
        return result;
    }
    List<Stop> Greedy(bool randomized = false)
    {
        var route = new List<Stop>(); var picked = new HashSet<int>(); var delivered = new HashSet<int>(); string at = start;
        while (delivered.Count < packages.Count)
        {
            var options = packages.Where(p => !picked.Contains(p.Id) || (picked.Contains(p.Id) && !delivered.Contains(p.Id)))
                .Select(p => picked.Contains(p.Id) ? new Stop(p.Delivery, false, p.Id) : new Stop(p.Pickup, true, p.Id))
                .OrderBy(x => distances[at][x.Location]).ThenBy(x => x.PackageId).ToList();
            var next = options[0];
            if (randomized)
            {
                long threshold = distances[at][options[0].Location] + 600;
                var near = options.Where(x => distances[at][x.Location] <= threshold).Take(5).ToList();
                next = near[random.Next(near.Count)];
            }
            route.Add(next); at = next.Location; if (next.Pickup) picked.Add(next.PackageId); else delivered.Add(next.PackageId);
        }
        return route;
    }
    List<Stop> RandomValidRoute()
    {
        var route = new List<Stop>(); var picked = new HashSet<int>(); var delivered = new HashSet<int>();
        string at = start;
        while (delivered.Count < packages.Count)
        {
            var options = packages.Where(p => !picked.Contains(p.Id) || !delivered.Contains(p.Id))
                .Select(p => picked.Contains(p.Id) ? new Stop(p.Delivery, false, p.Id) : new Stop(p.Pickup, true, p.Id)).ToList();
            // Bias choices toward nearby stops while retaining enough variation to explore different route orders.
            options = options.OrderBy(x => distances[at][x.Location] + random.Next(0, 4001)).ToList();
            var next = options[0]; route.Add(next); at = next.Location;
            if (next.Pickup) picked.Add(next.PackageId); else delivered.Add(next.PackageId);
        }
        return route;
    }
    long Cost(List<Stop> route) { long sum = 0; string at = start; foreach (var s in route) { sum += distances[at][s.Location]; at = s.Location; } return sum; }
    public long Distance(string a, string b) => distances[a][b];
    public List<string> Path(string a, string b) { var path = new List<string> { b }; while (b != a) { if (!previous[a].TryGetValue(b, out var parent)) throw new InvalidOperationException("Could not reconstruct the path."); b = parent; path.Add(b); } path.Reverse(); return path; }
}

static class RoutePrinter
{
    public static void Print(CityGraph city, List<Package> packages, string start, List<Stop> route, Planner planner)
    {
        Console.WriteLine($"Starting location: {start}\nPackages: {packages.Count} Locations: {city.Vertices.Count} Streets: {city.Streets} ({city.OneWays} one-way)");
        string at = start; int n = 0; long total = 0;
        foreach (var group in ConsecutiveGroups(route))
        {
            string next = group[0].Location; long meters = planner.Distance(at, next); total += meters;
            var deliveries = group.Where(x => !x.Pickup).Select(x => x.PackageId).OrderBy(x => x).ToList();
            var pickups = group.Where(x => x.Pickup).Select(x => x.PackageId).OrderBy(x => x).ToList();
            string actions = string.Join(" and ", deliveries.Select(x => $"deliver package {x}").Concat(pickups.Select(x => $"pick up package {x}")));
            if (at == next && n == 0) Console.WriteLine($"{++n}. At {next}: {actions}.");
            else { Console.WriteLine($"{++n}. Go from {at} to {next} ({meters} m): {actions}."); Console.WriteLine("Path: " + string.Join(" -> ", planner.Path(at, next))); }
            at = next;
        }
        Console.WriteLine("All packages have been picked up and delivered."); Console.WriteLine($"Total distance: {total / 1000.0:F2} km");
    }
    static IEnumerable<List<Stop>> ConsecutiveGroups(List<Stop> route)
    {
        for (int i = 0; i < route.Count;)
        {
            int j = i + 1; while (j < route.Count && route[j].Location == route[i].Location) j++;
            yield return route.GetRange(i, j - i); i = j;
        }
    }
}
