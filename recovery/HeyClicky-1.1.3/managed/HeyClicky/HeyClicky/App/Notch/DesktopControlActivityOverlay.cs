using System;
using HeyClicky.App.Design;
using HeyClicky.App.Shell;
using HeyClicky.App.UI;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace HeyClicky.App.Notch;

internal sealed class DesktopControlActivityOverlay
{
	private readonly OverlayWindow window;
	private readonly DispatcherQueueTimer pulse;
	private readonly Grid root;
	private bool shown;
	private bool bright = true;
	nint monitor;

	public DesktopControlActivityOverlay()
	{
		window = new OverlayWindow("Open Clicky desktop activity", excludeFromCapture: true, clickThroughEverywhere: true, activatable: false, topmost: true, showInTaskbar: false, alwaysExcludedFromCapture: true);
		root = new Grid { IsHitTestVisible = false, Opacity = 0.82 };
		root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(14) });
		root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
		root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(14) });
		root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
		root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
		root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });

		Border top = Edge(VerticalGradient());
		Border bottom = Edge(VerticalGradient());
		Border left = Edge(HorizontalGradient());
		Border right = Edge(HorizontalGradient());
		Grid.SetRow(top, 0);
		Grid.SetColumnSpan(top, 3);
		Grid.SetRow(bottom, 2);
		Grid.SetColumnSpan(bottom, 3);
		Grid.SetRow(left, 1);
		Grid.SetColumn(left, 0);
		Grid.SetRow(right, 1);
		Grid.SetColumn(right, 2);
		root.Children.Add(top);
		root.Children.Add(bottom);
		root.Children.Add(left);
		root.Children.Add(right);

		Border badge = new Border
		{
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Top,
			Margin = new Thickness(0, 18, 0, 0),
			Padding = new Thickness(13, 7, 13, 7),
			CornerRadius = new CornerRadius(18),
			BorderThickness = new Thickness(1),
			BorderBrush = Ui.Brush(Color.FromArgb(110, 180, 160, 255)),
			Background = Ui.Brush(Color.FromArgb(226, 21, 18, 34)),
			Child = Ui.Text("Open Clicky is controlling your PC", 12, Microsoft.UI.Text.FontWeights.SemiBold, DS.Hex(0xFFF1EDFF))
		};
		Grid.SetRow(badge, 0);
		Grid.SetColumn(badge, 1);
		root.Children.Add(badge);
		window.Root.Children.Add(root);

		pulse = DispatcherQueue.GetForCurrentThread().CreateTimer();
		pulse.Interval = TimeSpan.FromMilliseconds(700);
		pulse.IsRepeating = true;
		pulse.Tick += (_, _) =>
		{
			bright = !bright;
			root.Opacity = bright ? 0.9 : 0.55;
		};
	}

	public void Update(bool active, Displays.Monitor target)
	{
		if (!active)
		{
			if (!shown) return;
			shown = false;
			pulse.Stop();
			window.HideWindow();
			return;
		}

		int x = target.Bounds.Left;
		int y = target.Bounds.Top;
		int width = target.Bounds.Width;
		int height = target.Bounds.Height;
		if (!shown || monitor != target.Handle || window.RectPx != (x, y, width, height))
		{
			monitor = target.Handle;
			root.Width = width / target.Scale;
			root.Height = height / target.Scale;
			window.Root.Width = root.Width;
			window.Root.Height = root.Height;
			window.PlacePx(x, y, width, height);
		}
		if (!shown)
		{
			shown = true;
			bright = true;
			root.Opacity = 0.9;
			window.ShowNoActivate();
			pulse.Start();
		}
	}

	private static Border Edge(Brush brush) => new() { Background = brush, IsHitTestVisible = false };

	private static LinearGradientBrush VerticalGradient() => new()
	{
		StartPoint = new Windows.Foundation.Point(0, 0),
		EndPoint = new Windows.Foundation.Point(0, 1),
		GradientStops = new GradientStopCollection
		{
			new GradientStop { Offset = 0, Color = Color.FromArgb(152, 166, 137, 255) },
			new GradientStop { Offset = 0.5, Color = Color.FromArgb(48, 107, 208, 231) },
			new GradientStop { Offset = 1, Color = Colors.Transparent }
		}
	};

	private static LinearGradientBrush HorizontalGradient() => new()
	{
		StartPoint = new Windows.Foundation.Point(0, 0),
		EndPoint = new Windows.Foundation.Point(1, 0),
		GradientStops = new GradientStopCollection
		{
			new GradientStop { Offset = 0, Color = Color.FromArgb(152, 166, 137, 255) },
			new GradientStop { Offset = 0.5, Color = Color.FromArgb(48, 107, 208, 231) },
			new GradientStop { Offset = 1, Color = Colors.Transparent }
		}
	};
}
