namespace Backend;

public static class PackageFile
{
    private sealed class PartialPackage
    {
        public string? Pickup { get; set; }
        public int? PickupLine { get; set; }
        public string? Delivery { get; set; }
        public int? DeliveryLine { get; set; }
    }

    public static List<Package> Load(string path, Graph<string> city)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Packages file not found: {path}", path);
        }

        var partials = new Dictionary<int, PartialPackage>();
        string[] lines = File.ReadAllLines(path);

        for (int i = 0; i < lines.Length; i++)
        {
            int lineNumber = i + 1;
            string raw = lines[i].Trim();

            if (string.IsNullOrWhiteSpace(raw) || raw.StartsWith('#'))
            {
                continue;
            }

            string[] parts = raw.Split(',');
            if (parts.Length != 3)
            {
                throw new FormatException($"Line {lineNumber}: expected 3 fields (location,action,package).");
            }

            string location = parts[0].Trim();
            string actionRaw = parts[1].Trim();
            string idRaw = parts[2].Trim();

            if (!city.ContainsVertex(location))
            {
                throw new InvalidOperationException($"Line {lineNumber}: location '{location}' does not exist in city map.");
            }

            if (!int.TryParse(idRaw, out int packageId) || packageId <= 0)
            {
                throw new FormatException($"Line {lineNumber}: invalid package id '{idRaw}'. Must be an integer > 0.");
            }

            if (!partials.TryGetValue(packageId, out var entry))
            {
                entry = new PartialPackage();
                partials[packageId] = entry;
            }

            if (actionRaw.Equals("Pickup", StringComparison.OrdinalIgnoreCase))
            {
                if (entry.Pickup is not null)
                {
                    throw new InvalidOperationException($"Line {lineNumber}: duplicate Pickup for package {packageId} (first at line {entry.PickupLine}).");
                }
                entry.Pickup = location;
                entry.PickupLine = lineNumber;
            }
            else if (actionRaw.Equals("Delivery", StringComparison.OrdinalIgnoreCase))
            {
                if (entry.Delivery is not null)
                {
                    throw new InvalidOperationException($"Line {lineNumber}: duplicate Delivery for package {packageId} (first at line {entry.DeliveryLine}).");
                }
                entry.Delivery = location;
                entry.DeliveryLine = lineNumber;
            }
            else
            {
                throw new FormatException($"Line {lineNumber}: invalid action '{actionRaw}'. Expected Pickup or Delivery.");
            }
        }

        var packages = new List<Package>(partials.Count);
        foreach (var (id, entry) in partials.OrderBy(kvp => kvp.Key))
        {
            if (entry.Pickup is null)
            {
                throw new InvalidOperationException($"Package {id} is missing its Pickup task.");
            }
            if (entry.Delivery is null)
            {
                throw new InvalidOperationException($"Package {id} is missing its Delivery task.");
            }

            packages.Add(new Package(id, entry.Pickup, entry.Delivery));
        }

        return packages;
    }
}