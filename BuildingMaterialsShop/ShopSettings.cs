namespace BuildingMaterialsShop
{
    internal enum CatalogFilter
    {
        Discount,
        Supplier,
        Manufacturer
    }

    internal static class ShopSettings
    {
        public static string Name => "СтройМатериалы";
        public static int LargeDiscountThreshold => 12;
        public static CatalogFilter Filter => CatalogFilter.Manufacturer;
        public static string FilterLabel => "Производитель";
        public static string AllFilterValues => "Все производители";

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
