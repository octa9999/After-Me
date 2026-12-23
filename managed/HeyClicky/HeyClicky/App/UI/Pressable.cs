using System;
using System.Numerics;
using HeyClicky.App.Design;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;

namespace HeyClicky.App.UI;

public class Pressable : Grid
{
	private bool enabled = true;

	private bool pressArmed;

	private CornerRadius requestedCorners;

	private bool fittingCorners;

	private static InputCursor? sharedHand;

	private static InputCursor? sharedArrow;

	public bool IsHovered { get; private set; }

	public bool IsPressed { get; private set; }

	public bool Enabled
	{
		get
		{
			return enabled;
		}
		set
		{
			bool num = enabled != value;
			enabled = value;
			if (num || (object)base.ProtectedCursor == null)
			{
				base.ProtectedCursor = (value ? HandCursor : ArrowCursor);
			}
		}
	}

	internal static InputCursor HandCursor => sharedHand ?? (sharedHand = InputSystemCursor.Create(InputSystemCursorShape.Hand));

	internal static InputCursor ArrowCursor => sharedArrow ?? (sharedArrow = InputSystemCursor.Create(InputSystemCursorShape.Arrow));

	public bool? AccessibleToggleState { get; set; }

	public event Action? Click;

	public event Action<bool>? HoverChanged;

	public event Action<bool>? PressedChanged;

	private void SetPressedLook(bool pressed)
	{
		if (IsPressed != pressed)
		{
			IsPressed = pressed;
			this.PressedChanged?.Invoke(pressed);
		}
	}

	public Pressable(bool handCursor = true)
	{
		base.Background = Ui.Transparent;
		if (handCursor)
		{
			base.ProtectedCursor = HandCursor;
		}
		base.PointerEntered += delegate
		{
			IsHovered = true;
			this.HoverChanged?.Invoke(obj: true);
		};
		base.PointerExited += delegate(object _, PointerRoutedEventArgs e)
		{
			if (!PointerFrames.IsStale(e))
			{
				IsHovered = false;
				this.HoverChanged?.Invoke(obj: false);
				SetPressedLook(pressed: false);
			}
		};
		base.PointerPressed += delegate(object _, PointerRoutedEventArgs e)
		{
			if (enabled && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
			{
				CapturePointer(e.Pointer);
				pressArmed = true;
				SetPressedLook(pressed: true);
				e.Handled = true;
			}
		};
		base.PointerReleased += delegate(object _, PointerRoutedEventArgs e)
		{
			if (pressArmed)
			{
				pressArmed = false;
				ReleasePointerCapture(e.Pointer);
				SetPressedLook(pressed: false);
				Point position = e.GetCurrentPoint(this).Position;
				if (enabled && position.X >= 0.0 && position.Y >= 0.0 && position.X <= base.ActualWidth && position.Y <= base.ActualHeight)
				{
					this.Click?.Invoke();
				}
				e.Handled = true;
			}
		};
		base.PointerCaptureLost += delegate
		{
			SetPressedLook(pressed: false);
		};
		RegisterPropertyChangedCallback(Grid.CornerRadiusProperty, delegate
		{
			if (!fittingCorners)
			{
				requestedCorners = base.CornerRadius;
				FitCorners();
			}
		});
		base.SizeChanged += delegate
		{
			FitCorners();
		};
	}

	private void FitCorners()
	{
		double num = Math.Min(base.ActualWidth, base.ActualHeight) / 2.0;
		if (!(num <= 0.0))
		{
			CornerRadius cornerRadius = requestedCorners;
			CornerRadius cornerRadius2 = new CornerRadius(Math.Min(cornerRadius.TopLeft, num), Math.Min(cornerRadius.TopRight, num), Math.Min(cornerRadius.BottomRight, num), Math.Min(cornerRadius.BottomLeft, num));
			if (!(cornerRadius2 == base.CornerRadius))
			{
				fittingCorners = true;
				base.CornerRadius = cornerRadius2;
				fittingCorners = false;
			}
		}
	}

	public void RaiseClick()
	{
		this.Click?.Invoke();
	}

	protected override AutomationPeer OnCreateAutomationPeer()
	{
		return new PressableAutomationPeer(this);
	}

	public Pressable WithPressScale(float scale = 0.97f, double seconds = 0.14, bool easeOut = false)
	{
		PressedChanged += delegate(bool p)
		{
			base.CenterPoint = new Vector3((float)base.ActualWidth / 2f, (float)base.ActualHeight / 2f, 0f);
			Anim.Scale(this, p ? scale : 1f, seconds, easeOut ? Easing.EaseOut(Ui.Compositor) : Easing.Expressive(Ui.Compositor));
		};
		return this;
	}

	public Pressable WithIconHover(double diameter)
	{
		ShadowLayer shadow = new ShadowLayer(diameter / 2.0, DS.Black(0.18), 5.0, 1.0)
		{
			Width = diameter,
			Height = diameter,
			Opacity = 0.0
		};
		Ellipse plate = new Ellipse
		{
			Width = diameter,
			Height = diameter,
			Fill = Ui.Brush(DS.White(0.06)),
			Stroke = Ui.Brush(DS.White(0.14)),
			StrokeThickness = 0.8,
			Opacity = 0.0,
			IsHitTestVisible = false
		};
		FrameworkElement[] array = new FrameworkElement[2] { shadow, plate };
		foreach (FrameworkElement obj in array)
		{
			obj.HorizontalAlignment = HorizontalAlignment.Center;
			obj.VerticalAlignment = VerticalAlignment.Center;
		}
		base.Children.Insert(0, plate);
		base.Children.Insert(0, shadow);
		HoverChanged += delegate(bool h)
		{
			Anim.Opacity(shadow, h ? 1 : 0, 0.15, Easing.EaseOut(Ui.Compositor));
			Anim.Opacity(plate, h ? 1 : 0, 0.15, Easing.EaseOut(Ui.Compositor));
			Anim.Scale(this, (h && !Anim.Instant) ? 1.025f : 1f, 0.15, Easing.EaseOut(Ui.Compositor), new Vector3((float)base.ActualWidth / 2f, (float)base.ActualHeight / 2f, 0f));
		};
		return this;
	}

	public Pressable WithHoverScale(float scale, double seconds = 0.15, bool bottomAnchor = false)
	{
		HoverChanged += delegate(bool h)
		{
			if (enabled)
			{
				base.CenterPoint = new Vector3((float)base.ActualWidth / 2f, bottomAnchor ? ((float)base.ActualHeight) : ((float)base.ActualHeight / 2f), 0f);
				Anim.Scale(this, h ? scale : 1f, seconds, Easing.EaseOut(Ui.Compositor));
			}
		};
		return this;
	}
}
