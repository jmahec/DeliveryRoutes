namespace Backend;

/// <summary>
/// Plans the order of pickups and deliveries. Shortest distances come from Dijkstra (exact);
/// the order of the stops is found with a heuristic: insertion + relocation + random restarts.
/// </summary>
public class RoutePlanner
{
    private const int Restarts = 400;
    private const int Seed = 42;
    private const double Epsilon = 1e-9;

    private readonly Graph<string> _city;
    private readonly IReadOnlyList<Package> _packages;
    private readonly string _start;

    // Dijkstra results from every location that matters (start + pickup/delivery points).
    private readonly Dictionary<string, (Dictionary<string, double> Distance, Dictionary<string, string> Previous)> _paths = new();

    // Distance table between the points that matter: node 0 is the start position.
    private readonly Dictionary<string, int> _nodeIndex = new();
    private readonly double[,] _dist;
    private readonly int[] _pickupNode;
    private readonly int[] _deliveryNode;

    public RoutePlanner(Graph<string> city, IReadOnlyList<Package> packages, string start)
    {
        _city = city;
        _packages = packages;
        _start = start;

        if (!city.HasVertex(start))
            throw new DataFileException($"La posición inicial \"{start}\" no existe en el mapa.");

        // Points that matter: start first, then every pickup and delivery location.
        var points = new List<string> { start };
        foreach (var p in packages)
        {
            if (!points.Contains(p.Pickup)) points.Add(p.Pickup);
            if (!points.Contains(p.Delivery)) points.Add(p.Delivery);
        }
        for (int i = 0; i < points.Count; i++)
            _nodeIndex[points[i]] = i;

        // Step 1: Dijkstra once from each point; keep distances and predecessors.
        foreach (var point in points)
            _paths[point] = ShortestPaths.Dijkstra(city, point);

        ValidateReachability(points);

        _dist = new double[points.Count, points.Count];
        for (int a = 0; a < points.Count; a++)
            for (int b = 0; b < points.Count; b++)
                _dist[a, b] = _paths[points[a]].Distance[points[b]];

        _pickupNode = packages.Select(p => _nodeIndex[p.Pickup]).ToArray();
        _deliveryNode = packages.Select(p => _nodeIndex[p.Delivery]).ToArray();
    }

    private void ValidateReachability(List<string> points)
    {
        var errors = new List<string>();
        foreach (var from in points)
        {
            foreach (var to in points)
            {
                if (!_paths[from].Distance.ContainsKey(to))
                {
                    string why = from == _start
                        ? $"el punto {to} no es alcanzable desde la posición inicial {from}."
                        : $"desde el punto {from} no se puede llegar al punto {to}.";
                    errors.Add("Alcanzabilidad: " + why);
                }
            }
        }

        if (errors.Count > 10)
        {
            int extra = errors.Count - 10;
            errors = errors.Take(10).ToList();
            errors.Add($"... y {extra} problemas de alcanzabilidad más.");
        }
        if (errors.Count > 0)
            throw new DataFileException(errors);
    }

    /// <summary>The best route the heuristic finds.</summary>
    public List<Stop> Plan()
    {
        var random = new Random(Seed);
        List<int>? best = null;
        double bestCost = double.MaxValue;

        for (int attempt = 0; attempt < Restarts; attempt++)
        {
            // Step 2: build a route inserting the packages in a random order.
            var order = Enumerable.Range(0, _packages.Count).OrderBy(_ => random.Next()).ToList();
            var route = new List<int>();
            foreach (int p in order)
            {
                var (i, j, _) = BestInsertion(route, p);
                Insert(route, p, i, j);
            }

            // Step 3: improve it until no change shortens it.
            LocalSearch(route, random);

            double cost = Cost(route);
            if (cost < bestCost - Epsilon)
            {
                bestCost = cost;
                best = route;
            }
        }

        return best!.Select(ToStop).ToList();
    }

    public double TotalDistance(List<Stop> route)
    {
        double total = 0;
        string current = _start;
        foreach (var stop in route)
        {
            total += DistanceBetween(current, stop.Location);
            current = stop.Location;
        }
        return total;
    }

    /// <summary>Each package picked up exactly once and delivered exactly once, after its pickup.</summary>
    public bool IsValid(List<Stop> route)
    {
        if (route.Count != _packages.Count * 2)
            return false;

        var picked = new HashSet<int>();
        var delivered = new HashSet<int>();
        var byId = _packages.ToDictionary(p => p.Id);

        foreach (var stop in route)
        {
            if (!byId.TryGetValue(stop.PackageId, out var package))
                return false;

            if (stop.Kind == StopKind.Pickup)
            {
                if (stop.Location != package.Pickup || !picked.Add(stop.PackageId))
                    return false;
            }
            else
            {
                if (stop.Location != package.Delivery || !picked.Contains(stop.PackageId) || !delivered.Add(stop.PackageId))
                    return false;
            }
        }

        return picked.Count == _packages.Count && delivered.Count == _packages.Count;
    }

    /// <summary>Streets followed from <paramref name="from"/> to <paramref name="to"/> (both included).</summary>
    public List<string> PathBetween(string from, string to)
    {
        if (!_paths.TryGetValue(from, out var result))
        {
            result = ShortestPaths.Dijkstra(_city, from);
            _paths[from] = result;
        }
        return ShortestPaths.BuildPath(result.Previous, from, to);
    }

