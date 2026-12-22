using System.ComponentModel.DataAnnotations;

namespace Movie.Dtos.Attributes;

public class ImageFileAttribute: ValidationAttribute
{
    private static readonly Dictionary<string, byte[]> Signatures = new()
    {
        [".jpg"]  = new byte[] { 0xFF, 0xD8, 0xFF },
        [".jpeg"] = new byte[] { 0xFF, 0xD8, 0xFF },
        [".png"]  = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A },
        [".webp"] = "RIFF"u8.ToArray()
    };

    private readonly long _maxBytes;

    public ImageFileAttribute(long maxBytes)
    {
        _maxBytes = maxBytes;
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not IFormFile file)
            return ValidationResult.Success;

        string[] member = new[] { validationContext.MemberName! };

        if (file.Length == 0)
            return new ValidationResult("The file is empty.", member);

        if (file.Length > _maxBytes)
            return new ValidationResult($"The file must be at most {_maxBytes / 1024 / 1024} MB.", member);

        string extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        if (!Signatures.TryGetValue(extension, out byte[]? signature))
            return new ValidationResult("Only .jpg, .jpeg, .png and .webp files are allowed.", member);

        byte[] header = new byte[12];
        using (Stream stream = file.OpenReadStream())
            stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);

        bool matches = header.AsSpan().StartsWith(signature)
            && (extension != ".webp" || header.AsSpan(8, 4).SequenceEqual("WEBP"u8));

        if (!matches)
            return new ValidationResult("The file is not a valid image.", member);

        return ValidationResult.Success;
    }
}