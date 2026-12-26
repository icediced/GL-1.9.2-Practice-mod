using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using BepInEx;

namespace GrannyPractice
{
    internal static class Saves
    {
        internal const string Ext = ".scenario";
        const string Magic = "GRANNYPRACTICE2", OldMagic = "GRANNYPRACTICE1";
        internal const int MaxName = 40;

        internal static string Folder { get { return Path.Combine(Paths.ConfigPath, "GrannyPractice scenarios"); } }
        static string PathOf(string name) { return Path.Combine(Folder, name + Ext); }

        static List<string> list;
        internal static List<string> List
        {
            get
            {
                if (list != null) return list;
                list = new List<string>();
                if (Directory.Exists(Folder))
                    foreach (string f in Directory.GetFiles(Folder, "*" + Ext)) list.Add(Path.GetFileNameWithoutExtension(f));
                list.Sort(StringComparer.OrdinalIgnoreCase);
                return list;
            }
        }
        internal static void Refresh() { list = null; }

        internal static bool Allowed(char c) { return c >= ' ' && c != 127 && Array.IndexOf(Path.GetInvalidFileNameChars(), c) < 0; }

        internal static string FreeName(string wish)
        {
            string n = wish.Trim().TrimEnd('.', ' ');
            if (n.Length == 0) n = "Scenario";
            string b = n.Split('.')[0].Trim().ToUpperInvariant();
            if (b == "CON" || b == "PRN" || b == "AUX" || b == "NUL" || (b.Length == 4 && (b.StartsWith("COM") || b.StartsWith("LPT")) && char.IsDigit(b[3]))) n = "_" + n;
            string r = n;
            for (int i = 2; File.Exists(PathOf(r)); i++) r = n + " (" + i + ")";
            return r;
        }

        internal static void Write(string name, string settings, Action<BinaryWriter> body)
        {
            Directory.CreateDirectory(Folder);
            string path = PathOf(name), tmp = path + ".tmp";
            using (FileStream file = File.Create(tmp))
            using (GZipStream zip = new GZipStream(file, CompressionLevel.Fastest))
            using (BufferedStream buffer = new BufferedStream(zip, 1 << 16))
            using (BinaryWriter w = new BinaryWriter(buffer))
            {
                w.Write(Magic); w.Write(settings);
                body(w);
            }
            File.Move(tmp, path, true);
            Refresh();
        }

        internal static Scenario Open(string name)
        {
            MemoryStream m = new MemoryStream();
            using (FileStream file = File.OpenRead(PathOf(name)))
            using (GZipStream zip = new GZipStream(file, CompressionMode.Decompress)) zip.CopyTo(m);
            m.Position = 0;
            BinaryReader r = new BinaryReader(m);
            string magic = r.ReadString();
            if (magic != Magic && magic != OldMagic) throw new InvalidDataException("not a scenario of this mod version");
            return new Scenario { Name = name, Old = magic == OldMagic, Settings = r.ReadString(), Body = r };
        }

        internal static string Rename(string name, string wish)
        {
            if (wish.Trim() == name) return name;
            string n = string.Equals(wish.Trim(), name, StringComparison.OrdinalIgnoreCase) ? wish.Trim() : FreeName(wish);
            File.Move(PathOf(name), PathOf(n));
            Refresh();
            return n;
        }

        internal static void Delete(string name) { File.Delete(PathOf(name)); Refresh(); }
    }

    internal sealed class Scenario { public string Name, Settings; public bool Old; public BinaryReader Body; }
}
