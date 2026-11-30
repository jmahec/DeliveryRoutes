namespace Backend;

/// <summary>Dijkstra's algorithm over a directed, weighted graph.</summary>
public static class ShortestPaths
{
    /// <summary>
    /// Shortest distance from <paramref name="source"/> to every reachable vertex, plus the
    /// predecessor of each vertex on its shortest path.
    /// </summary>
    public static (Dictionary<T, double> Distance, Dictionary<T, T> Previous) Dijkstra<T>(Graph<T> graph, T source)
        where T : notnull
    {
        var distance = new Dictionary<T, double> { [source] = 0 };
        var previous = new Dictionary<T, T>();
        var queue = new PriorityQueue<T, double>();
        var done = new HashSet<T>();
        queue.Enqueue(source, 0);

        while (queue.TryDequeue(out T? current, out double currentDistance))
        {
            if (!done.Add(current))
                continue; // stale queue entry

            foreach (var edge in graph.Neighbors(current))
            {
                double candidate = currentDistance + edge.Weight;
                if (!distance.TryGetValue(edge.To, out double known) || candidate < known)
                {
                    distance[edge.To] = candidate;
                    previous[edge.To] = current;
                    queue.Enqueue(edge.To, candidate);
                }
            }
        }

        return (distance, previous);
    }

    /// <summary>Rebuilds the path source -> target from the predecessors returned by Dijkstra.</summary>
    public static List<T> BuildPath<T>(Dictionary<T, T> previous, T source, T target) where T : notnull
    {
        var path = new List<T> { target };
        T current = target;
        while (!EqualityComparer<T>.Default.Equals(current, source))
        {
            current = previous[current];
            path.Add(current);
        }
        path.Reverse();
        return path;
    }
}
