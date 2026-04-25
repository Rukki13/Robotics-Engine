using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cysharp.Threading.Tasks;
using MyProject.Utilities.Logging;
using TruOS.Shared.Features.ProjectManagement;
using UnityEngine;
using UnityEngine.Events;
using WebSocketSharp;

namespace TruOS.Shared.Features.AppData
{
    public class Project : AppPersistentDataExtension<Project>
    {
        public const string FILENAME_PROJECTSAVE = "project.json";
        public const string FILENAME_PROJECTINDEX = "project-index.json";

        private ProjectIndexSave _projectIndexSave;

        public event UnityAction<ProjectSave> OnProjectCreated;
        public event UnityAction<ProjectSave> OnProjectUpdated;
        public event UnityAction<string> OnProjectDeleted;
        public event UnityAction<ProjectSave> OnProjectOpened;
        public event UnityAction<ProjectIndexSave> OnProjectIndexUpdated;

        protected override void SetStaticReference() => AppPersistentData.project = this;
        protected override void ClearStaticReference() => AppPersistentData.project = null;

        protected override UniTask OnInitializeAsync()
        {
            _projectIndexSave = new ProjectIndexSave();
            return UniTask.CompletedTask;
        }

        protected override void OnCleanup()
        {
            _projectIndexSave = null;
        }

        public IReadOnlyList<ProjectIndex_Entry> GetProjectsIndex()
        {
            AssertInitialized();
            return _projectIndexSave.ProjectIndex;
        }

        public bool GetById(string id, out ProjectSave projectSave)
        {
            AssertInitialized();
            var entry = _projectIndexSave.ProjectIndex.FirstOrDefault(e => e.Id == id);
            if (entry == null)
            {
                projectSave = null;
                return false;
            }

            projectSave = new(entry.DirectoryPath);
            return projectSave.Load();
        }

        public ProjectSave GetLastOpened()
        {
            AssertInitialized();
            var id = _projectIndexSave.LastOpenedProjectId;
            if (id.IsNullOrEmpty()) return null;
            return GetById(id, out ProjectSave ps) ? ps : null;
        }

        public ProjectSave CreateProject(string parentDirectoryPath, string name, string description = "")
        {
            AssertInitialized();
            if (_projectIndexSave == null) return null;

            var now = DateTime.UtcNow;
            ProjectSave projectSave = new(Path.Combine(parentDirectoryPath, name))
            {
                Id = Guid.NewGuid().ToString(),
                Name = name,
                Description = description,
                ThumbnailPath = "",
                CreatedAt = now,
                LastModifiedAt = now
            };
            projectSave.Save();

            var newEntry = new ProjectIndex_Entry
            {
                Id = projectSave.Id,
                Name = projectSave.Name,
                DirectoryPath = projectSave.DirectoryPath
            };

            _projectIndexSave.ProjectIndex.Add(newEntry);
            if (!_projectIndexSave.Save())
            {
                MyLogger<Project>.StaticLogError(
                    $"Failed to save new project to index: {projectSave.Name} ({projectSave.Id})");
                return null;
            }

            MyLogger<Project>.StaticLog($"Project created: {projectSave.Name} ({projectSave.Id})");
            OnProjectCreated?.Invoke(projectSave);
            return projectSave;
        }

        public bool UpdateProject(string id, UnityAction<ProjectSave> modify)
        {
            AssertInitialized();
            if (!GetById(id, out ProjectSave project)) return false;

            modify(project);
            project.LastModifiedAt = DateTime.UtcNow;

            if (!project.Save()) return false;

            var entry = _projectIndexSave.ProjectIndex.FirstOrDefault(e => e.Id == id);
            if (entry != null && (entry.Name != project.Name || entry.DirectoryPath != project.DirectoryPath))
            {
                entry.Name = project.Name;
                entry.DirectoryPath = project.DirectoryPath;
                _projectIndexSave.Save();
            }

            MyLogger<Project>.StaticLog($"Project updated: {project.Name} ({project.Id})");
            OnProjectUpdated?.Invoke(project);
            return true;
        }

        public bool DeleteProject(string id)
        {
            AssertInitialized();
            var indexEntry = _projectIndexSave.ProjectIndex.FirstOrDefault(e => e.Id == id);
            if (indexEntry == null)
            {
                MyLogger<Project>.StaticLogError($"Failed to delete project of ID {id}: not found in index.");
                return false;
            }

            _projectIndexSave.ProjectIndex.Remove(indexEntry);

            if (_projectIndexSave.LastOpenedProjectId == id)
                _projectIndexSave.LastOpenedProjectId = string.Empty;

            _projectIndexSave.Save();
            Directory.Delete(indexEntry.DirectoryPath, true);

            MyLogger<Project>.StaticLog($"Project deleted: {id}");
            OnProjectDeleted?.Invoke(id);
            return true;
        }

        public void SetLastOpened(string id)
        {
            AssertInitialized();
            if (!_projectIndexSave.ProjectIndex.Any(e => e.Id == id)) return;

            _projectIndexSave.LastOpenedProjectId = id;
            _projectIndexSave.Save();

            if (GetById(id, out ProjectSave project))
                OnProjectOpened?.Invoke(project);
        }

        #region Types
        [Serializable]
        public class ProjectIndexSave : SaveData
        {
            public ProjectIndexSave() : base(Path.Combine(AppPersistentData.PATH_ROOT, FILENAME_PROJECTINDEX))
            {
                Load();
                bool saveNeeded = false;
                for (int i = 0; i < ProjectIndex.Count;)
                {
                    if (!Directory.Exists(ProjectIndex[i].DirectoryPath))
                    {
                        MyLogger<Project>.StaticLogWarning(
                            $"Project directory not found for project '{ProjectIndex[i].Name}' " +
                            $"(ID: {ProjectIndex[i].Id}). Removing from index.");
                        ProjectIndex.RemoveAt(i);
                        saveNeeded = true;
                    }
                    else i++;
                }
                if (saveNeeded) Save();
            }

            public List<ProjectIndex_Entry> ProjectIndex = new();
            [Searchable] public string LastOpenedProjectId = "";

            public bool GetProjectDirectoryPath(string projectId, out string directoryPath)
            {
                var entry = ProjectIndex.FirstOrDefault(e => e.Id == projectId);
                directoryPath = entry?.DirectoryPath;
                return directoryPath != null;
            }

            public bool GetProjectFilePath(string projectId, out string filePath)
            {
                if (GetProjectDirectoryPath(projectId, out string dir))
                {
                    filePath = Path.Combine(dir, FILENAME_PROJECTSAVE);
                    return true;
                }
                filePath = null;
                return false;
            }

            public bool GetProjectFilePath(string projectId, string fileName, out string filePath)
            {
                if (GetProjectDirectoryPath(projectId, out string dir))
                {
                    filePath = Path.Combine(dir, fileName);
                    return true;
                }
                filePath = null;
                return false;
            }

            public override bool Save()
            {
                return base.Save();
            }
        }

        [Serializable]
        public class ProjectIndex_Entry
        {
            public string Id;
            public string Name;
            public string DirectoryPath;
        }
        #endregion
    }

    // Static reference on AppPersistentData
    public partial class AppPersistentData : MonoBehaviour
    {
        public static Project project;
    }
}
