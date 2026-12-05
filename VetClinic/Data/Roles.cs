namespace VetClinic.Data;

/// <summary>
/// Sistemdeki roller. [Authorize(Roles = Roles.Admin)] gibi yerlerde sabit olarak kullanılır.
/// </summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string Veterinarian = "Veteriner";
    public const string Member = "Uye";

    public static readonly string[] All = [Admin, Veterinarian, Member];
}
