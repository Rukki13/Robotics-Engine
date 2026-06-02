using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
namespace TruOS.Features.ObjectSelection
{
	public class Selector : MonoBehaviour
	{

		[SerializeField]
		private KeyCode AddToSelectionKey = KeyCode.LeftShift;
		[SerializeField]
		private KeyCode RemoveFromSelectionKey = KeyCode.LeftControl;

		private Vector2 dragBeginPosition;
		private bool dragFromUI;
		private bool AddModifierPressed => Keyboard.current.altKey.isPressed;
		private bool RemoveModifierPressed => Keyboard.current.ctrlKey.isPressed;
		public bool IsDragging => (SelectionRect.size.x > 1 || SelectionRect.size.y > 1) && Pointer.current.IsPressed() && !dragFromUI;
		public Rect SelectionRect
		{
			get
			{
				if (Pointer.current.IsPressed())
				{
					var clampedMousePos = ClampedMousePosition();
					Vector2 min = Vector2.Min(dragBeginPosition, clampedMousePos);
					Vector2 max = Vector2.Max(dragBeginPosition, clampedMousePos);
					Vector2 size = max - min + Vector2.one;
					return new Rect(new Vector2(min.x, min.y), size);
				}
				else return new Rect(MousePosition(), Vector2.zero);
			}
		}


		private async void Update()
		{
			if (Pointer.current.IsPressed())
			{
				dragBeginPosition = ClampedMousePosition();
				dragFromUI = EventSystem.current.IsPointerOverGameObject();
			}
			if (IsMouseWithinScreen() || IsDragging)
			{
				var ids = await SelectableIDMapSampler.Sample(SelectionRect);
				HandleSelection(ids);
			}
		}
		private void HandleSelection(IEnumerable<uint> ids)
		{
			Selection.SetHover(ids);
			if (Pointer.current.IsPressed())
			{
				if (AddModifierPressed)
				{
					Selection.Add(ids);
				}
				else if (RemoveModifierPressed)
				{
					Selection.Remove(ids);
				}
				else Selection.Set(ids);
			}
		}

		private bool IsMouseWithinScreen()
		{
			Vector2 position = MousePosition();
			return position.x >= 0 && ((int)position.x) < Screen.width &&
				   position.y >= 0 && ((int)position.y) < Screen.height;
		}
		private Vector2 ClampedMousePosition()
		{
			return Vector2.Max(Vector2.zero, Vector2.Min(MousePosition(), new Vector2(Screen.width - 1, Screen.height - 1)));
		}
		private Vector2 MousePosition()
		{
			return new(Mathf.Floor(Pointer.current.position.x.value), Mathf.Floor(Pointer.current.position.y.value));
		}
	}
}