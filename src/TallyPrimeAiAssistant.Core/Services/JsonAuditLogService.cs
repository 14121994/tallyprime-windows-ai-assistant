using System.Text.Json;
using TallyPrimeAiAssistant.Core.Models;

namespace TallyPrimeAiAssistant.Core.Services;

public sealed class JsonAuditLogService : IAuditLogService
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false
    };

    private readonly string _path;

    public JsonAuditLogService(string path)
    {
        _path = path;
    }

    public async Task AppendAsync(AuditRecord record, CancellationToken cancellationToken = default)
    {
        var directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var line = JsonSerializer.Serialize(record, SerializerOptions);
        await File.AppendAllTextAsync(_path, line + Environment.NewLine, cancellationToken);
    }

    public async Task<IReadOnlyList<AuditRecord>> ReadRecentAsync(int count, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_path))
        {
            return Array.Empty<AuditRecord>();
        }

        var lines = await File.ReadAllLinesAsync(_path, cancellationToken);
        return lines
            .Reverse()
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Take(count)
            .Select(TryDeserialize)
            .Where(record => record is not null)
            .Cast<AuditRecord>()
            .ToList();
    }

    private static AuditRecord? TryDeserialize(string line)
    {
        try
        {
            return JsonSerializer.Deserialize<AuditRecord>(line, SerializerOptions);
        }
        catch
        {
            return null;
        }
    }
}