    public double DistanceBetween(string from, string to)
    {
        if (!_paths.ContainsKey(from))
            _paths[from] = ShortestPaths.Dijkstra(_city, from);
        return _paths[from].Distance[to];
    }

    // ---- Route representation: a list of codes. Package p (index in _packages):
    // ---- code 2*p is its pickup, code 2*p+1 is its delivery.

    private Stop ToStop(int code)
    {
        var package = _packages[code >> 1];
        return (code & 1) == 0
            ? new Stop(package.Pickup, StopKind.Pickup, package.Id)
            : new Stop(package.Delivery, StopKind.Delivery, package.Id);
    }

    private int Node(int code) => (code & 1) == 0 ? _pickupNode[code >> 1] : _deliveryNode[code >> 1];

    private double Cost(List<int> route)
    {
        double total = 0;
        int current = 0; // start position
        foreach (int code in route)
        {
            int node = Node(code);
            total += _dist[current, node];
            current = node;
        }
        return total;
    }

    /// <summary>Extra distance of putting node x between route positions pos-1 and pos.</summary>
    private double InsertDelta(List<int> route, int pos, int x)
    {
        int prev = pos == 0 ? 0 : Node(route[pos - 1]);
        double delta = _dist[prev, x];
        if (pos < route.Count)
        {
            int next = Node(route[pos]);
            delta += _dist[x, next] - _dist[prev, next];
        }
        return delta;
    }

    /// <summary>
    /// Best place for the pickup (before original position i) and the delivery (before original
    /// position j, j >= i) of package p, and how much they lengthen the route.
    /// </summary>
    private (int I, int J, double Delta) BestInsertion(List<int> route, int p)
    {
        int pickup = _pickupNode[p];
        int delivery = _deliveryNode[p];
        int n = route.Count;
        double bestDelta = double.MaxValue;
        int bestI = 0, bestJ = 0;

        for (int i = 0; i <= n; i++)
        {
            double pickupDelta = InsertDelta(route, i, pickup);
            for (int j = i; j <= n; j++)
            {
                double delta;
                if (j == i)
                {
                    // Pickup and delivery are consecutive: pickup -> delivery -> next.
                    int prev = i == 0 ? 0 : Node(route[i - 1]);
                    delta = _dist[prev, pickup] + _dist[pickup, delivery];
                    if (i < n)
                    {
                        int next = Node(route[i]);
                        delta += _dist[delivery, next] - _dist[prev, next];
                    }
                }
                else
                {
                    delta = pickupDelta + InsertDelta(route, j, delivery);
                }

                if (delta < bestDelta - Epsilon)
                {
                    bestDelta = delta;
                    bestI = i;
                    bestJ = j;
                }
            }
        }

        return (bestI, bestJ, bestDelta);
    }

    private static void Insert(List<int> route, int p, int i, int j)
    {
        route.Insert(j, 2 * p + 1); // delivery first so that index i is still valid
        route.Insert(i, 2 * p);
    }

    private void LocalSearch(List<int> route, Random random)
    {
        bool improved = true;
        while (improved)
        {
            improved = RelocatePackages(route, random);
            improved |= MoveStops(route);
        }
    }

    /// <summary>Takes a package out (pickup and delivery) and puts it back in its best place.</summary>
    private bool RelocatePackages(List<int> route, Random random)
    {
        bool improvedAny = false;
        bool improved = true;
        while (improved)
        {
            improved = false;
            foreach (int p in Enumerable.Range(0, _packages.Count).OrderBy(_ => random.Next()))
            {
                double oldCost = Cost(route);
                var backup = new List<int>(route);
                route.Remove(2 * p);
                route.Remove(2 * p + 1);
                double without = Cost(route);

                var (i, j, delta) = BestInsertion(route, p);
                if (without + delta < oldCost - Epsilon)
                {
                    Insert(route, p, i, j);
                    improved = true;
                    improvedAny = true;
                }
                else
                {
                    route.Clear();
                    route.AddRange(backup);
                }
            }
        }
        return improvedAny;
    }

    /// <summary>Takes out a single stop and tries it elsewhere, keeping "pickup before delivery".</summary>
    private bool MoveStops(List<int> route)
    {
        bool improvedAny = false;
        bool improved = true;
        while (improved)
        {
            improved = false;
            for (int k = 0; k < route.Count; k++)
            {
                int code = route[k];
                double oldCost = Cost(route);
                var reduced = new List<int>(route);
                reduced.RemoveAt(k);
                double without = Cost(reduced);

                // Allowed positions depend on where the partner stop is.
                int partner = reduced.IndexOf(code ^ 1);
                int lowest = (code & 1) == 0 ? 0 : partner + 1;
                int highest = (code & 1) == 0 ? partner : reduced.Count;

                int node = Node(code);
                double bestDelta = double.MaxValue;
                int bestPos = -1;
                for (int pos = lowest; pos <= highest; pos++)
                {
                    double delta = InsertDelta(reduced, pos, node);
                    if (delta < bestDelta - Epsilon)
                    {
                        bestDelta = delta;
                        bestPos = pos;
                    }
                }

                if (bestPos >= 0 && without + bestDelta < oldCost - Epsilon)
                {
                    reduced.Insert(bestPos, code);
                    route.Clear();
                    route.AddRange(reduced);
                    improved = true;
                    improvedAny = true;
                }
            }
        }
        return improvedAny;
    }
}
