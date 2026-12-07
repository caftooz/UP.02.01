using System.Linq;

namespace BicycleShop
{
    public partial class Orders
    {
        public string Articles => string.Join(", ", OrderProducts
            .OrderBy(item => item.ProductId)
            .Select(item => $"{item.Products?.Article} × {item.Quantity}"));
    }
}
