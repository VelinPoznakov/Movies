namespace Movie.Dtos.Attributes;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public class SkipTrackingAttribute: Attribute
{
}