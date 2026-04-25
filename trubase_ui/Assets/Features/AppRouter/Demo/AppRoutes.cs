namespace TruOS.TrubaseUI.Features.AppRouters.Demo
{
    /// <summary>
    /// Route definitions for the AppRouter demo/test scenario.
    /// Hierarchy:
    ///   /home                          (HomePayload)
    ///   /projects                      (no payload)
    ///   /missions                      (MissionsPayload)
    ///     /missions/detail             (MissionDetailPayload)
    ///     /missions/settings           (no payload)
    /// </summary>
    public static class AppRoutes
    {
        public static readonly Route<HomePayload> Home = new Route<HomePayload>("home")
            .WithMetadata("auth", false);

        public static readonly Route ProjectBrowser = new Route("projects");

        public static readonly Route<MissionsPayload> Missions = new Route<MissionsPayload>("missions")
            .WithMetadata("auth", true);

        public static readonly Route<MissionDetailPayload> MissionDetail =
            new Route<MissionDetailPayload>("detail", parent: Missions)
            .WithMetadata("auth", true);

        public static readonly Route MissionSettings = new Route("settings", parent: Missions);
    }
}
