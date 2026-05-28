using System;
using Cysharp.Threading.Tasks;

namespace TruOS.Features.AppData
{
    public class ProgramNode_If : ProgramNode
    {
        public IProgramValueSource Left { get; set; }
        public IProgramValueSource Right { get; set; }
        public ComparisonOperator Operator { get; set; }
        public ProgramNode TrueBranch { get; set; }
        public ProgramNode FalseBranch { get; set; }

        protected override async UniTask<ExecutionResult> OnExecute(ProgramExecutionContext context)
        {
            if (Left == null)
            {
                CurrentState = State.Failed;
                return new ExecutionResult(false, null, "Left side of condition is not set");
            }
            if (Right == null)
            {
                CurrentState = State.Failed;
                return new ExecutionResult(false, null, "Right side of condition is not set");
            }

            CurrentState = State.Running;
            var leftValue = await Left.Resolve(context);
            CancellationToken.ThrowIfCancellationRequested();
            var rightValue = await Right.Resolve(context);
            CancellationToken.ThrowIfCancellationRequested();

            bool result = Compare(leftValue, rightValue);
            CurrentState = State.Completed;
            return new ExecutionResult(true, result ? TrueBranch : FalseBranch);
        }

        private bool Compare(object left, object right)
        {
            if (left is IComparable comparable && right != null)
            {
                try
                {
                    var converted = Convert.ChangeType(right, left.GetType());
                    int cmp = comparable.CompareTo(converted);
                    return Operator switch
                    {
                        ComparisonOperator.Equals => cmp == 0,
                        ComparisonOperator.NotEquals => cmp != 0,
                        ComparisonOperator.GreaterThan => cmp > 0,
                        ComparisonOperator.LessThan => cmp < 0,
                        ComparisonOperator.GreaterThanOrEqual => cmp >= 0,
                        ComparisonOperator.LessThanOrEqual => cmp <= 0,
                        _ => false
                    };
                }
                catch (Exception) { }
            }

            return Operator == ComparisonOperator.Equals
                ? Equals(left, right)
                : !Equals(left, right);
        }
    }

    public enum ComparisonOperator
    {
        Equals,
        NotEquals,
        GreaterThan,
        LessThan,
        GreaterThanOrEqual,
        LessThanOrEqual
    }
}
