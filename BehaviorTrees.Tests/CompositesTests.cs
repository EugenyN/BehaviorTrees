// Copyright(c) 2015 Eugeny Novikov. Code under MIT license.

using BehaviorTrees;
using BehaviorTrees.Engine;
using Xunit;

namespace BehaviorTrees.Tests;

/// <summary>
/// Model note: one Execute() call = one engine tick. The engine loops Execute()
/// until the root returns a status other than Running.
/// </summary>
public class SequenceTests
{
	[Fact]
	public void Execute_AllChildrenSucceed_ReturnsSuccess()
	{
		var a1 = new ScriptedAction(ExecutingStatus.Success);
		var a2 = new ScriptedAction(ExecutingStatus.Success);
		var seq = new Sequence();
		seq.Nodes.Add(a1);
		seq.Nodes.Add(a2);

		var status = NestedTreeTests.RunToCompletion(seq);

		Assert.Equal(ExecutingStatus.Success, status);
		Assert.Single(a1.Log);
		Assert.Single(a2.Log);
	}

	[Fact]
	public void Execute_FirstChildFails_SecondNotExecuted()
	{
		var a1 = new ScriptedAction(ExecutingStatus.Failure);
		var a2 = new ScriptedAction(ExecutingStatus.Success);
		var seq = new Sequence();
		seq.Nodes.Add(a1);
		seq.Nodes.Add(a2);

		Assert.Equal(ExecutingStatus.Failure, seq.Execute());
		Assert.Single(a1.Log);
		Assert.Empty(a2.Log);
	}

	[Fact]
	public void Execute_ChildRunning_ResumesFromSameChild()
	{
		var a1 = new ScriptedAction(ExecutingStatus.Running, ExecutingStatus.Success);
		var a2 = new ScriptedAction(ExecutingStatus.Success);
		var seq = new Sequence();
		seq.Nodes.Add(a1);
		seq.Nodes.Add(a2);

		// tick 1: a1 running
		Assert.Equal(ExecutingStatus.Running, seq.Execute());
		Assert.Single(a1.Log);
		Assert.Empty(a2.Log);

		// tick 2: resumes from a1, not from the start
		Assert.Equal(ExecutingStatus.Running, seq.Execute());
		Assert.Equal(2, a1.Log.Count);
		Assert.Empty(a2.Log);

		// tick 3: a1 done, a2 runs and completes
		Assert.Equal(ExecutingStatus.Success, seq.Execute());
		Assert.Single(a2.Log);
	}

	[Fact]
	public void Execute_Empty_ReturnsSuccess()
	{
		var seq = new Sequence();
		Assert.Equal(ExecutingStatus.Success, seq.Execute());
	}

	[Fact]
	public void Execute_Completed_RestartsFromFirstChild()
	{
		var a1 = new ScriptedAction(ExecutingStatus.Success);
		var a2 = new ScriptedAction(ExecutingStatus.Success);
		var seq = new Sequence();
		seq.Nodes.Add(a1);
		seq.Nodes.Add(a2);

		Assert.Equal(ExecutingStatus.Success, NestedTreeTests.RunToCompletion(seq));
		Assert.Equal(ExecutingStatus.Success, NestedTreeTests.RunToCompletion(seq));
		Assert.Equal(2, a1.Log.Count);
		Assert.Equal(2, a2.Log.Count);
	}
}

public class SelectorTests
{
	[Fact]
	public void Execute_FirstChildSucceeds_RestNotExecuted()
	{
		var a1 = new ScriptedAction(ExecutingStatus.Success);
		var a2 = new ScriptedAction(ExecutingStatus.Success);
		var sel = new Selector();
		sel.Nodes.Add(a1);
		sel.Nodes.Add(a2);

		Assert.Equal(ExecutingStatus.Success, sel.Execute());
		Assert.Single(a1.Log);
		Assert.Empty(a2.Log);
	}

	[Fact]
	public void Execute_AllChildrenFail_ReturnsFailure()
	{
		var a1 = new ScriptedAction(ExecutingStatus.Failure);
		var a2 = new ScriptedAction(ExecutingStatus.Failure);
		var sel = new Selector();
		sel.Nodes.Add(a1);
		sel.Nodes.Add(a2);

		// tick 1: a1 fails, more children remain -> Running
		Assert.Equal(ExecutingStatus.Running, sel.Execute());
		// tick 2: a2 fails, all children exhausted -> Failure
		Assert.Equal(ExecutingStatus.Failure, sel.Execute());
		Assert.Single(a1.Log);
		Assert.Single(a2.Log);
	}

	[Fact]
	public void Execute_ChildRunning_ReturnsRunning()
	{
		var a1 = new ScriptedAction(ExecutingStatus.Failure);
		var a2 = new ScriptedAction(ExecutingStatus.Running);
		var sel = new Selector();
		sel.Nodes.Add(a1);
		sel.Nodes.Add(a2);

		// tick 1: a1 fails -> Running; a2 runs on the next tick
		Assert.Equal(ExecutingStatus.Running, sel.Execute());
		Assert.Single(a1.Log);
		Assert.Empty(a2.Log);

		// tick 2: a2 running
		Assert.Equal(ExecutingStatus.Running, sel.Execute());
		Assert.Single(a2.Log);
	}

