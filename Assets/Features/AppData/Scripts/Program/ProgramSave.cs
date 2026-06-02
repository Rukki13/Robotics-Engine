using System;
using System.IO;
using Newtonsoft.Json;
using R3;

namespace TruOS.Features.AppData
{
    [Serializable]
    public class ProgramSave : SaveData
    {
        [Searchable] public string Id;
        [Searchable] public string Name;
        public DateTime CreatedAt;
        public DateTime LastModifiedAt;

        [JsonIgnore] public ProgramGraph ProgramGraph { get; private set; }
        [JsonIgnore] private readonly ReactiveProperty<bool> _isDirty = new(false);
        [JsonIgnore] public ReadOnlyReactiveProperty<bool> IsDirtyChanged => _isDirty;

        [JsonIgnore] public readonly Subject<ProgramNode> OnNodeAdded = new();
        [JsonIgnore] public readonly Subject<ProgramNode> OnNodeRemoved = new();
        [JsonIgnore] public readonly Subject<Unit> OnNodesReordered = new();
        [JsonIgnore] public readonly Subject<Unit> OnNodesCleared = new();

        public ProgramSave(string directoryPath)
            : base(Path.Combine(directoryPath, "program.json"))
        {
        }

        public void Initialize(ProgramGraph programGraph, bool isDirty)
        {
            ProgramGraph = programGraph;
            IsDirty = isDirty;
            _isDirty.Value = isDirty;
        }

        public void MarkDirty()
        {
            IsDirty = true;
            _isDirty.Value = true;
            LastModifiedAt = DateTime.UtcNow;
        }

        public void MarkClean()
        {
            IsDirty = false;
            _isDirty.Value = false;
        }

        public void Free()
        {
            _isDirty.Dispose();
            OnNodeAdded.Dispose();
            OnNodeRemoved.Dispose();
            OnNodesReordered.Dispose();
            OnNodesCleared.Dispose();
        }

        public ProgramNode_CallMethod AddCallMethodNode(ProgramExportedMethod exportedMethod)
        {
            var node = new ProgramNode_CallMethod(exportedMethod);
            if (!ProgramGraph.TryAddNode(node))
                return null;
            MarkDirty();
            OnNodeAdded.OnNext(node);
            return node;
        }

        public ProgramNode_If AddIfNode()
        {
            var node = new ProgramNode_If();
            if (!ProgramGraph.TryAddNode(node))
                return null;
            MarkDirty();
            OnNodeAdded.OnNext(node);
            return node;
        }

        public ProgramNode_AssignField AddAssignFieldNode(IProgramField field)
        {
            var node = new ProgramNode_AssignField { Field = field };
            if (!ProgramGraph.TryAddNode(node))
                return null;
            MarkDirty();
            OnNodeAdded.OnNext(node);
            return node;
        }

        public bool RemoveNode(ProgramNode node)
        {
            if (!ProgramGraph.TryRemoveNode(node))
                return false;
            MarkDirty();
            OnNodeRemoved.OnNext(node);
            return true;
        }

        public bool MoveNode(int fromPosition, int toPosition)
        {
            if (!ProgramGraph.TryMoveNode(fromPosition, toPosition))
                return false;
            MarkDirty();
            OnNodesReordered.OnNext(Unit.Default);
            return true;
        }

        public void ClearNodes()
        {
            ProgramGraph.ClearNodes();
            MarkDirty();
            OnNodesCleared.OnNext(Unit.Default);
        }
    }
}
