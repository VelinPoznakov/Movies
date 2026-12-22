namespace Movie.Tests.Support;

public static class JobSettings
{
    public static IConfiguration Create(DateOnly fromDate) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["TMDBSettings:FromDate"] = fromDate.ToString("yyyy-MM-dd"),
            ["TMDBSettings:PosterSize"] = "w500",
            ["TMDBSettings:BackdropSize"] = "w1280",
            ["TMDBSettings:ProfileSize"] = "w185",
            ["TMDBSettings:LogoSize"] = "w92",
            ["BlobStorage:Containers:Posters"] = "posters",
            ["BlobStorage:Containers:Backdrops"] = "backdrops",
            ["BlobStorage:Containers:CompanyProducer"] = "companies",
            ["BlobStorage:Containers:Director"] = "directors"
        })
        .Build();
}
