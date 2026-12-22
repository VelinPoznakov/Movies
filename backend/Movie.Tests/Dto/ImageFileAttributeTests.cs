using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Movie.Dto.Attributes;

namespace Movie.Tests.Dto;

public class ImageFileAttributeTests
{
    private const int MaxBytes = 2 * 1024 * 1024;

    private static readonly byte[] Jpg = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] Webp = "RIFF\0\0\0\0WEBP"u8.ToArray();
    private static readonly byte[] Wav = "RIFF\0\0\0\0WAVE"u8.ToArray();

    public static TheoryData<string, byte[]> ValidImages => new()
    {
        { "a.jpg", Jpg }, { "a.jpeg", Jpg }, { "a.png", Png }, { "a.webp", Webp }, { "A.JPG", Jpg }
    };

    [Theory]
    [MemberData(nameof(ValidImages))]
    public void Accepts_supported_images(string name, byte[] signature)
        => Assert.Null(Validate(name, signature, 5_000));

    [Fact]
    public void Accepts_a_file_of_exactly_the_maximum_size() => Assert.Null(Validate("a.jpg", Jpg, MaxBytes));

    [Fact]
    public void Rejects_a_file_one_byte_too_big()
        => Assert.Equal("The file must be at most 2 MB.", Validate("a.jpg", Jpg, MaxBytes + 1));

    [Fact]
    public void Rejects_an_empty_file() => Assert.Equal("The file is empty.", Validate("a.jpg", [], 0));

    [Theory]
    [InlineData("a.gif")]
    [InlineData("a.exe")]
    [InlineData("noextension")]
    public void Rejects_other_file_types(string name)
        => Assert.Equal("Only .jpg, .jpeg, .png and .webp files are allowed.", Validate(name, Jpg, 5_000));

    public static TheoryData<string, byte[]> Disguised => new()
    {
        { "script.jpg", "<script>"u8.ToArray() }, { "png.jpg", Png }, { "sound.webp", Wav }
    };

    [Theory]
    [MemberData(nameof(Disguised))]
    public void Rejects_content_that_does_not_match_the_extension(string name, byte[] signature)
        => Assert.Equal("The file is not a valid image.", Validate(name, signature, 5_000));

    [Fact]
    public void Leaves_a_missing_file_to_the_Required_attribute()
        => Assert.Null(new ImageFileAttribute(MaxBytes).GetValidationResult(null, Context()));

    private static string? Validate(string name, byte[] signature, int size)
    {
        byte[] content = new byte[size];
        signature.AsSpan(0, Math.Min(signature.Length, size)).CopyTo(content);
        FormFile file = new(new MemoryStream(content), 0, size, "picture", name);

        return new ImageFileAttribute(MaxBytes).GetValidationResult(file, Context())?.ErrorMessage;
    }

    private static ValidationContext Context() => new(new object()) { MemberName = "Picture" };
}
