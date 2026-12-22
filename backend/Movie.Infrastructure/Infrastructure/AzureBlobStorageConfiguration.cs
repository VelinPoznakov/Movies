using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Movie.Infrastructure.ExternalSystems;
using Movie.Infrastructure.ExternalSystems.Contracts;

namespace Movie.Infrastructure.Infrastructure;

public static class AzureBlobStorageConfiguration
{
    public static void AddAzureBlobStorage(this IServiceCollection services,
        IConfiguration configuration)
    {
        string azureConnectionString = configuration.GetValue<string>("ConnectionStrings:AzureBlobStorage")
            ?? throw new Exception("Azure Blob Storage connection string is missing");
        
        services.AddSingleton(new BlobServiceClient(azureConnectionString));
        services.AddScoped<IBlobHandler, BlobHandler>();
    }

    public static async Task EnsureBlobContainersExistsAsync(this WebApplication application,
        IConfiguration configuration)
    {
        BlobServiceClient client = application
            .Services
            .GetRequiredService<BlobServiceClient>();
        
        IEnumerable<string> containers = configuration
            .GetSection("BlobStorage:Containers")
            .GetChildren()
            .Select(c => c.Value!);

        foreach (string container in containers)
        {
            BlobContainerClient containerClient = client.GetBlobContainerClient(container);

            await containerClient.CreateIfNotExistsAsync(PublicAccessType.Blob);

            await containerClient.SetAccessPolicyAsync(PublicAccessType.Blob);
        }
    }
}