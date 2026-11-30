namespace Movie.Dtos.Director;

public class DirectorCollectionDto
{
    public ICollection<DirectorDto> Directors { get; set; }
        = new List<DirectorDto>();
    
    public int Page { get; set; }
    
    public int TotalPages { get; set; }
}