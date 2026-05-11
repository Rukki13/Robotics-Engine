using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cysharp.Threading.Tasks;
using TruOS.Shared.Utilities.Logging;
using R3;
using UnityEngine;
using WebSocketSharp;

namespace TruOS.Shared.Features.AppData
{
    public class Project : AppPersistentDataExtension<Project>
    {
        #region Constants
        public const string FILENAME_PROJECTSAVE = "project.json";
        public const string FILENAME_PROJECTINDEX = "project-index.json";
        #endregion

        #region Private Fields
        private ProjectIndexSave _projectIndexSave;
        private readonly ReactiveProperty<ProjectSave> _currentProject = new(null);
        private readonly Subject<ProjectSave> _onProjectCreated = new();
        private readonly Subject<ProjectSave> _onProjectUpdated = new();
        private readonly Subject<string> _onProjectDeleted = new();
        private readonly Subject<ProjectIndexSave> _onProjectIndexUpdated = new();
        #endregion

        #region Public Properties
        public ReadOnlyReactiveProperty<ProjectSave> CurrentProject => _currentProject;
        public Observable<ProjectSave> OnProjectCreated => _onProjectCreated;
        public Observable<ProjectSave> OnProjectUpdated => _onProjectUpdated;
        public Observable<string> OnProjectDeleted => _onProjectDeleted;
        public Observable<ProjectIndexSave> OnProjectIndexUpdated => _onProjectIndexUpdated;
        #endregion

        #region Extension Implementation
        protected override UniTask OnInitializeAsync()
        {
            _projectIndexSave = new ProjectIndexSave();
            return UniTask.CompletedTask;
        }

        protected override void OnCleanup()
        {
            _projectIndexSave = null;
            _onProjectCreated.Dispose();
            _onProjectUpdated.Dispose();
            _onProjectDeleted.Dispose();
            _onProjectIndexUpdated.Dispose();
        }
        #endregion

        #region Public Methods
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
            Directory.CreateDirectory(projectSave.DirectoryPath);
            if (!projectSave.Save())
            {
                _logger.LogError($"Failed to save project file: {projectSave.Name}");
                return null;
            }

            var newEntry = new ProjectIndex_Entry
            {
                Id = projectSave.Id,
                Name = projectSave.Name,
                DirectoryPath = projectSave.DirectoryPath
            };

            _projectIndexSave.ProjectIndex.Add(newEntry);
            if (!_projectIndexSave.Save())
            {
                _logger.LogError(
                    $"Failed to save new project to index: {projectSave.Name} ({projectSave.Id})");
                return null;
            }

            _logger.Log($"Project created: {projectSave.Name} ({projectSave.Id})");
            _onProjectCreated.OnNext(projectSave);
            return projectSave;
        }

        public bool RenameProject(string id, string newName)
        {
            AssertInitialized();
            newName = newName.Trim();
            if (string.IsNullOrWhiteSpace(newName)) return false;

            var indexEntry = _projectIndexSave.ProjectIndex.FirstOrDefault(e => e.Id == id);
            if (indexEntry == null) return false;
            if (!GetById(id, out ProjectSave project)) return false;
            if (project.Name == newName) return true;

            string oldDir = project.DirectoryPath;
            string newDir = Path.Combine(Path.GetDirectoryName(oldDir)!, newName);

            if (Directory.Exists(newDir))
            {
                _logger.LogError($"Cannot rename project: directory already exists at {newDir}");
                return false;
            }

            Directory.Move(oldDir, newDir);

            var renamed = new ProjectSave(newDir)
            {
                Id = project.Id,
                Name = newName,
                Description = project.Description,
                ThumbnailPath = project.ThumbnailPath,
                CreatedAt = project.CreatedAt,
                LastModifiedAt = DateTime.UtcNow
            };

            if (!renamed.Save())
            {
                Directory.Move(newDir, oldDir);
                return false;
            }

            indexEntry.Name = newName;
            indexEntry.DirectoryPath = newDir;
            _projectIndexSave.Save();

            _logger.Log($"Project renamed: {project.Name} → {newName} ({id})");
            _onProjectUpdated.OnNext(renamed);
            return true;
        }

        public bool UpdateProject(string id, Action<ProjectSave> modify)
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

            _logger.Log($"Project updated: {project.Name} ({project.Id})");
            _onProjectUpdated.OnNext(project);
            return true;
        }

        public bool RemoveProjectFromIndex(string id)
        {
            AssertInitialized();
            var indexEntry = _projectIndexSave.ProjectIndex.FirstOrDefault(e => e.Id == id);
            if (indexEntry == null)
            {
                _logger.LogError($"Failed to remove project from index: {id} not found.");
                return false;
            }

            _projectIndexSave.ProjectIndex.Remove(indexEntry);
            if (_projectIndexSave.LastOpenedProjectId == id)
                _projectIndexSave.LastOpenedProjectId = string.Empty;
            _projectIndexSave.Save();

            _logger.Log($"Project removed from index: {id}");
            _onProjectDeleted.OnNext(id);
            return true;
        }

        public bool DeleteProject(string id)
        {
            AssertInitialized();
            var indexEntry = _projectIndexSave.ProjectIndex.FirstOrDefault(e => e.Id == id);
            if (indexEntry == null)
            {
                _logger.LogError($"Failed to delete project of ID {id}: not found in index.");
                return false;
            }

            _projectIndexSave.ProjectIndex.Remove(indexEntry);

            if (_projectIndexSave.LastOpenedProjectId == id)
                _projectIndexSave.LastOpenedProjectId = string.Empty;

            _projectIndexSave.Save();
            Directory.Delete(indexEntry.DirectoryPath, true);

            _logger.Log($"Project deleted: {id}");
            _onProjectDeleted.OnNext(id);
            return true;
        }

        public void CloseOpenProject()
        {
            AssertInitialized();
            if (_currentProject.Value == null) return;

            var closed = _currentProject.Value;
            _currentProject.Value = null;
            _logger.Log($"Project closed: {closed.Name} ({closed.Id})");
        }

        public void OpenProject(string id)
        {
            AssertInitialized();
            if (!_projectIndexSave.ProjectIndex.Any(e => e.Id == id)) return;

            _projectIndexSave.LastOpenedProjectId = id;
            _projectIndexSave.Save();

            if (GetById(id, out ProjectSave project))
                _currentProject.Value = project;
        }
        #endregion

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
        [SerializeField] private Project _project;
        public static Project Project => Instance._project;
    }
}
