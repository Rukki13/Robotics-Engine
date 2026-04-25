using System;

namespace TruOS.TrubaseUI.Features.AppRouters.Demo
{
    public readonly struct HomePayload : IRoutePayload
    {
        public readonly string Username;

        public HomePayload(string username)
        {
            Username = username ?? throw new ArgumentNullException(nameof(username));
        }
    }

    public readonly struct MissionsPayload : IRoutePayload
    {
        public readonly string WorkspaceId;

        public MissionsPayload(string workspaceId)
        {
            WorkspaceId = workspaceId ?? throw new ArgumentNullException(nameof(workspaceId));
        }
    }

    public readonly struct MissionDetailPayload : IRoutePayload
    {
        public readonly string MissionId;
        public readonly bool EditMode;
        [Optional] public readonly string Notes;

        public MissionDetailPayload(string missionId, bool editMode, [Optional] string notes = null)
        {
            MissionId = missionId ?? throw new ArgumentNullException(nameof(missionId));
            EditMode = editMode;
            Notes = notes;
        }
    }
}
