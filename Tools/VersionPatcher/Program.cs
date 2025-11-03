using System;
using System.IO;
using System.Runtime.InteropServices;

internal static class Program
{
    // Minimal tool: replace the StringFileInfo entries FileDescription, ProductName, InternalName
    // in the VERSIONINFO resource of a PE file.

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr BeginUpdateResource(string pFileName, bool bDeleteExistingResources);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool UpdateResource(IntPtr hUpdate, IntPtr lpType, IntPtr lpName, ushort wLanguage, byte[] lpData, uint cbData);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool EndUpdateResource(IntPtr hUpdate, bool fDiscard);

    private static IntPtr MAKEINTRESOURCE(ushort id) => (IntPtr)id;

    static int Main(string[] args)
    {
        if (args.Length < 2)
        {
            Console.WriteLine("Usage: VersionPatcher <path-to-exe> <display-name>");
            return 2;
        }

        var path = args[0];
        var name = args[1];

        if (!File.Exists(path))
        {
            Console.Error.WriteLine($"File not found: {path}");
            return 3;
        }

        try
        {
            var data = BuildVersionResource(name, name, name);
            var h = BeginUpdateResource(path, false);
            if (h == IntPtr.Zero)
            {
                Console.Error.WriteLine("BeginUpdateResource failed: " + Marshal.GetLastWin32Error());
                return 4;
            }

            // RT_VERSION = 16, name = 1, language = 0x0409 (US)
            var ok = UpdateResource(h, MAKEINTRESOURCE(16), MAKEINTRESOURCE(1), 0x0409, data, (uint)data.Length);
            if (!ok)
            {
                Console.Error.WriteLine("UpdateResource failed: " + Marshal.GetLastWin32Error());
                EndUpdateResource(h, true);
                return 5;
            }

            if (!EndUpdateResource(h, false))
            {
                Console.Error.WriteLine("EndUpdateResource failed: " + Marshal.GetLastWin32Error());
                return 6;
            }

            Console.WriteLine($"Patched version resource in: {path}");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.ToString());
            return 99;
        }
    }

    private static byte[] BuildVersionResource(string fileDescription, string productName, string internalName)
    {
        // Build a minimal VS_VERSIONINFO resource with StringFileInfo containing the desired strings.
        using var ms = new MemoryStream();
        using var bw = new BinaryWriter(ms, System.Text.Encoding.Unicode);

        // Helper local funcs
        void Align4() {
            while (ms.Position % 4 != 0) bw.Write((byte)0);
        }

        // Write header placeholders: we'll backfill sizes later
        long start = ms.Position;
        bw.Write((ushort)0); // wLength
        bw.Write((ushort)0); // wValueLength
        bw.Write((ushort)0); // wType

        // szKey = "VS_VERSION_INFO" + null
        var key = "VS_VERSION_INFO";
        bw.Write(key.ToCharArray());
        bw.Write((char)0);
        Align4();

        // VS_FIXEDFILEINFO (we'll write zeroed fixed info)
        var fixedInfoStart = ms.Position;
        // dwSignature, dwStrucVersion, dwFileVersionMS, dwFileVersionLS, dwProductVersionMS, dwProductVersionLS,
        // dwFileFlagsMask, dwFileFlags, dwFileOS, dwFileType, dwFileSubtype, dwFileDateMS, dwFileDateLS
        for (int i = 0; i < 13; i++) bw.Write((uint)0);
        Align4();

        // StringFileInfo
        long sfiStart = ms.Position;
        bw.Write((ushort)0); // wLength
        bw.Write((ushort)0); // wValueLength
        bw.Write((ushort)1); // wType = text
        var sfiKey = "StringFileInfo";
        bw.Write(sfiKey.ToCharArray()); bw.Write((char)0);
        Align4();

        // StringTable - use English (040904E4)
        long stStart = ms.Position;
        bw.Write((ushort)0); bw.Write((ushort)0); bw.Write((ushort)1);
        var stKey = "040904E4";
        bw.Write(stKey.ToCharArray()); bw.Write((char)0);
        Align4();

        // Now each String: FileDescription, ProductName, InternalName
        void WriteString(string k, string v)
        {
            long strStart = ms.Position;
            bw.Write((ushort)0); // wLength
            bw.Write((ushort)(v.Length + 1)); // wValueLength (in WCHARs)
            bw.Write((ushort)1); // wType
            bw.Write(k.ToCharArray()); bw.Write((char)0);
            Align4();
            // value (Unicode, null-terminated)
            bw.Write(v.ToCharArray()); bw.Write((char)0);
            Align4();
            // backfill wLength
            long cur = ms.Position;
            var len = (ushort)(cur - strStart);
            ms.Position = strStart; bw.Write(len);
            ms.Position = cur;
        }

        WriteString("FileDescription", fileDescription);
        WriteString("ProductName", productName);
        WriteString("InternalName", internalName);

        // Backfill StringTable length
        long afterStrings = ms.Position;
        var stLen = (ushort)(afterStrings - stStart);
        ms.Position = stStart; bw.Write(stLen); ms.Position = afterStrings;

        // Backfill StringFileInfo length
        long afterSFI = ms.Position;
        var sfiLen = (ushort)(afterSFI - sfiStart);
        ms.Position = sfiStart; bw.Write(sfiLen); ms.Position = afterSFI;

        // VarFileInfo (minimal)
        long vfiStart = ms.Position;
        bw.Write((ushort)0); bw.Write((ushort)0); bw.Write((ushort)1);
        var vfiKey = "VarFileInfo"; bw.Write(vfiKey.ToCharArray()); bw.Write((char)0); Align4();
        long varStart = ms.Position; bw.Write((ushort)0); bw.Write((ushort)0); bw.Write((ushort)0);
        var varKey = "Translation"; bw.Write(varKey.ToCharArray()); bw.Write((char)0); Align4();
        // write lang/codepage pair (0x0409, 0x04E4)
        bw.Write((ushort)0x0409); bw.Write((ushort)0x04E4);
        Align4();
    long afterVar = ms.Position; // not backfilling inner for simplicity
        var vfiLen = (ushort)(afterVar - vfiStart);
        ms.Position = vfiStart; bw.Write(vfiLen); ms.Position = afterVar;

        long end = ms.Position;
        // Backfill top-level lengths
        ms.Position = start + 0; bw.Write((ushort)end); // wLength total
        ms.Position = start + 2; bw.Write((ushort)0); // wValueLength (we didn't write fixed data)
        ms.Position = start + 4; bw.Write((ushort)0); // wType

        return ms.ToArray();
    }
}
