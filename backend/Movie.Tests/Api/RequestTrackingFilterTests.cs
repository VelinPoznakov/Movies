using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Movie.Data.Entities;
using Movie.Data.Repositories.Interfaces;
using Movie.Filters;
using Movie.Tests.Support;

namespace Movie.Tests.Api;

/// <summary>Cases that cannot be produced with a request, because the controllers catch every exception.</summary>
public class RequestTrackingFilterTests
{
    private RequestLog? _saved;

    [Fact]
    public async Task Exception_is_logged_and_passed_on()
    {
        ResourceExecutedContext executed = await RunAsync(new InvalidOperationException("boom"));

        Assert.Equal("boom", _saved!.ExceptionMessage);
        Assert.False(executed.ExceptionHandled);
    }

    [KnownBugFact("When an exception escapes an endpoint, the log says 200, because the response code is changed to 500 only later.")]
    public async Task Exception_is_logged_as_500()
    {
        await RunAsync(new InvalidOperationException("boom"));

        Assert.Equal(500, _saved!.StatusCode);
    }

    private async Task<ResourceExecutedContext> RunAsync(Exception exception)
    {
        Mock<IBaseRepository<RequestLog>> repository = new();
        repository.Setup(r => r.CreateEntityAsync(It.IsAny<RequestLog>()))
            .Callback<RequestLog>(log => _saved = log)
            .ReturnsAsync(true);

        ActionContext action = new(new DefaultHttpContext(), new RouteData(), new ActionDescriptor { EndpointMetadata = [] });
        ResourceExecutedContext executed = new(action, []) { Exception = exception };

        await new RequestTrackingFilter(repository.Object, NullLogger<RequestTrackingFilter>.Instance)
            .OnResourceExecutionAsync(new ResourceExecutingContext(action, [], []), () => Task.FromResult(executed));

        return executed;
    }
}
