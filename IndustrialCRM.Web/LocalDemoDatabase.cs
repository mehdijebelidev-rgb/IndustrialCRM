using Microsoft.Data.Sqlite;

namespace IndustrialCRM.Web;

internal sealed record LocalDemoDatabase(string PathName, string StateFile, bool IsNew)
{
    public string ConnectionString => new SqliteConnectionStringBuilder
    {
        DataSource = PathName,
        Mode = IsNew ? SqliteOpenMode.ReadWriteCreate : SqliteOpenMode.ReadWrite
    }.ToString();

    // Keep a handle for the life of this checkout's dev process. No thread owns the mutex.
    public static Mutex? TrackSession(IHostEnvironment environment, IConfiguration config)
    {
        if (!environment.IsDevelopment() || config.GetConnectionString("Crm") is not null)
            return null;

        var root = environment.ContentRootPath.Replace('\\', '_').Replace('/', '_').ToUpperInvariant();
        var session = new Mutex(false, $"IndustrialCRM.Demo.{root}", out var first);
        if (!first && config.GetValue<bool>("Seed:NewDemo"))
        {
            session.Dispose();
            throw new InvalidOperationException("Stop the running IndustrialCRM site before creating a new demo.");
        }
        return session;
    }

    public static LocalDemoDatabase? Resolve(IHostEnvironment environment, IConfiguration config)
    {
        var create = config.GetValue<bool>("Seed:NewDemo") && config.GetValue<bool>("Seed:Demo");
        if (!environment.IsDevelopment() || config.GetConnectionString("Crm") is not null)
        {
            if (create)
                throw new InvalidOperationException("Local demo creation requires Development without an explicit ConnectionStrings:Crm setting.");
            return null;
        }

        var root = environment.ContentRootPath;
        var state = Path.GetFullPath(Path.Combine(root, "..", "scripts", ".last-demo-db"));
        if (create)
        {
            var file = Path.Combine(root, $"industrialcrm-demo-{Guid.NewGuid():N}.db");
            return new LocalDemoDatabase(file, state, true);
        }

        if (!File.Exists(state))
            return null;

        // Existing markers can contain an absolute path with a scripts/../ segment.
        var saved = File.ReadAllText(state).Trim();
        const string prefix = "industrialcrm-demo-";
        var name = Path.GetFileName(saved);
        var path = Path.Combine(root, name);
        if (!name.StartsWith(prefix, StringComparison.Ordinal) || !name.EndsWith(".db", StringComparison.Ordinal) ||
            !Guid.TryParseExact(name[prefix.Length..^3], "N", out _) ||
            !Path.IsPathFullyQualified(saved) || !Path.GetFullPath(saved).Equals(path, StringComparison.OrdinalIgnoreCase) ||
            !File.Exists(path))
            throw new InvalidOperationException("The saved demo database is missing or invalid. Run scripts/seed-demo.bat or remove scripts/.last-demo-db to use industrialcrm.db.");

        return new LocalDemoDatabase(path, state, false);
    }

    public void RememberAfterSeed()
    {
        if (IsNew)
            File.WriteAllText(StateFile, PathName);
    }
}
