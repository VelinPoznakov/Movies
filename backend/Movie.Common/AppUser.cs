namespace Movie.Common;

public static class AppUser
{
    public const int UsernameMaxLength = 50;
    public const int UsernameMinLength = 3;
    public const string UsernameRegex = @"^[a-zA-Z0-9\-._@+]+$";
        
    public const int ProfileImageUrlMaxLength = 300;
    public const long ProfileImageMaxBytes = 2 * 1024 * 1024;

    public const int EmailMaxLength = 256;

    public const int PasswordMaxLength = 100;
}