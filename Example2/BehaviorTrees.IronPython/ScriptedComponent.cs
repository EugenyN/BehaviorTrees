// Copyright(c) 2015 Eugeny Novikov. Code under MIT license.

using Newtonsoft.Json;
using System.ComponentModel;
using System.Runtime.Serialization;

namespace BehaviorTrees.IronPython
{
	/// <summary>
	/// Stores a scripting engine specific context object (e.g. PythonObject) on the owner entity.
	/// </summary>
	[DataContract]
	public class ScriptedComponent : Engine.Component
	{
		object? _context;

		/// <summary>
		/// Script engine specific object. Runtime only, is not serialized.
		/// </summary>
		[Browsable(false)]
		[JsonIgnore]
		public object? Context
		{
			get { return _context; }
			set { _context = value; }
		}

		public ScriptedComponent()
		{
		}

		public ScriptedComponent(string name)
			: base(name)
		{
		}
	}
}
