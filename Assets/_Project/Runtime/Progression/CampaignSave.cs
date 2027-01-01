using System;
using System.IO;
using System.Text;

namespace SphereCorridor.Progression
{
    /// <summary>One local checkpoint per mode. Never truncate a working checkpoint during a write.</summary>
    public sealed class CampaignSave
    {
        private readonly string path;
        private string Backup => path + ".bak";
        public bool Exists => File.Exists(path) || File.Exists(Backup);
        public bool HasBackup => File.Exists(Backup);
        public bool Continuous { get; }

        public CampaignSave(string directory, bool continuous)
        {
            if (string.IsNullOrWhiteSpace(directory)) throw new ArgumentException("Cartella dei salvataggi mancante.");
            Continuous = continuous;
            path = Path.Combine(directory, continuous ? "continuous.json" : "campaign.json");
        }

        internal string Read(bool backup = false) => File.ReadAllText(backup ? Backup : path, Encoding.UTF8);

        internal void Write(string text, string expected, bool replace, bool recovering = false)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using var guard = new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            if (expected != null && (!File.Exists(path) || expected != Read()))
                throw new IOException("Salvataggio cambiato. Ricaricalo dal menu.");
            if (!replace && expected == null && Exists)
                throw new IOException("Esiste già una partita in questa modalità.");
            string temporary = path + ".tmp";
            try
            {
                using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(text);
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }
                if (File.Exists(path))
                    File.Replace(temporary, path, recovering ? null : Backup);
                else File.Move(temporary, path);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }
    }
}