	[Fact]
	public void Execute_ChildFails_NextTickTriesNextChild()
	{
		var a1 = new ScriptedAction(ExecutingStatus.Failure);
		var a2 = new ScriptedAction(ExecutingStatus.Success);
		var sel = new Selector();
		sel.Nodes.Add(a1);
		sel.Nodes.Add(a2);

		// tick 1: a1 fails, more children remain -> Running
		Assert.Equal(ExecutingStatus.Running, sel.Execute());
		// tick 2: a2 succeeds -> Success
		Assert.Equal(ExecutingStatus.Success, sel.Execute());
		Assert.Single(a1.Log);
		Assert.Single(a2.Log);
	}

	[Fact]
	public void Execute_Empty_ReturnsFailure()
	{
		var sel = new Selector();
		Assert.Equal(ExecutingStatus.Failure, sel.Execute());
	}
}

public class ParallelTests
{
	[Fact]
	public void Execute_AllPolicy_WaitsForAllChildren()
	{
		var a1 = new ScriptedAction(ExecutingStatus.Running);
		var a2 = new ScriptedAction(ExecutingStatus.Running);
		var par = new Parallel(SuccessPolicy.All);
		par.Nodes.Add(a1);
		par.Nodes.Add(a2);

		// one tick executes both children
		Assert.Equal(ExecutingStatus.Running, par.Execute());
		Assert.Single(a1.Log);
		Assert.Single(a2.Log);

		a1.SetScript(ExecutingStatus.Success);
		a2.SetScript(ExecutingStatus.Success);
		Assert.Equal(ExecutingStatus.Success, par.Execute());
	}

	[Fact]
	public void Execute_OnePolicy_AnyChildSuccessCompletes()
	{
		var a1 = new ScriptedAction(ExecutingStatus.Running);
		var a2 = new ScriptedAction(ExecutingStatus.Running);
		var par = new Parallel(SuccessPolicy.One);
		par.Nodes.Add(a1);
		par.Nodes.Add(a2);

		Assert.Equal(ExecutingStatus.Running, par.Execute());

		a2.SetScript(ExecutingStatus.Success);
		Assert.Equal(ExecutingStatus.Success, par.Execute());
	}

	[Fact]
	public void Execute_FirstPolicy_FirstChildSuccessCompletes()
	{
		var a1 = new ScriptedAction(ExecutingStatus.Running);
		var a2 = new ScriptedAction(ExecutingStatus.Running);
		var par = new Parallel(SuccessPolicy.First);
		par.Nodes.Add(a1);
		par.Nodes.Add(a2);

		Assert.Equal(ExecutingStatus.Running, par.Execute());

		a1.SetScript(ExecutingStatus.Success);
		a2.SetScript(ExecutingStatus.Running);
		Assert.Equal(ExecutingStatus.Success, par.Execute());
	}

	[Fact]
	public void Execute_AnyChildFails_ReturnsFailure()
	{
		var a1 = new ScriptedAction(ExecutingStatus.Running);
		var a2 = new ScriptedAction(ExecutingStatus.Failure);
		var par = new Parallel(SuccessPolicy.All);
		par.Nodes.Add(a1);
		par.Nodes.Add(a2);

		Assert.Equal(ExecutingStatus.Failure, par.Execute());
	}
}

public class NestedTreeTests
{
	[Fact]
	public void Sequence_WithNestedSelector_ExecutesFullTree()
	{
		// root seq(f1, sel(f2, s)); f1: Running then Success; f2: always Failure; s: Success
		var f1 = new ScriptedAction(ExecutingStatus.Running, ExecutingStatus.Success);
		var f2 = new ScriptedAction(ExecutingStatus.Failure);
		var s = new ScriptedAction(ExecutingStatus.Success);
		var seq = new Sequence();
		seq.Nodes.Add(f1);
		var sel = new Selector();
		sel.Nodes.Add(f2);
		sel.Nodes.Add(s);
		seq.Nodes.Add(sel);

		var root = new Sequence();
		root.Nodes.Add(seq);

		var status = NestedTreeTests.RunToCompletion(root);

		Assert.Equal(ExecutingStatus.Success, status);
		Assert.Equal(2, f1.Log.Count);
		Assert.Single(f2.Log);
		Assert.Single(s.Log);
	}

	/// <summary>
	/// Runs ticks until the tree returns a status other than Running (with a safety cap).
	/// </summary>
	internal static ExecutingStatus RunToCompletion(Node root, int maxTicks = 100)
	{
		for (int i = 0; i < maxTicks; i++)
		{
			var status = root.Execute();
			if (status != ExecutingStatus.Running)
				return status;
		}

		throw new InvalidOperationException("Tree did not complete within the tick budget.");
	}
}
