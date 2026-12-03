// Copyright(c) 2015 Eugeny Novikov. Code under MIT license.

using BehaviorTrees;
using BehaviorTrees.Engine;

namespace BehaviorTrees.Tests;

/// <summary>
/// Test double: returns a scripted sequence of statuses and records execution order.
/// </summary>
public class ScriptedAction : Node
{
	private readonly Queue<ExecutingStatus> _script = new();
	public List<string> Log { get; } = new();
	private static int _nextId;
	public int Id { get; }

	public ScriptedAction(params ExecutingStatus[] statuses)
	{
		Id = _nextId++;
		foreach (var s in statuses)
			_script.Enqueue(s);
	}

	/// <summary>
	/// Status returned by every execution (default Success when script runs out).
	/// </summary>
	public void SetScript(params ExecutingStatus[] statuses)
	{
		_script.Clear();
		foreach (var s in statuses)
			_script.Enqueue(s);
	}

	protected override ExecutingStatus OnExecuted()
	{
		Log.Add(Owner?.Name ?? "no-owner");
		return _script.Count > 0 ? _script.Dequeue() : ExecutingStatus.Success;
	}
}
