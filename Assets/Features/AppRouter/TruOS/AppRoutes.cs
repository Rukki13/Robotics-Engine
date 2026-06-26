using UnityEngine;

namespace TruOS.Features.AppRouters.TruOS
{
    [RouteProvider]
    public static class AppRoutes
    {
        // Auth
        public static readonly Route Auth = new("auth");
        public static readonly Route SignIn = new("signin", Auth);
        public static readonly Route Register = new("register", Auth);
        public static readonly Route ProfileSetup = new("profile", Auth);
        public static readonly Route ChangePassword = new("password", Auth);

        // Project Browser
        public static readonly Route ProjectBrowser = new("projects");
        // Home
        public static readonly Route Home = new("home");
        public static readonly Route Dashboard = new("dashboard", Home);
        public static readonly Route Map = new("map", Home);
        public static readonly Route Program = new("program", Home);
    }
}