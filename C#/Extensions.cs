/* Extensions1.cs
 * INFO
 * - Mostly syntactic sugar, source code and binary code compatible with previous extension syntax
 * - Static Methods only
 * - New properties/operators/methods grouped in extension blocks. Like previously, mostly useful for extending structures outside of developer control
 * DIFFERENCES (so far)
 * - Not so hot reload friendly, all extension block modifiers require application re-compilation vs only signature changes triggered required a re-compile
 * because of the hidden nested class
 * - Slight debugging experience, new extension block methods do not create a new local variable for inspecting the return result of the method before
 * returning to the caller body
 */
#:sdk Microsoft.NET.Sdk
#:property TargetFramework=net10.0

Klass instance = new Klass();

instance.PrintValue();
instance.Method();

instance.GetProp();
instance.AnotherMethod();

instance.PublicHelloMessage = "Hello, World!";

var x = typeof(Extensions);

//No change

public static class Extensions
{
    extension(Klass klass)
    {
        public string AnotherMethod()
        {
            return $"Another method called on {klass}";
        }
    }
}
public static class Extensions2
{
    public static string GetProp(this Klass klass)
    {
        return klass.Prop1;
    }

    extension(Klass klass)
    {
        public string PublicHelloMessage
        {
            get => string.IsNullOrWhiteSpace(klass.PrivateHelloMessage) ? "Empty" : klass.PrivateHelloMessage;
            set => klass.Prop1 = value;
        }

        private string PrivateHelloMessage
        {
            get => string.IsNullOrWhiteSpace(klass.Prop1) ? "Empty" : klass.Prop1;
            set => klass.Prop1 = value;
        }

        internal string InternalHelloMessage
        {
            get => string.IsNullOrWhiteSpace(klass.Prop1) ? "Empty" : klass.Prop1;
            set => klass.Prop1 = value;
        }

        public static string operator +(Klass a, Klass b)
        {
            return a.Prop1 + " " + b.Prop1;
        }

        public void PrintValue()
        {
            Console.WriteLine($"Value: {klass.ToString()}");
        }

        public void Method()
        {
            Console.WriteLine($"Value: {klass}");
        }

        public string GetProp1()
        {
            return klass.Prop1;
        }
    }
}

/*
 * public static partial class Extensions
{
    // The real extension method the user wrote
    public static string GetProp1(this Klass klass)
    {
        return klass.Prop1;
    }

    // --- Synthetic compiler–generated structure follows ---
    
    // One synthetic nested class per extension block
    [Extension]
    private sealed class <G>$5A92D9B2BC70EB2E4CE2210BADA18873
    {
        // Each extension member group becomes its own nested class
        private static class <M>$9B96D8DE7EF8C0294288CA38F3A34CDB
        {
            // Synthetic static method that signals presence of the extension group
            [CompilerGenerated]
            public static void <Extension>$(Klass klass)
            {
                // empty
            }
        }

        // Synthetic instance version of extension member
        // Used ONLY for metadata representation
        [ExtensionMarker("<M>$9B96D8DE7EF8C0294288CA38F3A34CDB")]
        public string GetProp1()
        {
            throw null!;
        }
    }
}

 * 
 * 
 */ 

 public class Klass
{
    private string prop2 = string.Empty;

    public string Prop1 { get; set; } = string.Empty;
    public string Prop5 { get; set; } = string.Empty;
    public string Prop6 { get; set; } = string.Empty;

    internal string InternalProp { get; set; } = string.Empty;

    public void MethodA()
    {
        Console.WriteLine("Method implementation in Class.");
    }

    public void MethodB()
    {

    }

    public static string MethodC()
    {
        var x = "Test";
        return x;
    }
}