using System.Text.Json;
using Unstuck.Core.Mocks;
using Unstuck.Core.Models;

namespace Unstuck.Core.Storage;

/// <summary>
/// Persists diagnostic sessions locally as JSON with retention pruning.
/// </summary>
public sealed class JsonHistoryService : IHistoryService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _filePath;
    private readonly int _retentionDays;
    private readonly List<DiagnosticSession> _sessions = [];
    private readonly Lock _gate = new();

    public JsonHistoryService(string? storageDirectory = null, int retentionDays = 30)
    {
        var dir = storageDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Unstuck");
        Directory.CreateDirectory(dir);
        _filePath = Path.Combine(dir, "history.json");
        _retentionDays = Math.Max(1, retentionDays);

        LoadFromDisk();
    }

    public IReadOnlyList<DiagnosticSession> GetSessions()
    {
        lock (_gate)
        {
            PruneExpired();
            return _sessions.ToList();
        }
    }

    public void AddSession(DiagnosticSession session)
    {
        lock (_gate)
        {
            _sessions.Insert(0, session);
            PruneExpired();
            SaveToDisk();
        }
    }

    public void Clear()
    {
        lock (_gate)
        {
            _sessions.Clear();
            if (File.Exists(_filePath))
            {
                File.Delete(_filePath);
            }
        }
    }

    private void PruneExpired()
    {
        var cutoff = DateTimeOffset.Now.AddDays(-_retentionDays);
        _sessions.RemoveAll(s => s.StartedAt < cutoff);
    }

    private void LoadFromDisk()
    {
        try
        {
            if (!File.Exists(_filePath))
            {
                return;
            }

            var json = File.ReadAllText(_filePath);
            var loaded = JsonSerializer.Deserialize<List<DiagnosticSession>>(json, JsonOptions);
            if (loaded is not null)
            {
                _sessions.AddRange(loaded);
                PruneExpired();
            }
        }
        catch
        {
            // Ignore corrupted history file rather than crashing startup
        }
    }

    private void SaveToDisk()
    {
        try
        {
            var json = JsonSerializer.Serialize(_sessions, JsonOptions);
            File.WriteAllText(_filePath, json);
        }
        catch
        {
            // Best-effort local persistence
        }
    }
}
