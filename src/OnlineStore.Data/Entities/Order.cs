namespace OnlineStore.Data.Entities;

public class Order
{
    public Guid Id { get; set; }
    public int Number { get; set; }
    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public decimal TotalPrice { get; set; }
    public string Status { get; set; } = "New";
    public List<OrderItem> Items { get; set; } = new();
}
