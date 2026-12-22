using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using static Movie.Common.EntitiesConstants.ProducerCompany;

namespace Movie.Entities;

[Index(nameof(TmdbId))]
public class ProducerCompany: BaseTMDB
{
    [Required]
    [MaxLength(NameMaxLength)]
    public string Name { get; set; } = null!;

    [MaxLength(LogoPathMaxLength)]
    public string? LogoPath { get; set; }

    public virtual ICollection<MoviesProducerCompanies>  MoviesProducerCompanies { get; set; }
        = new HashSet<MoviesProducerCompanies>();
}
