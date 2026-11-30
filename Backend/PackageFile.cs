using System.Globalization;

namespace Backend;

/// <summary>Loads packages.txt, validates it and groups the tasks by package.</summary>
public static class PackageFile
{
    public static List<Package> Load(string path, Graph<string> city)
    {
        if (!File.Exists(path))
            throw new DataFileException($"No se encontró el archivo de paquetes: {path}");

        var errors = new List<string>();
        var pickups = new Dictionary<int, (string Location, int Line)>();
        var deliveries = new Dictionary<int, (string Location, int Line)>();
        string[] lines = File.ReadAllLines(path);

        for (int i = 0; i < lines.Length; i++)
        {
            int lineNumber = i + 1;
            string line = lines[i].Trim();
            if (line.Length == 0 || line.StartsWith('#'))
                continue;

            string[] fields = line.Split(',').Select(f => f.Trim()).ToArray();
            if (fields.Length != 3 || fields.Any(f => f.Length == 0))
            {
                errors.Add($"{path}, línea {lineNumber}: se esperaban 3 campos (ubicación,acción,paquete) y se encontró \"{line}\".");
                continue;
            }

            string location = fields[0];
            bool lineOk = true;

            if (!city.HasVertex(location))
            {
                errors.Add($"{path}, línea {lineNumber}: la ubicación \"{location}\" no existe en el mapa.");
                lineOk = false;
            }

            bool isPickup = fields[1].Equals("Pickup", StringComparison.OrdinalIgnoreCase);
            bool isDelivery = fields[1].Equals("Delivery", StringComparison.OrdinalIgnoreCase);
            if (!isPickup && !isDelivery)
            {
                errors.Add($"{path}, línea {lineNumber}: la acción \"{fields[1]}\" no es Pickup ni Delivery.");
                lineOk = false;
            }

            if (!int.TryParse(fields[2], NumberStyles.None, CultureInfo.InvariantCulture, out int id) || id <= 0)
            {
                errors.Add($"{path}, línea {lineNumber}: el número de paquete \"{fields[2]}\" no es un entero mayor que 0.");
                lineOk = false;
            }

            if (!lineOk)
                continue;

            var table = isPickup ? pickups : deliveries;
            string actionName = isPickup ? "recogida" : "entrega";
            if (table.TryGetValue(id, out var first))
            {
                errors.Add($"{path}, línea {lineNumber}: el paquete {id} ya tiene una {actionName} en la línea {first.Line}.");
                continue;
            }
            table[id] = (location, lineNumber);
        }

        foreach (int id in pickups.Keys.Union(deliveries.Keys).OrderBy(x => x))
        {
            if (!pickups.ContainsKey(id))
                errors.Add($"{path}: al paquete {id} le falta la recogida (Pickup).");
            if (!deliveries.ContainsKey(id))
                errors.Add($"{path}: al paquete {id} le falta la entrega (Delivery).");
        }

        if (errors.Count > 0)
            throw new DataFileException(errors);

        return pickups.Keys
            .OrderBy(id => id)
            .Select(id => new Package(id, pickups[id].Location, deliveries[id].Location))
            .ToList();
    }
}
