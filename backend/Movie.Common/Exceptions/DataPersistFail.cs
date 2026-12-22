namespace Movie.Common.Exceptions;

public class DataPersistFail: Exception
{
    public DataPersistFail(string message) : base(message)
    {
    }
}