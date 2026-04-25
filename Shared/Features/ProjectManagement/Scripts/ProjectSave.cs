using System;
using System.IO;
using Newtonsoft.Json;
using TruOS.Shared.Features.AppData;

namespace TruOS.Shared.Features.ProjectManagement
{
    [Serializable]
    public class ProjectSave : SaveData
    {
        [Searchable] public string Id;
        [Searchable] public string Name;
        [Searchable] public string Description;
        public string ThumbnailPath;
        public DateTime CreatedAt;
        public DateTime LastModifiedAt;
        public string DirectoryPath;

        public ProjectSave(string directoryPath) : base(Path.Combine(directoryPath, Project.FILENAME_PROJECTSAVE))
        {
            DirectoryPath = directoryPath;
        }
    }
}