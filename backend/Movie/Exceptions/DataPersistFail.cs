namespace Movie.Exceptions;

public class DataPersistFail: Exception
{
    public DataPersistFail(string message) : base(message)
    {
    }
}