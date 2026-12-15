using System;

namespace BuildingMaterialsShop
{
    public static class SessionService
    {
        public static Users CurrentUser { get; private set; }

        public static bool IsAdmin => CurrentUser?.Roles?.Name == "Администратор";
        public static bool IsManager => CurrentUser?.Roles?.Name == "Менеджер";
        public static bool CanManageProducts => IsAdmin;
        public static bool CanFilterProducts => IsAdmin || IsManager;
        public static bool CanViewOrders => IsAdmin || IsManager;
        public static bool CanManageOrders => IsAdmin;

        public static event Action OnLoggedIn;

        public static void Logout()
        {
            CurrentUser = null;
        }
        public static void Login(Users user)
        {
            CurrentUser = user;
            OnLoggedIn?.Invoke();
        }
    }
}
