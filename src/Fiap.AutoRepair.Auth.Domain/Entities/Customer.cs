namespace Fiap.AutoRepair.Auth.Domain.Entities;

public sealed class Customer(Guid id, string document, bool isActive)
{
    public Guid Id { get; } = id;
    public string Document { get; } = document;
    public bool IsActive { get; } = isActive;
}
