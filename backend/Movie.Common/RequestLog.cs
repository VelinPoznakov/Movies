namespace Movie.Common;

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