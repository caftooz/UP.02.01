using System.Linq;

namespace BuildingMaterialsShop
{
    public partial class Orders
    {
        public string Articles => string.Join(", ", OrderProducts
            .OrderBy(item => item.ProductId)
            .Select(item => $"{item.Products?.Article} × {item.Quantity}"));
    }
}
