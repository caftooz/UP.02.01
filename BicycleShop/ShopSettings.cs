namespace BicycleShop
{
    internal enum CatalogFilter
    {
        Discount,
        Supplier,
        Manufacturer
    }

    internal static class ShopSettings
    {
        public static string Name => "МирИгрушек";
        public static int LargeDiscountThreshold => 17;
        public static CatalogFilter Filter => CatalogFilter.Supplier;
        public static string FilterLabel => "Поставщик";
        public static string AllFilterValues => "Все поставщики";

        public static string[] SortOptions => new[]
        {
            "Без сортировки",
            "Цена: по возрастанию", "Цена: по убыванию",
            "Количество: по возрастанию", "Количество: по убыванию"
        };

        public static string GetFilterValue(Products product)
        {
            return Filter == CatalogFilter.Supplier
                ? product.Suppliers?.Name
                : product.Manufacturers?.Name;
        }
    }
}
