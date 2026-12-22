using System.Diagnostics;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Movie.Data.Entities;
using Movie.Data.Repositories.Interfaces;
using Movie.Dto.Attributes;

namespace Movie.Filters;

public class RequestTrackingFilter: IAsyncResourceFilter
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<RequestTrackingFilter> _logger;

    public RequestTrackingFilter(
        IServiceScopeFactory scopeFactory,
        ILogger<RequestTrackingFilter> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }
    
    public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        bool skip = context.ActionDescriptor.EndpointMetadata
            .OfType<SkipTrackingAttribute>()
            .Any();
        
        HttpContext http = context.HttpContext;
        Stopwatch stopwatch = Stopwatch.StartNew();
        stopwatch.Start();

        RequestLog log = new RequestLog()
        {
            TraceId = http.TraceIdentifier,
            StartedAt = DateTime.UtcNow,
            Method = http.Request.Method,
            Path = http.Request.Path,
            QueryString = http.Request.QueryString.ToString(),
            Endpoint = http.GetEndpoint()?.DisplayName ?? "Unknown",
            RequestContentType = http.Request.ContentType,
            IpAddress = http.Connection.RemoteIpAddress?.ToString(),
            Browser = http.Request.Headers["User-Agent"].ToString(),
            UserId = Guid.TryParse(http.User.FindFirstValue("sub"), out Guid userId) 
                ? userId : null        
        };

        if (!skip)
        {
            http.Request.EnableBuffering();

            using StreamReader reader = new StreamReader(http.Request.Body, leaveOpen: true);
            log.RequestBody = await reader.ReadToEndAsync();

            http.Request.Body.Position = 0;
        }
        
        ResourceExecutedContext executed = await next();
        
        stopwatch.Stop();

        log.DurationMs = stopwatch.ElapsedMilliseconds;
        log.StatusCode = executed.HttpContext.Response.StatusCode;
        log.ResponseContentType = http.Response.ContentType;
        
        if (executed.Exception != null)
        {
            log.StatusCode = StatusCodes.Status500InternalServerError;
            log.ExceptionMessage = executed.Exception.Message;
        }

        if (!skip && executed.Result is ObjectResult result)
            log.ResponseBody = JsonSerializer.Serialize(result.Value, JsonSerializerOptions.Web);
        
        try
        {
            using IServiceScope scope = _scopeFactory.CreateScope();

            IBaseRepository<RequestLog> repository = scope.ServiceProvider
                .GetRequiredService<IBaseRepository<RequestLog>>();

            await repository.CreateEntityAsync(log);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Request log was not saved. TraceId: {TraceId}", log.TraceId);
        }
    }
}