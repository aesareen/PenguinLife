using System;
using System.Collections.Generic;

namespace PenguinLife.IceFishing
{
    /// <summary>
    /// Small, generic binary decision tree. Every node returns a TResult.
    /// Branch nodes ask a yes/no question about the context; leaf nodes return an answer.
    /// The optional trace list records the path taken so it can be shown on screen.
    /// </summary>
    public abstract class DecisionNode<TContext, TResult>
    {
        public abstract TResult Decide(TContext ctx, List<string> trace = null);
    }

    public sealed class DecisionBranch<TContext, TResult> : DecisionNode<TContext, TResult>
    {
        readonly string question;
        readonly Func<TContext, bool> test;
        readonly DecisionNode<TContext, TResult> yes;
        readonly DecisionNode<TContext, TResult> no;

        public DecisionBranch(string question, Func<TContext, bool> test,
                              DecisionNode<TContext, TResult> yes, DecisionNode<TContext, TResult> no)
        {
            this.question = question;
            this.test = test;
            this.yes = yes;
            this.no = no;
        }

        public override TResult Decide(TContext ctx, List<string> trace = null)
        {
            bool answer = test(ctx);
            if (trace != null) trace.Add(question + (answer ? " Y" : " N"));
            return (answer ? yes : no).Decide(ctx, trace);
        }
    }

    public sealed class DecisionLeaf<TContext, TResult> : DecisionNode<TContext, TResult>
    {
        readonly TResult result;

        public DecisionLeaf(TResult result) { this.result = result; }

        public override TResult Decide(TContext ctx, List<string> trace = null)
        {
            if (trace != null) trace.Add("=> " + result);
            return result;
        }
    }
}
