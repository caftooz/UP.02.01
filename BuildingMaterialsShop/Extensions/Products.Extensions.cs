namespace BuildingMaterialsShop
{
    public partial class Products
    {
        public decimal FinalPrice => Price * (1 - Discount / 100m);
        public bool HasDiscount => Discount > 0;
        public bool HasLargeDiscount => Discount > ShopSettings.LargeDiscountThreshold;
        public bool IsOutOfStock => Quantity <= 0;
    }
}
