namespace Portfolio.Hours;

public sealed record ProjectRef(string Client, string Project, DateOnly LastUsed, int Uses)
{
    public string Label => $"{Client} / {Project}";
}

public static class Catalog
{
    private static readonly StringComparer IgnoreCase = StringComparer.Create(Formats.Polish, true);

    public static bool Same(string left, string right) => IgnoreCase.Equals(left.Trim(), right.Trim());

    public static IReadOnlyList<ProjectRef> Recent(Workbook workbook) =>
        workbook.StoredDays
            .SelectMany(day => day.Projects.Select(entry => (day.Date, entry)))
            .Where(item => !string.IsNullOrWhiteSpace(item.entry.Client) && !string.IsNullOrWhiteSpace(item.entry.Project))
            .GroupBy(item => (Client: item.entry.Client.Trim().ToUpper(Formats.Polish), Project: item.entry.Project.Trim().ToUpper(Formats.Polish)))
            .Select(group =>
            {
                var latest = group.MaxBy(item => item.Date);
                return new ProjectRef(latest.entry.Client.Trim(), latest.entry.Project.Trim(), latest.Date, group.Count());
            })
            .OrderByDescending(item => item.LastUsed)
            .ThenByDescending(item => item.Uses)
            .ToList();

    public static (string Client, string Project) Canonical(Workbook workbook, ProjectEntry current, string client, string project)
    {
        client = client.Trim();
        project = project.Trim();
        var others = workbook.StoredDays.SelectMany(day => day.Projects).Where(entry => !ReferenceEquals(entry, current)).ToList();
        var knownClient = MostCommon(others.Where(entry => Same(entry.Client, client)).Select(entry => entry.Client)) ?? client;
        var knownProject = MostCommon(others
            .Where(entry => Same(entry.Client, client) && Same(entry.Project, project))
            .Select(entry => entry.Project)) ?? project;
        return (knownClient, knownProject);
    }

    public static void Normalize(Workbook workbook)
    {
        var entries = workbook.StoredDays.SelectMany(day => day.Projects).ToList();
        foreach (var entry in entries)
        {
            entry.Client = entry.Client.Trim();
            entry.Project = entry.Project.Trim();
        }

        foreach (var client in entries.GroupBy(entry => entry.Client, IgnoreCase))
        {
            var clientName = MostCommon(client.Select(entry => entry.Client))!;
            foreach (var project in client.GroupBy(entry => entry.Project, IgnoreCase))
            {
                var projectName = MostCommon(project.Select(entry => entry.Project))!;
                foreach (var entry in project.ToList())
                {
                    entry.Client = clientName;
                    entry.Project = projectName;
                }
            }
        }
    }

    public static int Rename(Workbook workbook, string client, string project, string newClient, string newProject)
    {
        var entries = workbook.StoredDays
            .SelectMany(day => day.Projects)
            .Where(entry => Same(entry.Client, client) && Same(entry.Project, project))
            .ToList();
        foreach (var entry in entries)
        {
            entry.Client = newClient.Trim();
            entry.Project = newProject.Trim();
        }

        return entries.Count;
    }

    private static string? MostCommon(IEnumerable<string> names) =>
        names.Select(name => name.Trim())
            .GroupBy(name => name, StringComparer.Ordinal)
            .OrderByDescending(group => group.Count())
            .Select(group => group.Key)
            .FirstOrDefault();
}
