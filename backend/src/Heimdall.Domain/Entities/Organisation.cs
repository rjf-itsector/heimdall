namespace Heimdall.Domain.Entities;

public class Organisation
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = default!;
    public DateTime CreatedAt { get; private set; }
    public string? SettingsJson { get; private set; }

    protected Organisation() { }

    public Organisation(string name, string? settingsJson = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name cannot be empty.", nameof(name));
        if (name.Length > 255)
            throw new ArgumentException("Name cannot exceed 255 characters.", nameof(name));

        Id = Guid.NewGuid();
        Name = name;
        SettingsJson = settingsJson;
        CreatedAt = DateTime.UtcNow;
    }
}
