using System.Globalization;
using System.Text;

namespace Backend;

public static class RoutePrinter
{
    public static string Format(Graph<string> city, IReadOnlyList<Package> packages, string start, RoutePlanner planner, List<Stop> route)
    {
        var groupedStops = new List<(string Location, List<Stop> Actions)>();
        foreach (var stop in route)
        {
            if (groupedStops.Count > 0 && groupedStops[^1].Location == stop.Location)
            {
                groupedStops[^1].Actions.Add(stop);
            }
            else
            {
                groupedStops.Add((stop.Location, new List<Stop> { stop }));
            }
        }

        var sb = new StringBuilder();
        sb.AppendLine($"Posición inicial: {start}");
        sb.AppendLine($"Paquetes: {packages.Count} Ubicaciones: {city.VertexCount}");

        string currentLocation = start;
        double totalMeters = 0.0;
        int stopNumber = 1;

        foreach (var (location, actions) in groupedStops)
        {
            string actionSummary = FormatActions(actions);

            if (currentLocation == location)
            {
                sb.AppendLine($"{stopNumber}. En {location}: {actionSummary}.");
            }
            else
            {
                var path = planner.PathBetween(currentLocation, location);
                double legMeters = 0.0;
                for (int i = 0; i < path.Count - 1; i++)
                {
                    double edgeWeight = city.Neighbors(path[i]).First(e => e.To == path[i + 1]).Weight;
                    legMeters += edgeWeight;
                }

                totalMeters += legMeters;
                sb.AppendLine($"{stopNumber}. Ir de {currentLocation} a {location} ({legMeters.ToString("0.##", CultureInfo.InvariantCulture)} m): {actionSummary}.");
                sb.AppendLine($"Camino: {string.Join(" -> ", path)}");
                currentLocation = location;
            }

            stopNumber++;
        }

        sb.AppendLine("Todos los paquetes fueron recogidos y entregados.");
        double totalKm = totalMeters / 1000.0;
        sb.AppendLine($"Recorrido total: {totalKm.ToString("0.00", CultureInfo.InvariantCulture)} km");

        return sb.ToString();
    }

    private static string FormatActions(List<Stop> actions)
    {
        var deliveries = actions
            .Where(a => a.Kind == StopKind.Delivery)
            .Select(a => a.PackageId)
            .ToList();

        var pickups = actions
            .Where(a => a.Kind == StopKind.Pickup)
            .Select(a => a.PackageId)
            .ToList();

        var parts = new List<string>();
        if (deliveries.Count > 0)
        {
            parts.Add(deliveries.Count == 1
                ? $"entregar paquete {deliveries[0]}"
                : $"entregar paquetes {JoinWithAnd(deliveries)}");
        }

        if (pickups.Count > 0)
        {
            parts.Add(pickups.Count == 1
                ? $"recoger paquete {pickups[0]}"
                : $"recoger paquetes {JoinWithAnd(pickups)}");
        }

        return string.Join(" y ", parts);
    }

    private static string JoinWithAnd(List<int> ids)
    {
        if (ids.Count == 1) return ids[0].ToString();
        if (ids.Count == 2) return $"{ids[0]} y {ids[1]}";
        return $"{string.Join(", ", ids.Take(ids.Count - 1))} y {ids[^1]}";
    }
}
