using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Movie.Infrastructure.ExternalSystems;

namespace Movie.Tests.ExternalSystems;

public class BlobHandlerTests
{
    private readonly Mock<BlobServiceClient> _service = new();
    private readonly Mock<BlobContainerClient> _container = new();
    private readonly Mock<BlobClient> _blob = new();

    public BlobHandlerTests()
    {
        _service.Setup(s => s.GetBlobContainerClient("posters")).Returns(_container.Object);
        _container.Setup(c => c.GetBlobClient("a.jpg")).Returns(_blob.Object);
        _blob.SetupGet(b => b.Uri).Returns(new Uri("https://account.blob.core.windows.net/posters/a.jpg"));
    }

    private BlobHandler Handler => new(NullLogger<BlobHandler>.Instance, _service.Object);

    [Fact]
    public async Task Upload_stores_the_content_type_and_returns_the_address()
    {
        string fromStream = await Handler.UploadAsync("posters", "a.jpg", new MemoryStream([1]), "image/jpeg");
        string fromBytes = await Handler.UploadAsync("posters", "a.jpg", new byte[] { 1 }, "image/jpeg");

        Assert.Equal("https://account.blob.core.windows.net/posters/a.jpg", fromStream);
        Assert.Equal(fromStream, fromBytes);
        _blob.Verify(b => b.UploadAsync(It.IsAny<Stream>(),
            It.Is<BlobUploadOptions>(o => o.HttpHeaders.ContentType == "image/jpeg"), default), Times.Once);
        _blob.Verify(b => b.UploadAsync(It.IsAny<BinaryData>(),
            It.Is<BlobUploadOptions>(o => o.HttpHeaders.ContentType == "image/jpeg"), default), Times.Once);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Delete_finds_the_blob_from_its_address_and_says_if_it_existed(bool existed)
    {
        _blob.Setup(b => b.DeleteIfExistsAsync(It.IsAny<DeleteSnapshotsOption>(), It.IsAny<BlobRequestConditions>(), default))
            .ReturnsAsync(Response.FromValue(existed, Mock.Of<Response>()));

        Assert.Equal(existed, await Handler.DeleteAsync("https://account.blob.core.windows.net/posters/a.jpg", "posters"));
    }
}
