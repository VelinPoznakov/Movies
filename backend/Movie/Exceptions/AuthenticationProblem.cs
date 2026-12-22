namespace Movie.Exceptions;

public class AuthenticationProblem: Exception
{
    public AuthenticationProblem(string message): base(message)
    {
    }
}