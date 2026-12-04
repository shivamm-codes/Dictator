using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace Voxline.Platform;

/// <summary>Stores the OpenAI key encrypted for the current Windows user with DPAPI.</summary>
public static class ApiKeyVault
{
    private static string KeyPath(string provider) => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Dictator", provider + "-key.bin");
    private static DpapiSecretStore Store(string provider) => new(KeyPath(provider));
    public static bool HasKey => HasKeyFor("openai");
    public static bool HasKeyFor(string provider) => Store(provider).HasSecret || (provider == "openai" && File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Voxline", "openai-key.bin")));
    public static void Save(string apiKey) => SaveFor("openai", apiKey);
    public static string? Load() => LoadFor("openai");
    public static void Delete() => DeleteFor("openai");
    public static void SaveFor(string provider, string key) => Store(provider).Save(key);
    public static string? LoadFor(string provider) { var store = Store(provider); if (store.HasSecret) return store.Load(); if (provider == "openai") { var old = new DpapiSecretStore(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Voxline", "openai-key.bin")); if (old.HasSecret) return old.Load(); } return null; }
    public static void DeleteFor(string provider)
    {
        Store(provider).Delete();
        if (provider == "openai") { var legacy = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Voxline", "openai-key.bin"); if (File.Exists(legacy)) File.Delete(legacy); }
    }
}

/// <summary>Windows-user-scoped encrypted storage, with an injectable path for isolated smoke checks.</summary>
public sealed class DpapiSecretStore(string filePath)
{
    private readonly string _filePath = Path.GetFullPath(filePath);
    public bool HasSecret => File.Exists(_filePath);

    public void Save(string secret)
    {
        if (string.IsNullOrWhiteSpace(secret)) throw new ArgumentException("Secret is empty.", nameof(secret));
        var clearBytes = Encoding.UTF8.GetBytes(secret.Trim());
        byte[]? encrypted = null;
        try
        {
            encrypted = Protect(clearBytes);
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
            File.WriteAllBytes(_filePath, encrypted);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(clearBytes);
            if (encrypted is not null) CryptographicOperations.ZeroMemory(encrypted);
        }
    }

    public string? Load()
    {
        if (!File.Exists(_filePath)) return null;
        var encrypted = File.ReadAllBytes(_filePath);
        var clear = Unprotect(encrypted);
        try { return Encoding.UTF8.GetString(clear); }
        finally
        {
            CryptographicOperations.ZeroMemory(clear);
            CryptographicOperations.ZeroMemory(encrypted);
        }
    }

    public void Delete()
    {
        if (File.Exists(_filePath)) File.Delete(_filePath);
    }

    private static byte[] Protect(byte[] data) => Transform(data, protect: true);
    private static byte[] Unprotect(byte[] data) => Transform(data, protect: false);

    private static byte[] Transform(byte[] data, bool protect)
    {
        var input = new DataBlob { Size = data.Length, Data = Marshal.AllocHGlobal(data.Length) };
        Marshal.Copy(data, 0, input.Data, data.Length);
        DataBlob output = default;
        try
        {
            var ok = protect
                ? CryptProtectData(ref input, "Voxline API key", IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 0, out output)
                : CryptUnprotectData(ref input, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 0, out output);
            if (!ok) throw new Win32Exception(Marshal.GetLastWin32Error(), "Windows could not protect the API key.");
            var result = new byte[output.Size];
            Marshal.Copy(output.Data, result, 0, output.Size);
            return result;
        }
        finally
        {
            if (input.Data != IntPtr.Zero)
            {
                ZeroMemory(input.Data, input.Size);
                Marshal.FreeHGlobal(input.Data);
            }
            if (output.Data != IntPtr.Zero)
            {
                ZeroMemory(output.Data, output.Size);
                LocalFree(output.Data);
            }
        }
    }

    private static void ZeroMemory(IntPtr address, int size)
    {
        for (var i = 0; i < size; i++) Marshal.WriteByte(address, i, 0);
    }

    [StructLayout(LayoutKind.Sequential)] private struct DataBlob { public int Size; public IntPtr Data; }
    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)] private static extern bool CryptProtectData(ref DataBlob input, string description, IntPtr entropy, IntPtr reserved, IntPtr prompt, uint flags, out DataBlob output);
    [DllImport("crypt32.dll", SetLastError = true)] private static extern bool CryptUnprotectData(ref DataBlob input, IntPtr description, IntPtr entropy, IntPtr reserved, IntPtr prompt, uint flags, out DataBlob output);
    [DllImport("kernel32.dll")] private static extern IntPtr LocalFree(IntPtr memory);
}
