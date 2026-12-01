//FILE:		TooltipOverlay.cs

using System.Reflection;
using UnityEngine;
using UnityModManagerNet;

namespace LongerLoadingDelay
{
	// Zeichnet den Settings-Tooltip in einem eigenen GUI-Fenster, das jeden Frame nach vorne geholt wird.
	// So kann nichts aus dem Mod Manager darüber gezeichnet werden oder durchscheinen.
	internal sealed class TooltipOverlay : MonoBehaviour
	{
		private const int WindowId = 0x4C4C4454;		// "LLDT"
		private const float MinWidth = 320f, MaxWidth = 560f, WidthShare = 0.45f;
		private const float GapX = 16f, GapBelow = 20f, GapAbove = 10f;

		private static TooltipOverlay? instance;
		private static string text = "";
		private static Vector2 mouse;
		private static Rect area, window;
		private static Matrix4x4 matrix = Matrix4x4.identity;
		private static GUISkin? skin;
		private static int shownFrame = -100;

		private static GUIStyle? boxStyle;
		private static readonly GUIContent content = new GUIContent();
		private static Rect rect;

		// Fensterrechteck des Mod Managers (privates Feld, einmalig per Reflection gesucht)
		private static FieldInfo? windowRectField;
		private static bool windowRectSearched;

		public static Rect ManagerWindowRect()
		{
			if (!windowRectSearched)
			{
				windowRectSearched = true;
				windowRectField = typeof(UnityModManager.UI).GetField("mWindowRect", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
			}

			var ui = UnityModManager.UI.Instance;
			if (windowRectField != null && ui != null && windowRectField.GetValue(ui) is Rect r && r.width > 50f && r.height > 50f)
				return r;

			return new Rect(0f, 0f, Screen.width, Screen.height);
		}

		public static void Show(string tip, Vector2 mousePos, Rect settingsArea, Rect managerWindow, Matrix4x4 guiMatrix, GUISkin guiSkin)
		{
			if (instance == null)
			{
				var go = new GameObject("LongerLoadingDelay_TooltipOverlay");
				DontDestroyOnLoad(go);
				instance = go.AddComponent<TooltipOverlay>();
			}

			text = tip;
			mouse = mousePos;
			area = settingsArea;
			window = managerWindow;
			matrix = guiMatrix;
			skin = guiSkin;
			shownFrame = Time.frameCount;
		}

		private void OnGUI()
		{
			// nur solange Draw den Tooltip im aktuellen oder letzten Frame gemeldet hat
			if (Time.frameCount - shownFrame > 1 || string.IsNullOrEmpty(text))
				return;

			Matrix4x4 oldMatrix = GUI.matrix;
			GUISkin oldSkin = GUI.skin;
			GUI.matrix = matrix;
			if (skin != null)
				GUI.skin = skin;

			if (Event.current.type == EventType.Layout || Event.current.type == EventType.Repaint)
				rect = ComputeRect();

			GUI.Window(WindowId, rect, DrawWindow, GUIContent.none, GUIStyle.none);
			GUI.BringWindowToFront(WindowId);

			GUI.skin = oldSkin;
			GUI.matrix = oldMatrix;
		}

		private static GUIStyle BoxStyle()
		{
			return boxStyle ??= new GUIStyle(GUI.skin.label)
			{
				wordWrap = true,
				richText = true,
				alignment = TextAnchor.UpperLeft,
				padding = new RectOffset(10, 10, 8, 8),
				normal = { textColor = new Color(0.95f, 0.95f, 0.95f), background = null }
			};
		}

		private static Rect ComputeRect()
		{
			// Grenzen: Settings-Bereich (waagerecht) innerhalb des Mod-Manager-Fensters
			float left = window.xMin + 4f, right = window.xMax - 4f;
			float top = window.yMin + 4f, bottom = window.yMax - 4f;

			if (area.width > 50f)
			{
				left = Mathf.Max(left, area.xMin);
				right = Mathf.Min(right, area.xMax);
			}

			float avail = Mathf.Max(100f, right - left);
			float baseWidth = area.width > 50f ? area.width : window.width;
			float width = Mathf.Min(Mathf.Clamp(baseWidth * WidthShare, MinWidth, MaxWidth), avail);

			content.text = text;
			float height = Mathf.Min(BoxStyle().CalcHeight(content, width), Mathf.Max(40f, bottom - top));

			// waagerecht: links der Maus ("?" stehen eher rechts), sonst rechts, sonst eingeklemmt
			float x = mouse.x - GapX - width;
			if (x < left)
				x = mouse.x + GapX;
			if (x + width > right)
				x = right - width;
			x = Mathf.Max(left, x);

			// senkrecht: unter der Maus, sonst darüber, sonst eingeklemmt
			float y = mouse.y + GapBelow;
			if (y + height > bottom)
				y = mouse.y - GapAbove - height;
			if (y < top)
				y = top;
			if (y + height > bottom)
				y = bottom - height;

			var r = new Rect(x, y, width, height);

			// nie unter dem Mauszeiger: wenn eingeklemmt doch über der Maus, auf die freiere Seite schieben
			if (r.Contains(mouse))
			{
				float spaceAbove = mouse.y - GapAbove - top;
				float spaceBelow = bottom - (mouse.y + GapBelow);
				r.y = spaceBelow >= spaceAbove ? mouse.y + GapBelow : mouse.y - GapAbove - height;
				r.height = Mathf.Min(height, Mathf.Max(40f, spaceBelow >= spaceAbove ? spaceBelow : spaceAbove));
				if (spaceBelow < spaceAbove)
					r.y = mouse.y - GapAbove - r.height;
			}

			return r;
		}

		private static void DrawWindow(int id)
		{
			var local = new Rect(0f, 0f, rect.width, rect.height);

			Color old = GUI.color;
			GUI.color = new Color(0.08f, 0.08f, 0.08f, 1f);				// deckend
			GUI.DrawTexture(local, Texture2D.whiteTexture);
			GUI.color = new Color(1f, 0.8f, 0.3f, 1f);					// 2 px gelbe Linie oben
			GUI.DrawTexture(new Rect(0f, 0f, local.width, 2f), Texture2D.whiteTexture);
			GUI.color = old;

			content.text = text;
			GUI.Label(local, content, BoxStyle());
		}
	}
}
