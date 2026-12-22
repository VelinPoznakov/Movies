namespace Movie.Data.Seed;

public interface IIdentitySeeder
{
    Task SeedRolesAsync();
    Task SeedAdminUserAsync();
}