namespace Backend;

/// <summary>Weighted graph stored as an adjacency list.</summary>
public class Graph<T> where T : notnull
{
    private readonly Dictionary<T, List<Edge<T>>> _adjacency = new();

    public bool Directed { get; }

    public Graph(bool directed)
    {
        Directed = directed;
    }

    public int VertexCount => _adjacency.Count;

    public int EdgeCount => _adjacency.Values.Sum(list => list.Count);

    public IEnumerable<T> Vertices => _adjacency.Keys;

    public bool HasVertex(T vertex) => _adjacency.ContainsKey(vertex);

    public void AddVertex(T vertex)
    {
        if (!_adjacency.ContainsKey(vertex))
            _adjacency[vertex] = new List<Edge<T>>();
    }

    public void AddEdge(T from, T to, double weight)
    {
        AddVertex(from);
        AddVertex(to);
        _adjacency[from].Add(new Edge<T>(to, weight));
        if (!Directed)
            _adjacency[to].Add(new Edge<T>(from, weight));
    }

    public IReadOnlyList<Edge<T>> Neighbors(T vertex) => _adjacency[vertex];

    public bool HasEdge(T from, T to) => _adjacency[from].Any(e => EqualityComparer<T>.Default.Equals(e.To, to));
}
