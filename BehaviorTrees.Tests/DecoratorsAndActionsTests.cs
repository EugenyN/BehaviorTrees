// Copyright(c) 2015 Eugeny Novikov. Code under MIT license.

using BehaviorTrees;
using BehaviorTrees.Engine;
using Xunit;

namespace BehaviorTrees.Tests;

public class DecoratorTests
{
	[Fact]
	public void ForceSuccess_ChildFails_ReturnsSuccess()
	{
		var child = new ScriptedAction(ExecutingStatus.Failure);
		var decorator = new ForceSuccess(child);

		Assert.Equal(ExecutingStatus.Success, decorator.Execute());
		Assert.Single(child.Log);
	}

	[Fact]
	public void ForceFailure_ChildSucceeds_ReturnsFailure()
	{
		var child = new ScriptedAction(ExecutingStatus.Success);
		var decorator = new ForceFailure(child);

		Assert.Equal(ExecutingStatus.Failure, decorator.Execute());
		Assert.Single(child.Log);
	}

	[Fact]
	public void Deactivator_ReturnsStatusWithoutExecutingChild()
	{
		var child = new ScriptedAction(ExecutingStatus.Success);
		var decorator = new Deactivator(child) { Status = ExecutingStatus.Failure };

		Assert.Equal(ExecutingStatus.Failure, decorator.Execute());
		Assert.Empty(child.Log);
	}

	[Fact]
	public void Limiter_ExecutesChildLimitedTimes()
	{
		var child = new ScriptedAction(ExecutingStatus.Running, ExecutingStatus.Running, ExecutingStatus.Success);
		var decorator = new Limiter(3, child);

		var status = NestedTreeTests.RunToCompletion(decorator);

		Assert.Equal(ExecutingStatus.Success, status);
		Assert.Equal(3, child.Log.Count);
	}

	[Fact]
	public void Repeater_ExecutesChildAmountTimes()
	{
		var child = new ScriptedAction(ExecutingStatus.Success);
		var decorator = new Repeater(3, child);

		// each tick runs the child once; Repeater returns Running between iterations
		var status = NestedTreeTests.RunToCompletion(decorator);

		Assert.Equal(ExecutingStatus.Success, status);
		Assert.Equal(3, child.Log.Count);
	}

	[Fact]
	public void Repeater_ChildFails_ReturnsFailure()
	{
		var child = new ScriptedAction(ExecutingStatus.Success, ExecutingStatus.Failure);
		var decorator = new Repeater(5, child);

		Assert.Equal(ExecutingStatus.Running, decorator.Execute());
		Assert.Equal(ExecutingStatus.Failure, decorator.Execute());
		Assert.Equal(2, child.Log.Count);
	}

	[Fact]
	public void RepeatAlways_ReturnsRunning()
	{
		var child = new ScriptedAction(ExecutingStatus.Success);
		var decorator = new RepeatAlways(child);

		Assert.Equal(ExecutingStatus.Running, decorator.Execute());
		Assert.Equal(ExecutingStatus.Running, decorator.Execute());
		Assert.Equal(2, child.Log.Count);
	}

	[Fact]
	public void Delay_DoesNotExecuteChildBeforeTime()
	{
		var child = new ScriptedAction(ExecutingStatus.Success);
		var decorator = new Delay(60, child);

		Assert.Equal(ExecutingStatus.Running, decorator.Execute());
		Assert.Empty(child.Log);
	}

	[Fact]
	public void Delay_ZeroSeconds_ExecutesChildImmediately()
	{
		var child = new ScriptedAction(ExecutingStatus.Success);
		var decorator = new Delay(0, child);

		Assert.Equal(ExecutingStatus.Success, decorator.Execute());
		Assert.Single(child.Log);
	}

	[Fact]
	public void Loop_ExecutesChildCountTimes()
	{
		var child = new ScriptedAction(ExecutingStatus.Success);
		var decorator = new Loop(3, child);

		var status = NestedTreeTests.RunToCompletion(decorator);

		Assert.Equal(ExecutingStatus.Success, status);
		Assert.Equal(3, child.Log.Count);
	}
}

public class ActionTests
{
	[Fact]
	public void SucceedAction_AlwaysSuccess()
	{
		var action = new SucceedAction();
		Assert.Equal(ExecutingStatus.Success, action.Execute());
	}

	[Fact]
	public void FailAction_AlwaysFailure()
	{
		var action = new FailAction();
		Assert.Equal(ExecutingStatus.Failure, action.Execute());
	}

	[Fact]
	public void SucceedAfterAction_FailsThenSucceeds()
	{
		var action = new SucceedAfterAction { After = 2 };
		Assert.Equal(ExecutingStatus.Running, action.Execute());
		Assert.Equal(ExecutingStatus.Running, action.Execute());
		Assert.Equal(ExecutingStatus.Success, action.Execute());
	}

	[Fact]
	public void FailAfterAction_SucceedsThenFails()
	{
		var action = new FailAfterAction { After = 1 };
		Assert.Equal(ExecutingStatus.Running, action.Execute());
		Assert.Equal(ExecutingStatus.Failure, action.Execute());
	}

	[Fact]
	public void DelegateAction_CallsDelegateWithOwner()
	{
		var entity = new Entity("Hero");
		Entity? received = null;
		var action = new DelegateAction(e =>
		{
			received = e;
			return ExecutingStatus.Success;
		});

		action.Owner = entity;

		Assert.Equal(ExecutingStatus.Success, action.Execute());
		Assert.Same(entity, received);
	}
}

public class ConditionTests
{
	[Fact]
	public void DelegateCondition_True_Instant_ReturnsSuccess()
	{
		var entity = new Entity("Hero");
		var condition = new DelegateCondition(e => true, isInstant: true);
		condition.Owner = entity;

		Assert.Equal(ExecutingStatus.Success, condition.Execute());
	}

	[Fact]
	public void DelegateCondition_False_ReturnsFailure()
	{
		var entity = new Entity("Hero");
		var condition = new DelegateCondition(e => false);
		condition.Owner = entity;

		Assert.Equal(ExecutingStatus.Failure, condition.Execute());
	}

	[Fact]
	public void DelegateCondition_True_NotInstant_ReturnsRunning()
	{
		var entity = new Entity("Hero");
		var condition = new DelegateCondition(e => true, isInstant: false);
		condition.Owner = entity;

		Assert.Equal(ExecutingStatus.Running, condition.Execute());
	}
}
