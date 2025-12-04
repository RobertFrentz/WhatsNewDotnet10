
#:sdk Microsoft.NET.Sdk
#:property TargetFramework=net10.0

static Order CreateOrder() => new() { Id = 42 };

static void DemonstrateNullConditionalAssignment()
{
    Customer? c = null;
    /*
    if(c is not null)
    {
       c?.Order = CreateOrder();
    }
    */
    c?.Order = CreateOrder();
    Console.WriteLine("No exception thrown; c?.Order assignment is conditional.");
}

public class Customer
{
    public Order? Order { get; set; }
}
public class Order { public int Id { get; set; } }

