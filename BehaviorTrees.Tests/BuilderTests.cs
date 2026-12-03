// Copyright(c) 2015 Eugeny Novikov. Code under MIT license.

using BehaviorTrees;
using BehaviorTrees.Collections;
using BehaviorTrees.Engine;
using Xunit;

namespace BehaviorTrees.Tests;

public class BehaviorTreeBuilderTests
{
	[Fact]
	public void BeginEndSequence_BuildsNestedStructure()
	{
		var builder = new BehaviorTreeBuilder(new Sequence());
		builder.BeginSequence();
		builder.Add(new SucceedAction());
		builder.EndSequence();

		var root = builder.Node!;
		Assert.Single(root.Nodes);
		Assert.IsType<Sequence>(root.Nodes[0]);
		Assert.Single(root.Nodes[0]!.Nodes);
	}

	[Fact]
	public void NestedComposites_HaveCorrectParents()
	{
		var builder = new BehaviorTreeBuilder(new Sequence());
		builder.BeginSequence();
		var inner = builder.Node!;
		builder.BeginSequence();
		var leaf = builder.Add(new SucceedAction());
		builder.EndSequence();
		builder.EndSequence();

		// root(0) -> inner sequence(1) -> leaf(2) inside the second nested sequence:
		// BeginSequence descends one more level, so the leaf sits at depth 3
		Assert.NotNull(leaf.Parent);
		Assert.Equal(3, leaf.Depth);
		Assert.IsType<Sequence>(leaf.Parent);
	}

	[Fact]
	public void Remove_RemovesNodeFromTree()
	{
		var builder = new BehaviorTreeBuilder(new Sequence());
		var action = builder.Add(new SucceedAction());
		builder.Remove(action);

		Assert.Empty(builder.Node!.Nodes);
	}
}

public class TreeBuilderTests
{
	[Fact]
	public void AddWithChildAndUp_BuildsExpectedStructure()
	{
		var root = new TreeBuilder<Node>(new Sequence())
			.AddWithChild(new Selector())
				.Add(new SucceedAction())
				.Add(new FailAction())
			.Up()
			.ToTree();
		Assert.IsType<Sequence>(root);
		Assert.Single(root.Nodes);
		var selector = Assert.IsType<Selector>(root.Nodes[0]);
		Assert.Equal(2, selector.Nodes.Count);
	}

	[Fact]
	public void ToTree_ReturnsSameRootInstance()
	{
		var builder = new TreeBuilder<Node>(new Sequence());
		var tree = builder.ToTree();

		Assert.Same(builder.ToTree(), tree);
	}
}

public class TreeNodeTests
{
	[Fact]
	public void Detach_MakesNodeRoot()
	{
		var root = new Sequence();
		var child = new SucceedAction();
		root.Nodes.Add(child);

		child.Detach();

		Assert.Empty(root.Nodes);
		Assert.True(child.IsRoot);
		Assert.NotSame(root.Root, child.Root);
	}

	[Fact]
	public void Enumerator_WalksBreadthFirst()
	{
		var root = new Sequence();
		var a = new SucceedAction();
		var b = new FailAction();
		root.Nodes.Add(a);
		root.Nodes.Add(b);
		var c = new SucceedAction();
		a.Nodes.Add(c);

		var visited = root.ToList();

		Assert.Same(root, visited[0]);
		Assert.Same(a, visited[1]);
		Assert.Same(b, visited[2]);
		Assert.Same(c, visited[3]);
	}

	[Fact]
	public void Find_ReturnsFirstMatchingNode()
	{
		var root = new Sequence();
		var b = new FailAction();
		root.Nodes.Add(b);

		var found = root.Find(n => n is FailAction);

		Assert.Same(b, found);
	}
}
