using System.Reflection;
using Movie.Data;
using Movie.Data.Entities;
using Movie.Dto.Comments;
using Movie.Infrastructure.ExternalSystems;
using Movie.JobServices.Contracts;
using Movie.Services.Interfaces;

namespace Movie.Tests.Architecture;

/// <summary>Protects the layers: a project may only use the projects listed here.</summary>
public class ProjectReferenceTests
{
    private const string Common = "Movie.Common";
    private const string Entities = "Movie.Data.Entities";
    private const string Data = "Movie.Data";
    private const string Dto = "Movie.Dto";
    private const string Infrastructure = "Movie.Infrastructure";

    public static TheoryData<Type, string[]> AllowedReferences => new()
    {
        { typeof(Movie.Common.ApplicationConstans), [] },
        { typeof(MovieEntity), [Common] },
        { typeof(MovieDbContext), [Common, Entities] },
        { typeof(CommentDto), [Common] },
        { typeof(TMDBHandler), [Common, Entities, Data, Dto] },
        { typeof(IMovieService), [Common, Entities, Data, Dto, Infrastructure] },
        { typeof(IScheduleTask), [Common, Entities, Data, Dto, Infrastructure] }
    };

    [Theory]
    [MemberData(nameof(AllowedReferences))]
    public void Project_uses_only_the_layers_below_it(Type typeInProject, string[] allowed)
    {
        Assembly project = typeInProject.Assembly;

        IEnumerable<string> forbidden = project.GetReferencedAssemblies()
            .Select(reference => reference.Name!)
            .Where(name => name.StartsWith("Movie.") && !allowed.Contains(name));

        Assert.True(!forbidden.Any(), $"{project.GetName().Name} must not use {string.Join(", ", forbidden)}");
    }
}
