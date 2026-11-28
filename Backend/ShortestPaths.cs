namespace Backend;

public sealed class ShortestPaths
{
    private readonly Dictionary<string, Dictionary<string, double>> _distances = new();
    private readonly Dictionary<string, Dictionary<string, string?>> _previous = new();

    public ShortestPaths(Graph<string> graph, IEnumerable<string> sources)
    {
        foreach (string source in sources.Distinct())
        {
            if (!graph.ContainsVertex(source))
            {
                throw new ArgumentException($"Source vertex '{source}' does not exist in graph.", nameof(sources));
            }

            var (dist, prev) = RunDijkstra(graph, source);
            _distances[source] = dist;
            _previous[source] = prev;
        }
    }

    public double Distance(string from, string to)
    {
        if (!_distances.TryGetValue(from, out var distFrom) || !distFrom.TryGetValue(to, out double d))
        {
            return double.PositiveInfinity;
        }
        return d;
    }

    public bool IsReachable(string from, string to) => !double.IsInfinity(Distance(from, to));

    public List<string> ReconstructPath(string from, string to)
    {
        if (from == to)
        {
            return new List<string> { from };
        }

        if (!_previous.TryGetValue(from, out var prevMap) || !IsReachable(from, to))
        {
            throw new InvalidOperationException($"No path exists from '{from}' to '{to}'.");
        }

        var path = new List<string>();
        string? current = to;
        while (current is not null)
        {
            path.Add(current);
            if (current == from)
            {
                break;
            }
            current = prevMap.TryGetValue(current, out var p) ? p : null;
        }

        path.Reverse();
        return path;
    }

    private static (Dictionary<string, double> dist, Dictionary<string, string?> prev) RunDijkstra(Graph<string> graph, string source)
    {
        var dist = new Dictionary<string, double>();
        var prev = new Dictionary<string, string?>();
        var queue = new PriorityQueue<string, double>();

        foreach (var vertex in graph.Vertices)
        {
            dist[vertex] = double.PositiveInfinity;
            prev[vertex] = null;
        }

        dist[source] = 0.0;
        queue.Enqueue(source, 0.0);

        while (queue.Count > 0)
        {
            queue.TryDequeue(out string? current, out double currentDist);
            if (current is null || currentDist > dist[current])
            {
                continue;
            }

            foreach (var edge in graph.Neighbors(current))
            {
                double nextDist = currentDist + edge.Weight;
                if (nextDist < dist[edge.To])
                {
                    dist[edge.To] = nextDist;
                    prev[edge.To] = current;
                    queue.Enqueue(edge.To, nextDist);
                }
            }
        }

        return (dist, prev);
    }
}
