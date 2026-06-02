using System;
using Cysharp.Threading.Tasks;

namespace TruOS.Features.AppData
{
    public class ProgramFieldValueSource : IProgramValueSource
    {
        public IProgramField Field { get; }
        public string DisplayName => Field.Name;
        public Type ValueType => Field.Type;

        public ProgramFieldValueSource(IProgramField field)
        {
            Field = field ?? throw new ArgumentNullException(nameof(field));
        }

        public UniTask<object> Resolve(ProgramExecutionContext context)
        {
            return UniTask.FromResult(Field.GetValue());
        }
    }
}
