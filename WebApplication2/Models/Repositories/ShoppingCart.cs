namespace WebApplication2.Models.Repositories
{
    public class ShoppingCart
    {
        public List<CartItem> Items { get; set; } = new
 List<CartItem>();

    public void AddItem(CartItem item)
    {
        var existingItem = Items.FirstOrDefault(i => i.ProductId ==
item.ProductId);
        if (existingItem != null)
            { 
        }
        else
        {
            Items.Add(item);
        }
    }

    public void RemoveItem(int productid)
    {
        Items.RemoveAll(i => i.ProductId == productid);
    }

    // Các phương thức khác... 
} 
}
