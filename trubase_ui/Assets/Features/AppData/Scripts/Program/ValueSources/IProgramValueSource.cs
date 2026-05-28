using System;
using Cysharp.Threading.Tasks;

namespace TruOS.Features.AppData
{
    public interface IProgramValueSource
    {
        string DisplayName { get; }
        Type ValueType { get; }
        UniTask<object> Resolve(ProgramExecutionContext context);
    }
}
