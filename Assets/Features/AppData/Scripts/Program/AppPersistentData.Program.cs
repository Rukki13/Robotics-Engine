using System;
using System.Collections.Generic;
using System.IO;
using Cysharp.Threading.Tasks;
using R3;
using UnityEngine;

namespace TruOS.Features.AppData
{
    public class Program : AppPersistentDataExtension<Program>
    {
        private const string PROGRAMS_FOLDER = "programs";

        #region Private Fields
        private readonly ReactiveProperty<ProgramState> _state = new(ProgramState.Stopped);
        private readonly List<ProgramExportedComponent> _components = new();
        private readonly List<ProgramSave> _programs = new();
        private readonly List<IDisposable> _programSubscriptions = new();
        private ProgramExecutionContext _executionContext;
        #endregion

        #region Public Properties
        public ReadOnlyReactiveProperty<ProgramState> State => _state;
        public IReadOnlyList<ProgramExportedComponent> Components => _components;
        public IReadOnlyList<ProgramSave> Programs => _programs;
        public ProgramSave SelectedProgram { get; private set; }
        public ProgramExecutionContext ExecutionContext => _executionContext;
        #endregion

        #region Public Events
        public readonly Subject<IReadOnlyList<ProgramSave>> OnProgramListChanged = new();
        public readonly Subject<(ProgramSave program, ProgramState state)> OnProgramStateRequested = new();
        public readonly Subject<IReadOnlyList<ProgramExportedComponent>> OnComponentListChanged = new();
        public readonly Subject<(ProgramSave program, ProgramNode node)> OnNodeAdded = new();
        public readonly Subject<(ProgramSave program, ProgramNode node)> OnNodeRemoved = new();
        public readonly Subject<ProgramSave> OnNodesReordered = new();
        public readonly Subject<ProgramSave> OnNodesCleared = new();
        public readonly Subject<ProgramSave> OnSelectedProgramChanged = new();
        #endregion

        #region Extension
        protected override UniTask OnInitializeAsync()
        {
            _state.Value = ProgramState.Stopped;
            return UniTask.CompletedTask;
        }

        protected override void OnCleanup()
        {
            DisposeExecutionContext();
            UnsubscribeAllPrograms();
            foreach (var program in _programs)
                program.Free();
            _programs.Clear();
            _components.Clear();
            _state.Dispose();
            OnProgramListChanged.Dispose();
            OnProgramStateRequested.Dispose();
            OnComponentListChanged.Dispose();
            OnNodeAdded.Dispose();
            OnNodeRemoved.Dispose();
            OnNodesReordered.Dispose();
            OnNodesCleared.Dispose();
            OnSelectedProgramChanged.Dispose();
        }
        #endregion

        #region Exported Components
        public void AddToComponentList(IReadOnlyList<ProgramExportedComponent> components)
        {
            AssertInitialized();
            if (components == null) return;
            _components.AddRange(components);
            OnComponentListChanged.OnNext(_components);
        }

        public void SetComponentList(IReadOnlyList<ProgramExportedComponent> components)
        {
            AssertInitialized();
            _components.Clear();
            if (components != null)
                _components.AddRange(components);
            OnComponentListChanged.OnNext(_components);
        }

        public void RemoveFromComponentList(IReadOnlyList<ProgramExportedComponent> components)
        {
            AssertInitialized();
            if (components == null) return;
            foreach (var component in components)
                _components.Remove(component);
            OnComponentListChanged.OnNext(_components);
        }

        public void ClearComponentList()
        {
            AssertInitialized();
            _components.Clear();
            OnComponentListChanged.OnNext(_components);
        }
        #endregion

        #region Program Execution
        public void Play(ProgramSave program, int startPosition = 0)
        {
            AssertInitialized();
            if (_executionContext == null || _executionContext.IsCancelled)
            {
                DisposeExecutionContext();
                _executionContext = new ProgramExecutionContext();
            }
            _state.Value = ProgramState.Playing;
            RunProgramAsync(program, startPosition).Forget();
        }

        private async UniTask RunProgramAsync(ProgramSave program, int startPosition)
        {
            await program.ProgramGraph.StartExecution(_executionContext, startPosition);
            UpdateAggregateState();
        }

        public void Pause()
        {
            AssertInitialized();
            _executionContext?.Pause();
            UpdateAggregateState();
        }

        public void Resume()
        {
            AssertInitialized();
            _executionContext?.Resume();
            UpdateAggregateState();
        }

        public void Stop()
        {
            AssertInitialized();
            if (_executionContext == null) return;
            _executionContext.Cancel();
            DisposeExecutionContext();
            UpdateAggregateState();
        }

        public void RequestProgramState(ProgramSave program, ProgramState newState)
        {
            AssertInitialized();
            OnProgramStateRequested.OnNext((program, newState));
        }

