using Backend;

string cityPath;
string packagesPath;
string startLocation;

if (args.Length >= 3)
{
    cityPath = args[0];
    packagesPath = args[1];
    startLocation = args[2].Trim();
}
else
{
    Console.Write("Ruta del archivo de ciudad (city.txt): ");
    cityPath = Console.ReadLine()?.Trim() ?? string.Empty;

    Console.Write("Ruta del archivo de paquetes (packages.txt): ");
    packagesPath = Console.ReadLine()?.Trim() ?? string.Empty;

    Console.Write("Posición inicial: ");
    startLocation = Console.ReadLine()?.Trim() ?? string.Empty;
}

try
{
    Graph<string> city = CityFile.Load(cityPath);
    List<Package> packages = PackageFile.Load(packagesPath, city);

    var planner = new RoutePlanner(city, packages, startLocation);
    List<Stop> route = planner.Plan();

    if (!planner.IsValid(route))
    {
        Console.Error.WriteLine("Error: la ruta generada no es válida.");
        return 1;
    }

    string output = RoutePrinter.Format(city, packages, startLocation, planner, route);
    Console.Write(output);
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Error: {ex.Message}");
    return 1;
}