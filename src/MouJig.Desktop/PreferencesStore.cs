using System.Security;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MouJig.Desktop;

internal enum SettingsFileState
{
    Missing,
    Valid,
    Invalid,
    Unsupported,
    Unreadable
}

internal sealed record LoadedPreferences(Preferences Value, SettingsFileState State, string? Revision, string? Message);

internal sealed class PreferencesStore(string path)
{
    private const int SchemaVersion = 1;
    private const int MaximumBytes = 64 * 1024;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        NumberHandling = JsonNumberHandling.Strict,
        PropertyNameCaseInsensitive = false,
        RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) }
    };

    public LoadedPreferences Load()
    {
        byte[] bytes;
        try
        {
            using FileStream stream = new(FilePath, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            if (stream.Length > MaximumBytes)
            {
                return new(Preferences.Default, SettingsFileState.Unreadable, null,
                    "The settings file is too large. MouJig is using defaults and will preserve the file.");
            }

            bytes = new byte[checked((int)stream.Length)];
            stream.ReadExactly(bytes);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return new(Preferences.Default, SettingsFileState.Missing, null, null);
        }
        catch (Exception ex) when (IsFileError(ex))
        {
            return new(Preferences.Default, SettingsFileState.Unreadable, null,
                "MouJig could not read settings. Check access to the settings file and reopen MouJig.");
        }

        string revision = GetRevision(bytes);
        try
        {
            using JsonDocument document = JsonDocument.Parse(bytes, new JsonDocumentOptions { AllowDuplicateProperties = false });
            JsonElement root = document.RootElement;
            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("schemaVersion", out JsonElement version))
            {
                if (version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out int schema) || schema != SchemaVersion)
                {
                    return new(Preferences.Default, SettingsFileState.Unsupported, revision,
                        "This settings version is unsupported. Use a compatible MouJig version. The original file is preserved.");
                }

                if (root.Deserialize<SettingsDocument>(Json)?.Preferences is { IsValid: true } preferences)
                {
                    return new(preferences, SettingsFileState.Valid, revision, null);
                }
            }
        }
        catch (JsonException)
        {
            // Recovery requires an explicit Restore defaults action and preserves the original bytes.
        }

        return new(Preferences.Default, SettingsFileState.Invalid, revision,
            "The settings file is invalid. MouJig is using defaults. Choose Restore defaults in Settings to recover and keep a copy of the original.");
    }

    public PendingWrite Prepare(LoadedPreferences expected, Preferences value, bool recover = false)
    {
        if (!value.IsValid)
        {
            throw new InvalidOperationException("Choose valid MouJig settings before saving.");
        }

        if (expected.State is SettingsFileState.Unsupported or SettingsFileState.Unreadable ||
            expected.State == SettingsFileState.Invalid && !recover)
        {
            throw new InvalidOperationException(expected.Message);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        FileStream writeLock;
        try
        {
            writeLock = new FileStream(FilePath + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException ex)
        {
            throw new IOException("MouJig could not obtain the settings write lock. Try again.", ex);
        }

        PendingWrite pending = new(this, writeLock, expected, value);
        try
        {
            EnsureCurrent(expected);
            pending.Stage(JsonSerializer.SerializeToUtf8Bytes(new SettingsDocument(SchemaVersion, value), Json));
            return pending;
        }
        catch
        {
            pending.Dispose();
            throw;
        }
    }

    private void EnsureCurrent(LoadedPreferences expected)
    {
        LoadedPreferences actual = Load();
        if (actual.State != expected.State || actual.Revision != expected.Revision)
        {
            throw new InvalidOperationException(
                "The settings file changed outside this session. Reopen MouJig to load the latest settings before saving.");
        }
    }

    private static string GetRevision(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));

    private static bool IsFileError(Exception exception) =>
        exception is IOException or UnauthorizedAccessException or SecurityException;

    private sealed record SettingsDocument(int SchemaVersion, Preferences Preferences);

    internal sealed class PendingWrite(
        PreferencesStore store, FileStream writeLock, LoadedPreferences expected, Preferences value) : IDisposable
    {
        private readonly string _temporary = store.GetSiblingPath($".{Guid.NewGuid():N}.tmp");
        private string? _revision;

        internal void Stage(byte[] bytes)
        {
            using FileStream stream = new(_temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            stream.Write(bytes);
            stream.Flush(flushToDisk: true);
            _revision = GetRevision(bytes);
        }

        public LoadedPreferences Commit()
        {
            store.EnsureCurrent(expected);
            string? backup = expected.State == SettingsFileState.Invalid
                ? store.GetSiblingPath($".recovery-{Guid.NewGuid():N}.json")
                : null;
            if (expected.State == SettingsFileState.Missing)
            {
                File.Move(_temporary, store.FilePath);
            }
            else
            {
                File.Replace(_temporary, store.FilePath, backup);
            }

            return new(value, SettingsFileState.Valid, _revision,
                backup is null ? null : $"The original file was preserved as {Path.GetFileName(backup)}.");
        }

        public void Dispose()
        {
            try
            {
                File.Delete(_temporary);
            }
            catch (Exception ex) when (IsFileError(ex))
            {
                // An orphaned staging file is ignored on load.
            }
            finally
            {
                writeLock.Dispose();
            }
        }
    }

    private string FilePath { get; } = path;
    private string GetSiblingPath(string suffix) => Path.ChangeExtension(FilePath, null) + suffix;
}
