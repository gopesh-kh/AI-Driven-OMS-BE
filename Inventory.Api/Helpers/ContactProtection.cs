using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Inventory.Api.Persistence;
using Microsoft.AspNetCore.DataProtection;

namespace Inventory.Api.Helpers;

internal sealed record Contact(string Name, string Email);

/// <summary>Bind encrypted fields to their record so ciphertext cannot be swapped between contacts.</summary>
internal sealed class ContactProtection(IDataProtectionProvider provider, IConfiguration configuration)
{
    private readonly IDataProtector protector = provider.CreateProtector("Inventory.Contacts.v1");
    private readonly Lazy<byte[]> lookupKey = new(() => LoadKey(provider, configuration));

    // Keep the lookup key stable across Data Protection key rotations. Share the directory across replicas.
    private static byte[] LoadKey(IDataProtectionProvider provider, IConfiguration configuration)
    {
        var directory = configuration["Contacts:KeyDirectory"] ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Inventory", "Keys");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "email-index.key");
        var wrapper = provider.CreateProtector("Inventory.ContactLookup.v1");
        if (!File.Exists(path))
        {
            var temporary = Path.Combine(directory, Path.GetRandomFileName());
            File.WriteAllBytes(temporary, wrapper.Protect(RandomNumberGenerator.GetBytes(32)));
            try { File.Move(temporary, path); }
            catch (IOException) when (File.Exists(path)) { File.Delete(temporary); }
        }
        return wrapper.Unprotect(File.ReadAllBytes(path));
    }

    internal void Set(Customer customer, string name, string email)
    {
        customer.ProtectedContact = Seal(customer.Id, name, email);
        customer.Name = string.Empty;
        customer.Email = Convert.ToHexString(HMACSHA256.HashData(
            lookupKey.Value, Encoding.UTF8.GetBytes(email.Trim().ToUpperInvariant())));
    }

    internal void Set(Supplier supplier, string name, string email)
    {
        supplier.ProtectedContact = Seal(supplier.Id, name, email);
        supplier.ContactName = supplier.ContactEmail = string.Empty;
    }

    private string Seal(Guid id, string name, string email)
    {
        var contact = new Contact(name.Trim(), email.Trim());
        var payload = protector.CreateProtector(id.ToString()).Protect(JsonSerializer.Serialize(contact));
        if (Read(id, payload) != contact)
            throw new CryptographicException("Contact verification failed.");
        return payload;
    }

    internal Contact Read(Guid id, string? payload) => payload is null
        ? throw new WorkflowError("Contact migration required.", StatusCodes.Status503ServiceUnavailable)
        : JsonSerializer.Deserialize<Contact>(protector.CreateProtector(id.ToString()).Unprotect(payload))!;
}
