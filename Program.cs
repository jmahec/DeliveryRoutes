using System.Text;
using Backend;

Console.OutputEncoding = Encoding.UTF8;

string cityPath, packagesPath, start;

if (args.Length == 3)
{
    (cityPath, packagesPath, start) = (args[0], args[1], args[2]);
}
else if (args.Length == 0)
{
    Console.Write("Ruta del archivo del mapa (city.txt): ");
    cityPath = Console.ReadLine()?.Trim() ?? "";
    Console.Write("Ruta del archivo de paquetes (packages.txt): ");
    packagesPath = Console.ReadLine()?.Trim() ?? "";
    Console.Write("Posición inicial: ");
    start = Console.ReadLine()?.Trim() ?? "";
}
else
{
    Console.WriteLine("Uso: dotnet run -- <city.txt> <packages.txt> <posición inicial>");
    return 1;
}

try
{
    var city = CityFile.Load(cityPath);
    var packages = PackageFile.Load(packagesPath, city);
    var planner = new RoutePlanner(city, packages, start);
    var route = planner.Plan();
    Console.Write(RoutePrinter.Build(city, packages, start, route, planner));
    return 0;
}
catch (DataFileException ex)
{
    Console.WriteLine("Se encontraron errores en los datos:");
    foreach (var error in ex.Errors)
        Console.WriteLine("  - " + error);
    return 1;
}