        public void UpdateAggregateState()
        {
            if (_executionContext == null || _executionContext.IsCancelled)
            {
                _state.Value = ProgramState.Stopped;
                return;
            }

            if (_executionContext.IsPaused.CurrentValue)
            {
                _state.Value = ProgramState.Paused;
                return;
            }

            _state.Value = _executionContext.ActiveGraphCount > 0
                ? ProgramState.Playing
                : ProgramState.Stopped;
        }
        #endregion

        #region Program Management
        public void SelectProgram(ProgramSave program)
        {
            AssertInitialized();
            if (!_programs.Contains(program)) return;
            SelectedProgram = program;
            OnSelectedProgramChanged.OnNext(program);
        }

        public ProgramSave CreateNewProgram(string name)
        {
            AssertInitialized();
            var projectDir = GetCurrentProjectDirectoryOrThrow();

            var id = Guid.NewGuid().ToString();
            var programDir = Path.Combine(projectDir, PROGRAMS_FOLDER, id);
            Directory.CreateDirectory(programDir);

            var now = DateTime.UtcNow;
            var program = new ProgramSave(programDir)
            {
                Id = id,
                Name = name,
                CreatedAt = now,
                LastModifiedAt = now
            };
            program.Initialize(new ProgramGraph(), true);
            program.Save();

            SubscribeToProgramEvents(program);
            _programs.Add(program);
            OnProgramListChanged.OnNext(_programs);
            return program;
        }

        public bool DeleteProgram(ProgramSave program)
        {
            AssertInitialized();
            int index = _programs.IndexOf(program);
            if (index < 0) return false;

            UnsubscribeProgramEvents(index);
            _programs.RemoveAt(index);
            program.Free();

            if (SelectedProgram == program)
            {
                SelectedProgram = _programs.Count > 0 ? _programs[0] : null;
                OnSelectedProgramChanged.OnNext(SelectedProgram);
            }

            OnProgramListChanged.OnNext(_programs);
            return true;
        }

        public void LoadPrograms()
        {
            AssertInitialized();
            ClearAllPrograms();

            var projectDir = GetCurrentProjectDirectoryOrThrow();
            var programsRoot = Path.Combine(projectDir, PROGRAMS_FOLDER);
            if (!Directory.Exists(programsRoot)) return;

            foreach (var dir in Directory.GetDirectories(programsRoot))
            {
                var program = new ProgramSave(dir);
                if (!program.Load()) continue;

                program.Initialize(new ProgramGraph(), false);
                SubscribeToProgramEvents(program);
                _programs.Add(program);
            }

            OnProgramListChanged.OnNext(_programs);
        }

        public void SaveAllPrograms()
        {
            AssertInitialized();
            foreach (ProgramSave program in _programs)
            {
                if (program.IsDirty)
                {
                    Debug.Log($"Saving program: {program.Name}");
                    program.Save();
                    program.MarkClean();
                }
            }
        }

        public void ClearAllPrograms()
        {
            UnsubscribeAllPrograms();
            foreach (var program in _programs)
                program.Free();
            _programs.Clear();
            SelectedProgram = null;
        }
        #endregion

        #region Private Methods
        private void SubscribeToProgramEvents(ProgramSave program)
        {
            var disposable = new CompositeDisposable
            {
                program.OnNodeAdded.Subscribe(node => OnNodeAdded.OnNext((program, node))),
                program.OnNodeRemoved.Subscribe(node => OnNodeRemoved.OnNext((program, node))),
                program.OnNodesReordered.Subscribe(_ => OnNodesReordered.OnNext(program)),
                program.OnNodesCleared.Subscribe(_ => OnNodesCleared.OnNext(program))
            };
            _programSubscriptions.Add(disposable);
        }

        private void UnsubscribeProgramEvents(int index)
        {
            if (index < _programSubscriptions.Count)
            {
                _programSubscriptions[index].Dispose();
                _programSubscriptions.RemoveAt(index);
            }
        }

        private void UnsubscribeAllPrograms()
        {
            foreach (var sub in _programSubscriptions)
                sub.Dispose();
            _programSubscriptions.Clear();
        }

        private void DisposeExecutionContext()
        {
            _executionContext?.Dispose();
            _executionContext = null;
        }

        private string GetCurrentProjectDirectoryOrThrow()
        {
            var project = AppPersistentData.Project.CurrentProject.CurrentValue;
            if (project == null)
                throw new InvalidOperationException("No project is currently open.");
            return project.DirectoryPath;
        }
        #endregion
    }

    public partial class AppPersistentData : MonoBehaviour
    {
        [SerializeField] private Program _program;
        public static Program Program => Instance ? Instance._program : null;
    }
}
