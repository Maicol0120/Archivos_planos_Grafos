using System.Globalization;

namespace Backend;

public static class CityFile
{
    public static Graph<string> Load(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"City file not found: {path}", path);
        }

        var graph = new Graph<string>(directed: true);
        var seenDirectedStreets = new HashSet<(string From, string To)>();
        var seenTwoWayPairs = new HashSet<(string A, string B)>();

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
            if (parts.Length != 4)
            {
                throw new FormatException($"Line {lineNumber}: expected 4 comma-separated fields, got {parts.Length}.");
            }

            string from = parts[0].Trim();
            string to = parts[1].Trim();
            string distanceRaw = parts[2].Trim();
            string directionRaw = parts[3].Trim();

            if (string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to))
            {
                throw new FormatException($"Line {lineNumber}: 'from' and 'to' locations cannot be empty.");
            }

            if (!double.TryParse(distanceRaw, NumberStyles.Float, CultureInfo.InvariantCulture, out double distance) || distance <= 0)
            {
                throw new FormatException($"Line {lineNumber}: distance '{distanceRaw}' must be a positive number.");
            }

            if (directionRaw.Equals("TwoWay", StringComparison.OrdinalIgnoreCase))
            {
                string minLoc = string.CompareOrdinal(from, to) <= 0 ? from : to;
                string maxLoc = string.CompareOrdinal(from, to) <= 0 ? to : from;

                if (!seenTwoWayPairs.Add((minLoc, maxLoc)) ||
                    !seenDirectedStreets.Add((from, to)) ||
                    !seenDirectedStreets.Add((to, from)))
                {
                    throw new InvalidOperationException($"Line {lineNumber}: duplicate street between '{from}' and '{to}'.");
                }

                graph.AddEdge(from, to, distance);
                graph.AddEdge(to, from, distance);
            }
            else if (directionRaw.Equals("OneWay", StringComparison.OrdinalIgnoreCase))
            {
                if (!seenDirectedStreets.Add((from, to)))
                {
                    throw new InvalidOperationException($"Line {lineNumber}: duplicate one-way street from '{from}' to '{to}'.");
                }

                graph.AddEdge(from, to, distance);
            }
            else
            {
                throw new FormatException($"Line {lineNumber}: invalid direction '{directionRaw}'. Expected TwoWay or OneWay.");
            }
        }

        return graph;
    }
}