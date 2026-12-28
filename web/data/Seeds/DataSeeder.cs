namespace web.Data.Seeds;

public static class DataSeeder
{
    // Academy har ingen faste startdata endnu. Nye seeders tilføjes her.
    private static readonly ISeeder[] Seeders = [];

    public static async Task SeedAsync(WebDbContext context, CancellationToken cancellationToken = default)
    {
        foreach (var seeder in Seeders)
        {
            await seeder.SeedAsync(context, cancellationToken);
        }
    }
}
