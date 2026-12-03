// Copyright(c) 2015 Eugeny Novikov. Code under MIT license.

using BehaviorTrees;
using BehaviorTrees.Engine;
using Newtonsoft.Json;
using Xunit;

namespace BehaviorTrees.Tests;

public class BtScriptSerializationTests : IDisposable
{
	private readonly string _tempDir;

	public BtScriptSerializationTests()
	{
		_tempDir = Path.Combine(Path.GetTempPath(), "bts_tests_" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(_tempDir);
	}

	public void Dispose()
	{
		Directory.Delete(_tempDir, recursive: true);
	}

	[Fact]
	public void SaveLoad_Roundtrip_PreservesTypesAndStructure()
	{
		var root = new Sequence();
		var fail = new FailAction();
		var repeater = new Repeater(4, fail);
		var selector = new Selector();
		var succeed = new SucceedAction();
		selector.Nodes.Add(succeed);
		selector.Nodes.Add(repeater);
		root.Nodes.Add(selector);

		var script = new BTScript("test", root);
		string path = Path.Combine(_tempDir, "test.btree");
		script.Save(path);

		var loaded = BTScript.Load(path);

		var loadedRoot = Assert.IsType<Sequence>(loaded.BehaviorTree);
		var loadedSelector = Assert.IsType<Selector>(loadedRoot.Nodes[0]);
		Assert.Equal(2, loadedSelector.Nodes.Count);
		Assert.IsType<SucceedAction>(loadedSelector.Nodes[0]);
		var loadedRepeater = Assert.IsType<Repeater>(loadedSelector.Nodes[1]);
		Assert.Equal(4, loadedRepeater.Amount);
		Assert.IsType<FailAction>(loadedRepeater.Nodes[0]);
	}

	[Fact]
	public void SaveLoad_Roundtrip_LoadedTreeIsExecutable()
	{
		var root = new Sequence();
		var selector = new Selector();
		selector.Nodes.Add(new FailAction());
		selector.Nodes.Add(new SucceedAction());
		root.Nodes.Add(selector);

		var script = new BTScript("test", root);
		string path = Path.Combine(_tempDir, "exec.btree");
		script.Save(path);

		var loaded = BTScript.Load(path);

		var status = NestedTreeTests.RunToCompletion(loaded.BehaviorTree);
		Assert.Equal(ExecutingStatus.Success, status);
	}

	[Fact]
	public void Save_SetsSavedAndFileName()
	{
		var script = new BTScript("test", new SucceedAction());
		string path = Path.Combine(_tempDir, "meta.btree");

		script.Save(path);

		Assert.True(script.Saved);
		Assert.Equal(path, script.FileName);
	}
}

public class EntityTests
{
	private class TestComponent : Component
	{
	}

	[Fact]
	public void AddGetComponent_Roundtrip()
	{
		var entity = new Entity("Hero");
		var added = entity.AddComponent(new TestComponent());

		Assert.Same(added, entity.GetComponent<TestComponent>());
		Assert.Same(entity, added.Owner);
	}

	[Fact]
	public void GetComponent_Missing_ReturnsNull()
	{
		var entity = new Entity("Hero");
		Assert.Null(entity.GetComponent<TestComponent>());
	}

	[Fact]
	public void RemoveComponent_DetachesOwner()
	{
		var entity = new Entity("Hero");
		var component = entity.AddComponent(new TestComponent());

		Assert.True(entity.RemoveComponent<TestComponent>());
		Assert.Null(component.Owner);
		Assert.Null(entity.GetComponent<TestComponent>());
	}

	[Fact]
	public void Clone_ProducesIndependentCopy()
	{
		var entity = new Entity("Hero");
		entity.AddComponent(new TestComponent { Name = "comp" });

		var clone = entity.Clone<Entity>();

		Assert.NotSame(entity, clone);
		Assert.Equal("Hero", clone.Name);
		Assert.NotNull(clone.GetComponent<TestComponent>());
		Assert.NotSame(entity.GetComponent<TestComponent>(), clone.GetComponent<TestComponent>());
	}
}

public class NodeLifecycleTests
{
	[Fact]
	public void Execute_DeactivatesAfterCompletion()
	{
		var node = new SucceedAction();
		bool deactivated = false;

		node.Execute();

		// after completion IsActive is false again; OnDeactivated ran
		Assert.False(node.IsActive);

		var tracked = new TrackingAction();
		tracked.Deactivated += () => deactivated = true;
		tracked.Execute();
		Assert.True(deactivated);
	}

	[Fact]
	public void Execute_Running_KeepsNodeActive()
	{
		var action = new SucceedAfterAction { After = 2 };

		Assert.Equal(ExecutingStatus.Running, action.Execute());
		Assert.True(action.IsActive);
	}

	[Fact]
	public void Owner_PropagatesToChildren()
	{
		var entity = new Entity("Hero");
		var root = new Sequence();
		var child = new SucceedAction();
		var grandChild = new ScriptedAction();
		child.Nodes.Add(grandChild);
		root.Nodes.Add(child);

		root.Owner = entity;

		Assert.Same(entity, child.Owner);
		Assert.Same(entity, grandChild.Owner);
	}

	[Fact]
	public void DelegateAction_WithoutOwner_Throws()
	{
		var action = new DelegateAction(e => ExecutingStatus.Success);

		Assert.Throws<InvalidOperationException>(() => action.Execute());
	}

	private class TrackingAction : Node
	{
		public event Action? Deactivated;

		protected override void OnDeactivated()
		{
			base.OnDeactivated();
			Deactivated?.Invoke();
		}
	}
}
