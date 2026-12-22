namespace Movie.Dto.Attributes;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public class SkipTrackingAttribute: Attribute
{
}