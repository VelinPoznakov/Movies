namespace Movie.Common;

public static class EntitiesConstants
{
    public static class MovieEntity
    {
        public const int TitleMaxLength = 200;
        public const int TitleMinLength = 1;

        public const int ImdbIdMaxLength = 20;
        
        public const int PosterBlobNameMaxLength = 200;
    }
    
    public static class Genre
    {
        public const int NameMaxLength = 100;
        public const int NameMinLength = 1;
    }
    
    public static class Director
    {
        public const int NameMaxLength = 100;
        public const int NameMinLength = 1;
        
        public const int ProfilePathMaxLength = 200;
        public const int ProfilePathMinLength = 2;
    }

    public static class Comment
    {
        public const int ContentMaxLength = 1000;
        public const int ContentMinLength = 5;
    }

    public static class ProducerCompany
    {
        public const int NameMaxLength = 200;
        public const int NameMinLength = 1;

        public const int LogoPathMaxLength = 200;
        public const int LogoPathMinLength = 2;
    }

    public static class RefreshToken
    {
        public const int TokenHashMaxLength = 64;

        public const int CreatedByIpMaxLength = 45;

        public const int UserAgentMaxLength = 512;
    }

    public static class RequestLog
    {
        public const int TraceIdMaxLength = 64;
        public const int MethodMaxLength = 10;
        public const int PathMaxLength = 500;
        public const int QueryStringMaxLength = 1000;
        public const int EndpointMaxLength = 200;
        public const int ContentTypeMaxLength = 100;
        public const int IpAddressMaxLength = 45;
        public const int BrowserMaxLength = 200;
    }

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
}
