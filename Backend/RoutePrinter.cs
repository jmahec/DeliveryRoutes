using System.Text;
using System.Globalization;

namespace Backend;

/// <summary>Builds the step-by-step output described in section 5 of the workshop.</summary>
public static class RoutePrinter
{
    public static string Build(Graph<string> city, IReadOnlyList<Package> packages, string start,
                               List<Stop> route, RoutePlanner planner)
    {
        if (!planner.IsValid(route))
            throw new InvalidOperationException("La ruta calculada no es válida.");

        var text = new StringBuilder();
        int oneWay = CountOneWayStreets(city);
        int streets = (city.EdgeCount - oneWay) / 2 + oneWay;

        text.AppendLine($"Posición inicial: {start}");
        text.AppendLine($"Paquetes: {packages.Count} Ubicaciones: {city.VertexCount} Calles: {streets} ({oneWay} de un solo sentido)");
        text.AppendLine();

        double total = 0;
        string current = start;
        int number = 1;

        foreach (var group in GroupByLocation(route))
        {
            string location = group[0].Location;
            string tasks = DescribeTasks(group);

            if (location == current)
            {
                text.AppendLine($"{number}. En {location}: {tasks}.");
            }
            else
            {
                double meters = planner.DistanceBetween(current, location);
                total += meters;
                text.AppendLine($"{number}. Ir de {current} a {location} ({meters:0} m): {tasks}.");
                text.AppendLine("   Camino: " + string.Join(" -> ", planner.PathBetween(current, location)));
            }

            current = location;
            number++;
        }

        // Safety net: the printed total must match the sum of the legs.
        if (Math.Abs(total - planner.TotalDistance(route)) > 1e-6)
            throw new InvalidOperationException("El total no coincide con la suma de los tramos.");

        text.AppendLine();
        text.AppendLine("Todos los paquetes fueron recogidos y entregados.");
        text.AppendLine(string.Format(CultureInfo.InvariantCulture, "Recorrido total: {0:0.00} km", total / 1000.0));
        return text.ToString();
    }

    /// <summary>Consecutive stops at the same point become one stop.</summary>
    private static List<List<Stop>> GroupByLocation(List<Stop> route)
    {
        var groups = new List<List<Stop>>();
        foreach (var stop in route)
        {
            if (groups.Count > 0 && groups[^1][0].Location == stop.Location)
                groups[^1].Add(stop);
            else
                groups.Add(new List<Stop> { stop });
        }
        return groups;
    }

    /// <summary>Deliveries first, then pickups (a delivery stays after its own pickup if both are here).</summary>
    private static string DescribeTasks(List<Stop> group)
    {
        var pickedHere = group.Where(s => s.Kind == StopKind.Pickup).Select(s => s.PackageId).ToHashSet();
        var early = group.Where(s => s.Kind == StopKind.Delivery && !pickedHere.Contains(s.PackageId)).ToList();
        var pickups = group.Where(s => s.Kind == StopKind.Pickup).ToList();
        var late = group.Where(s => s.Kind == StopKind.Delivery && pickedHere.Contains(s.PackageId)).ToList();

        var parts = new List<string>();
        AddPart(parts, "entregar", early);
        AddPart(parts, "recoger", pickups);
        AddPart(parts, "entregar", late);
        return string.Join(" y ", parts);
    }

    private static void AddPart(List<string> parts, string verb, List<Stop> stops)
    {
        if (stops.Count == 0)
            return;

        var ids = stops.Select(s => s.PackageId.ToString()).ToList();
        string list = ids.Count == 1
            ? ids[0]
            : string.Join(", ", ids.Take(ids.Count - 1)) + " y " + ids[^1];
        parts.Add($"{verb} {(ids.Count == 1 ? "paquete" : "paquetes")} {list}");
    }

    private static int CountOneWayStreets(Graph<string> city)
    {
        int oneWay = 0;
        foreach (var from in city.Vertices)
            foreach (var edge in city.Neighbors(from))
                if (!city.HasEdge(edge.To, from))
                    oneWay++;
        return oneWay;
    }
}
