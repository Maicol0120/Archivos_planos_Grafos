namespace Backend;

public sealed class RoutePlanner
{
    private readonly Graph<string> _city;
    private readonly IReadOnlyList<Package> _packages;
    private readonly string _start;
    private readonly ShortestPaths _shortest;

    public RoutePlanner(Graph<string> city, IReadOnlyList<Package> packages, string start)
    {
        _city = city ?? throw new ArgumentNullException(nameof(city));
        _packages = packages ?? throw new ArgumentNullException(nameof(packages));
        _start = start ?? throw new ArgumentNullException(nameof(start));

        if (!_city.ContainsVertex(_start))
        {
            throw new InvalidOperationException($"Start location '{_start}' does not exist in city map.");
        }

        var relevantPoints = new HashSet<string> { _start };
        foreach (var pkg in _packages)
        {
            relevantPoints.Add(pkg.Pickup);
            relevantPoints.Add(pkg.Delivery);
        }

        _shortest = new ShortestPaths(_city, relevantPoints);
        ValidateReachability(relevantPoints);
    }

    private void ValidateReachability(HashSet<string> points)
    {
        foreach (string p in points)
        {
            if (!_shortest.IsReachable(_start, p))
            {
                throw new InvalidOperationException($"Location '{p}' is not reachable from start '{_start}'.");
            }
        }

        foreach (string from in points)
        {
            foreach (string to in points)
            {
                if (from != to && !_shortest.IsReachable(from, to))
                {
                    throw new InvalidOperationException($"Cannot travel from '{from}' to '{to}' respecting one-way streets.");
                }
            }
        }
    }

    public List<Stop> Plan()
    {
        if (_packages.Count == 0)
        {
            return new List<Stop>();
        }

        List<Stop>? bestRoute = null;
        double bestDistance = double.PositiveInfinity;

        const int restarts = 15;
        var masterRng = new Random(42);

        for (int r = 0; r < restarts; r++)
        {
            var order = _packages.ToList();
            Shuffle(order, new Random(masterRng.Next()));

            var route = BuildByCheapestInsertion(order);
            route = ImproveByLocalSearch(route);

            if (IsValid(route))
            {
                double dist = TotalDistance(route);
                if (dist < bestDistance)
                {
                    bestDistance = dist;
                    bestRoute = route;
                }
            }
        }

        return bestRoute ?? throw new InvalidOperationException("Failed to generate a valid route.");
    }

    private double Dist(string from, string to) => from == to ? 0.0 : _shortest.Distance(from, to);

    private double RouteCost(List<Stop> stops)
    {
        double total = 0.0;
        string prev = _start;
        for (int i = 0; i < stops.Count; i++)
        {
            string loc = stops[i].Location;
            if (prev != loc)
            {
                total += Dist(prev, loc);
                prev = loc;
            }
        }
        return total;
    }

    private List<Stop> BuildByCheapestInsertion(List<Package> orderedPackages)
    {
        var route = new List<Stop>(_packages.Count * 2);
        var buffer = new List<Stop>(_packages.Count * 2 + 2);

        foreach (var pkg in orderedPackages)
        {
            var pickupStop = new Stop(pkg.Pickup, StopKind.Pickup, pkg.Id);
            var deliveryStop = new Stop(pkg.Delivery, StopKind.Delivery, pkg.Id);

            int bestP = 0;
            int bestD = 1;
            double bestCost = double.PositiveInfinity;

            for (int p = 0; p <= route.Count; p++)
            {
                for (int d = p + 1; d <= route.Count + 1; d++)
                {
                    BuildCandidateWithPair(route, buffer, pickupStop, p, deliveryStop, d);
                    double cost = RouteCost(buffer);
                    if (cost < bestCost)
                    {
                        bestCost = cost;
                        bestP = p;
                        bestD = d;
                    }
                }
            }

            route.Insert(bestP, pickupStop);
            route.Insert(bestD, deliveryStop);
        }

        return route;
    }

