using System.Globalization;

namespace Backend;

/// <summary>Loads and validates the city map file (one street per line).</summary>
public static class CityFile
{
    public static Graph<string> Load(string path)
    {
        if (!File.Exists(path))
            throw new DataFileException($"No se encontró el archivo del mapa: {path}");

        var graph = new Graph<string>(directed: true);
        var errors = new List<string>();
        var seenStreets = new Dictionary<(string, string), int>(); // unordered pair -> first line
        string[] lines = File.ReadAllLines(path);

        for (int i = 0; i < lines.Length; i++)
        {
            int lineNumber = i + 1;
            string line = lines[i].Trim();
            if (line.Length == 0 || line.StartsWith('#'))
                continue;

            string[] fields = line.Split(',').Select(f => f.Trim()).ToArray();
            if (fields.Length != 4 || fields.Any(f => f.Length == 0))
            {
                errors.Add($"{path}, línea {lineNumber}: se esperaban 4 campos (from,to,distancia,sentido) y se encontró \"{line}\".");
                continue;
            }

            string from = fields[0];
            string to = fields[1];

            bool distanceOk = double.TryParse(fields[2], NumberStyles.Float, CultureInfo.InvariantCulture, out double distance)
                              && distance > 0;
            if (!distanceOk)
            {
                errors.Add($"{path}, línea {lineNumber}: la distancia \"{fields[2]}\" no es un número positivo.");
                continue;
            }

            bool twoWay = fields[3].Equals("TwoWay", StringComparison.OrdinalIgnoreCase);
            bool oneWay = fields[3].Equals("OneWay", StringComparison.OrdinalIgnoreCase);
            if (!twoWay && !oneWay)
            {
                errors.Add($"{path}, línea {lineNumber}: el sentido \"{fields[3]}\" no es TwoWay ni OneWay.");
                continue;
            }

            var key = string.CompareOrdinal(from, to) <= 0 ? (from, to) : (to, from);
            if (seenStreets.TryGetValue(key, out int firstLine))
            {
                errors.Add($"{path}, línea {lineNumber}: la calle entre {from} y {to} ya aparece en la línea {firstLine}.");
                continue;
            }
            seenStreets[key] = lineNumber;

            graph.AddEdge(from, to, distance);
            if (twoWay)
                graph.AddEdge(to, from, distance);
        }

        if (errors.Count > 0)
            throw new DataFileException(errors);

        return graph;
    }
}
