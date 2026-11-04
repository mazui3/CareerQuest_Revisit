using System;
using System.IO;
using System.Runtime.Serialization.Json;

namespace CareerQuest
{
    // Atomic primary replacement and a last-known-good backup. No scene objects are serialized.
    public sealed class FileSaveStorage : IGameSaveStorage
    {
        private readonly string _path;
        private readonly string _backup;
        private readonly string _temporary;
        private bool _validPrimary;
        public FileSaveStorage(string directory)
        {
            _path = Path.Combine(directory, "save.json");
            _backup = _path + ".bak";
            _temporary = _path + ".tmp";
        }
        public GameSaveData Load()
        {
            _validPrimary = false;
            Exception primaryError = null;
            if (File.Exists(_path))
            {
                try
                {
                    var data = Read(_path);
                    if (data.Version > GameSaveData.CurrentVersion) return data;
                    if (!data.IsValid()) throw new InvalidDataException("Invalid save contents.");
                    _validPrimary = true;
                    return data;
                }
                catch (Exception exception) when (exception is IOException || exception is InvalidDataException ||
                    exception is System.Runtime.Serialization.SerializationException)
                { primaryError = exception; }
            }
            if (File.Exists(_backup))
            {
                var data = Read(_backup);
                if (data.Version > GameSaveData.CurrentVersion || data.IsValid()) return data;
                throw new InvalidDataException("Invalid backup save contents.");
            }
            if (primaryError != null) throw primaryError;
            return null;
        }
        private static GameSaveData Read(string path)
        {
            using (var stream = File.OpenRead(path))
                return (GameSaveData)new DataContractJsonSerializer(typeof(GameSaveData)).ReadObject(stream)
                    ?? throw new InvalidDataException("Save contents are null.");
        }
        public void Save(GameSaveData data)
        {
            if (!data.IsValid()) throw new InvalidDataException("Refusing to write invalid save data.");
            Directory.CreateDirectory(Path.GetDirectoryName(_path));
            try
            {
                using (var stream = new FileStream(_temporary, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    new DataContractJsonSerializer(typeof(GameSaveData)).WriteObject(stream, data);
                    stream.Flush(true);
                }
                if (File.Exists(_path)) ReplacePrimary();
                else File.Move(_temporary, _path);
                _validPrimary = true;
            }
            finally { if (File.Exists(_temporary)) File.Delete(_temporary); }
        }

        private void ReplacePrimary()
        {
            for (int attempt = 0; ; attempt++)
            {
                try { File.Replace(_temporary, _path, _validPrimary ? _backup : null); return; }
                catch (IOException) when (attempt < 4 && File.Exists(_temporary) && File.Exists(_path))
                {
                    // A transient Windows file lock can briefly prevent replacement.
                    // Retry the atomic operation; never delete the valid primary as a fallback.
                    System.Threading.Thread.Sleep(20 * (attempt + 1));
                }
            }
        }
    }
}
