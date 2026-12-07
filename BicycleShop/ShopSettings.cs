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
        public static string Name => "ВелосипедДрайв";
        public static int LargeDiscountThreshold => 15;
        public static CatalogFilter Filter => CatalogFilter.Discount;
        public static string FilterLabel => "Скидка";
        public static string AllFilterValues => "Все диапазоны";

        public static string[] SortOptions => new[]
        {
            "Без сортировки",
            "Цена: по возрастанию", "Цена: по убыванию",
            "Количество: по возрастанию", "Количество: по убыванию",
            "Скидка: по возрастанию", "Скидка: по убыванию"
        };

        public static string GetFilterValue(Products product)
        {
            return Filter == CatalogFilter.Supplier
                ? product.Suppliers?.Name
                : product.Manufacturers?.Name;
        }
    }
}
