namespace Backend;

public sealed class Graph<T> where T : notnull
{
    private readonly Dictionary<T, List<Edge<T>>> _adjacency = new();
    private readonly bool _directed;

    public Graph(bool directed = true)
    {
        _directed = directed;
    }

    public int VertexCount => _adjacency.Count;

    public int EdgeCount => _adjacency.Values.Sum(list => list.Count);

    public IEnumerable<T> Vertices => _adjacency.Keys;

    public bool ContainsVertex(T vertex) => _adjacency.ContainsKey(vertex);

    public void AddVertex(T vertex)
    {
        if (!_adjacency.ContainsKey(vertex))
        {
            _adjacency[vertex] = new List<Edge<T>>();
        }
    }

    public void AddEdge(T from, T to, double weight)
    {
        AddVertex(from);
        AddVertex(to);
        _adjacency[from].Add(new Edge<T>(to, weight));

        if (!_directed)
        {
            _adjacency[to].Add(new Edge<T>(from, weight));
        }
    }

    public IReadOnlyList<Edge<T>> Neighbors(T vertex)
    {
        return _adjacency.TryGetValue(vertex, out var edges)
            ? edges
            : Array.Empty<Edge<T>>();
    }
}