    private List<Stop> ImproveByLocalSearch(List<Stop> initialRoute)
    {
        var current = new List<Stop>(initialRoute);
        double currentCost = RouteCost(current);
        var buffer = new List<Stop>(current.Count + 2);
        bool improved = true;

        while (improved)
        {
            improved = false;

            // 1. Relocate full package (pickup + delivery)
            foreach (var pkg in _packages)
            {
                int oldP = -1;
                int oldD = -1;
                for (int idx = 0; idx < current.Count; idx++)
                {
                    if (current[idx].PackageId == pkg.Id)
                    {
                        if (current[idx].Kind == StopKind.Pickup) oldP = idx;
                        else oldD = idx;
                    }
                }

                if (oldP < 0 || oldD < 0)
                {
                    continue;
                }

                Stop pickupStop = current[oldP];
                Stop deliveryStop = current[oldD];

                var withoutPkg = new List<Stop>(current.Count - 2);
                for (int idx = 0; idx < current.Count; idx++)
                {
                    if (idx != oldP && idx != oldD)
                    {
                        withoutPkg.Add(current[idx]);
                    }
                }

                int bestP = -1;
                int bestD = -1;
                double bestCost = currentCost - 1e-6;

                for (int p = 0; p <= withoutPkg.Count; p++)
                {
                    for (int d = p + 1; d <= withoutPkg.Count + 1; d++)
                    {
                        BuildCandidateWithPair(withoutPkg, buffer, pickupStop, p, deliveryStop, d);
                        double cost = RouteCost(buffer);
                        if (cost < bestCost)
                        {
                            bestCost = cost;
                            bestP = p;
                            bestD = d;
                        }
                    }
                }

                if (bestP >= 0 && bestD >= 0)
                {
                    BuildCandidateWithPair(withoutPkg, buffer, pickupStop, bestP, deliveryStop, bestD);
                    current = new List<Stop>(buffer);
                    currentCost = bestCost;
                    improved = true;
                }
            }

            // 2. Move a single stop within valid precedence range
            for (int i = 0; i < current.Count; i++)
            {
                Stop moving = current[i];
                int minIdx = 0;
                int maxIdx = current.Count - 1;

                if (moving.Kind == StopKind.Pickup)
                {
                    for (int k = 0; k < current.Count; k++)
                    {
                        if (current[k].PackageId == moving.PackageId && current[k].Kind == StopKind.Delivery)
                        {
                            maxIdx = k - 1;
                            break;
                        }
                    }
                }
                else
                {
                    for (int k = 0; k < current.Count; k++)
                    {
                        if (current[k].PackageId == moving.PackageId && current[k].Kind == StopKind.Pickup)
                        {
                            minIdx = k;
                            break;
                        }
                    }
                }

                var remaining = new List<Stop>(current.Count - 1);
                for (int idx = 0; idx < current.Count; idx++)
                {
                    if (idx != i)
                    {
                        remaining.Add(current[idx]);
                    }
                }

                int clampedMax = Math.Min(maxIdx, remaining.Count);
                int clampedMin = Math.Max(0, Math.Min(minIdx, clampedMax));

                int bestPos = -1;
                double bestCost = currentCost - 1e-6;

                for (int pos = clampedMin; pos <= clampedMax; pos++)
                {
                    buffer.Clear();
                    for (int idx = 0; idx < pos; idx++) buffer.Add(remaining[idx]);
                    buffer.Add(moving);
                    for (int idx = pos; idx < remaining.Count; idx++) buffer.Add(remaining[idx]);

                    double cost = RouteCost(buffer);
                    if (cost < bestCost)
                    {
                        bestCost = cost;
                        bestPos = pos;
                    }
                }

                if (bestPos >= 0)
                {
                    buffer.Clear();
                    for (int idx = 0; idx < bestPos; idx++) buffer.Add(remaining[idx]);
                    buffer.Add(moving);
                    for (int idx = bestPos; idx < remaining.Count; idx++) buffer.Add(remaining[idx]);

                    current = new List<Stop>(buffer);
                    currentCost = bestCost;
                    improved = true;
                }
            }
        }

        return current;
    }

    private static void BuildCandidateWithPair(
        List<Stop> baseList,
        List<Stop> targetBuffer,
        Stop pickup,
        int p,
        Stop delivery,
        int d)
    {
        targetBuffer.Clear();
        // p is in [0..baseList.Count], d is in [p+1..baseList.Count+1]
        for (int i = 0; i < p; i++)
        {
            targetBuffer.Add(baseList[i]);
        }
        targetBuffer.Add(pickup);

        for (int i = p; i < d - 1; i++)
        {
            targetBuffer.Add(baseList[i]);
        }
        targetBuffer.Add(delivery);

        for (int i = d - 1; i < baseList.Count; i++)
        {
            targetBuffer.Add(baseList[i]);
        }
    }

    public double TotalDistance(List<Stop> route)
    {
        if (route.Count == 0)
        {
            return 0.0;
        }

        double total = 0.0;
        string prevLocation = _start;

        foreach (var stop in route)
        {
            if (prevLocation != stop.Location)
            {
                total += _shortest.Distance(prevLocation, stop.Location);
                prevLocation = stop.Location;
            }
        }

        return total;
    }

    public bool IsValid(List<Stop> route)
    {
        var pickedUp = new HashSet<int>();
        var delivered = new HashSet<int>();

        foreach (var stop in route)
        {
            if (stop.Kind == StopKind.Pickup)
            {
                if (!pickedUp.Add(stop.PackageId))
                {
                    return false;
                }
            }
            else if (stop.Kind == StopKind.Delivery)
            {
                if (!pickedUp.Contains(stop.PackageId))
                {
                    return false;
                }
                if (!delivered.Add(stop.PackageId))
                {
                    return false;
                }
            }
        }

        return pickedUp.Count == _packages.Count &&
               delivered.Count == _packages.Count &&
               pickedUp.SetEquals(delivered);
    }

    public List<string> PathBetween(string from, string to) => _shortest.ReconstructPath(from, to);

    private static void Shuffle<T>(IList<T> list, Random rng)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}