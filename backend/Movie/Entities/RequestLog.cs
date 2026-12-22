using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

using static Movie.Common.EntitiesConstants.RequestLog;

namespace Movie.Entities;

[Index(nameof(StartedAt))]
[Index(nameof(UserId))]
[Index(nameof(IpAddress))]
[Index(nameof(StatusCode))]
public class RequestLog
{
    [Key]
    public Guid Id { get; set; }

    [Required]
    [MaxLength(TraceIdMaxLength)]
    public string TraceId { get; set; } = null!;
    
    [Required]
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;

    [Required]
    [MaxLength(MethodMaxLength)]
    public string Method { get; set; } = null!;

    [Required]
    [MaxLength(PathMaxLength)]
    public string Path { get; set; } = null!;

    [MaxLength(QueryStringMaxLength)]
    public string? QueryString { get; set; }

    [Required]
    [MaxLength(EndpointMaxLength)]
    public string Endpoint { get; set; } = null!;

    [MaxLength(ContentTypeMaxLength)]
    public string? RequestContentType { get; set; }

    public string? RequestBody { get; set; }

    [MaxLength(IpAddressMaxLength)]
    public string? IpAddress { get; set; }

    [MaxLength(BrowserMaxLength)]
    public string? Browser { get; set; }
    
    [Required]
    public int StatusCode { get; set; }

    [MaxLength(ContentTypeMaxLength)]
    public string? ResponseContentType { get; set; }

    public string? ResponseBody { get; set; }

    [Required]
    public long DurationMs { get; set; }

    public string? ExceptionMessage { get; set; }
    
    [ForeignKey(nameof(User))]
    public Guid? UserId { get; set; }
    
    [DeleteBehavior(DeleteBehavior.SetNull)]
    public virtual AppUser? User { get; set; }
}
