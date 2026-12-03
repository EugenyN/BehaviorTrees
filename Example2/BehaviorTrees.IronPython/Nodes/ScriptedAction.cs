// Copyright(c) 2015 Eugeny Novikov. Code under MIT license.

using BehaviorTrees.Engine;
using System.ComponentModel;
using System.Runtime.Serialization;

namespace BehaviorTrees.IronPython
{
	/// <summary>
	/// Node that can perform some action.
	/// </summary>
	[DataContract]
	[BTNode("Script", "Action")]
	public class ScriptedAction : Node
	{
		string _action = string.Empty;
		CachedFunction? _fn;

		/// <summary>
		/// 
		/// </summary>
		[DataMember]
		[Editor("BehaviorTrees.IronPython.Editor.ScriptUITypeEditor, BehaviorTrees.IronPython.Editor",
			"System.Drawing.Design.UITypeEditor, System.Drawing")]
		public string Action
		{
			get { return _action; }
			set
			{
				if (_action == value)
					return;

				_action = value;
				_fn = new CachedFunction(_action, null, false);

				Root.SendValueChanged(this);
			}
		}

		/// <summary>
		/// 
		/// </summary>
		public override string NodeParameters
		{
			get { return _action; }
		}

		/// <summary>
		/// 
		/// </summary>
		/// <param name="action"></param>
		public ScriptedAction(string action)
		{
			Action = action;
		}

		/// <summary>
		/// 
		/// </summary>
		public ScriptedAction()
		{
			Action = "";
		}

		/// <summary>
		/// 
		/// </summary>
		/// <param name="newOwner"></param>
		protected override void OnAttachedToOwner(Entity newOwner)
		{
			base.OnAttachedToOwner(newOwner);
			var po = PythonObject.CreateTempObj();
			po.SetMember("owner", newOwner);
			newOwner.GetOrAddComponent<ScriptedComponent>().Context = po;
		}

		/// <summary>
		///
		/// </summary>
		/// <returns></returns>
		protected override ExecutingStatus OnExecuted()
		{
			var po = Owner?.GetComponent<ScriptedComponent>()?.Context as PythonObject;
			_fn!.CallWithSelf(po);
			return ExecutingStatus.Success;
		}
	}
}
