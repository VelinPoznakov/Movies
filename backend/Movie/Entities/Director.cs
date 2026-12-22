using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using static Movie.Common.EntitiesConstants.Director;

namespace Movie.Entities
{
    [Index(nameof(TmdbId))]
    [Index(nameof(Name), nameof(Id))]
    public class Director: BaseTMDB
    {
        [MaxLength(NameMaxLength)]
        public string Name { get; set; } = null!;
        
        [MaxLength(ProfilePathMaxLength)]
        public string? ProfilePath { get; set; }

        public virtual ICollection<MoviesDirectors>  MoviesDirectors { get; set; }
            = new List<MoviesDirectors>();
    }
}
