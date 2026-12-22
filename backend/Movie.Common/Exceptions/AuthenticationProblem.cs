namespace Movie.Common.Exceptions;

public class AuthenticationProblem: Exception
{
    public AuthenticationProblem(string message): base(message)
    {
    }
}