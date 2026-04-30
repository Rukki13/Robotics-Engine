using UnityEngine;

namespace TruOS.TrubaseUI.Features.AppRouters.TruOS
{
    [RouteProvider]
    public static class AppRoutes
    {
        // Project Browser
        public static readonly Route ProjectBrowser = new("projects");
        // Home
        public static readonly Route Home = new("home");
        public static readonly Route Dashboard = new("dashboard", Home);
        public static readonly Route Map = new("map", Home);
        public static readonly Route Program = new("program", Home);
    }
}