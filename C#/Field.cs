#:sdk Microsoft.NET.Sdk
#:property TargetFramework=net10.0

public class MessageHolder
{
    public string Message
    {
        get;
        set => field = value ?? throw new ArgumentNullException(nameof(value));
    }
}