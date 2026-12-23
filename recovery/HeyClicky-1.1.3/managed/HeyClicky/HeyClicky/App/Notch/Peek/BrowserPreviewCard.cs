using System;
using System.IO;
using HeyClicky.App.Design;
using HeyClicky.App.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Ellipse = Microsoft.UI.Xaml.Shapes.Ellipse;

namespace HeyClicky.App.Notch.Peek;

internal sealed class BrowserPreviewCard : Grid
{
	private readonly TextBlock title;
	private readonly TextBlock site;
	private readonly TextBlock unavailable;
	private readonly Image image;

	public BrowserPreviewCard()
	{
		HorizontalAlignment = HorizontalAlignment.Center;
		Margin = new Thickness(12.0, 8.0, 12.0, 10.0);
		Visibility = Visibility.Collapsed;
		MaxWidth = 460.0;
		Tag = "browser-live-preview";
		Border shell = new Border
		{
			Padding = new Thickness(8.0),
			CornerRadius = new CornerRadius(15.0),
			Background = Ui.Brush(DS.White(0.055)),
			BorderBrush = Ui.Brush(DS.White(0.1)),
			BorderThickness = new Thickness(1.0)
		};

		Grid content = new Grid();
		content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

		Grid statusRow = new Grid
		{
			ColumnSpacing = 7.0,
			Margin = new Thickness(2.0, 1.0, 2.0, 5.0)
		};
		statusRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		statusRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		statusRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
		Ellipse liveDot = new Ellipse
		{
			Width = 6.0,
			Height = 6.0,
			Fill = Ui.Brush(DS.Colors.DictationAccent),
			VerticalAlignment = VerticalAlignment.Center
		};
		statusRow.Children.Add(liveDot);
		TextBlock liveLabel = Ui.Text("LIVE", 9.0, FontWeights.Bold, DS.Colors.DictationAccent);
		liveLabel.VerticalAlignment = VerticalAlignment.Center;
		Grid.SetColumn(liveLabel, 1);
		statusRow.Children.Add(liveLabel);
		TextBlock descriptor = Ui.Text("BROWSER PREVIEW", 9.0, FontWeights.SemiBold, DS.White(0.48));
		descriptor.VerticalAlignment = VerticalAlignment.Center;
		Grid.SetColumn(descriptor, 2);
		statusRow.Children.Add(descriptor);
		Grid.SetRow(statusRow, 0);
		content.Children.Add(statusRow);

		title = Ui.Text("", 12.0, FontWeights.SemiBold, DS.White(0.92), TextAlignment.Left, 1);
		title.TextTrimming = TextTrimming.CharacterEllipsis;
		title.Margin = new Thickness(2.0, 0.0, 2.0, 2.0);
		Grid.SetRow(title, 1);
		content.Children.Add(title);

		site = Ui.Text("", 10.0, FontWeights.Normal, DS.White(0.52), TextAlignment.Left, 1);
		site.TextTrimming = TextTrimming.CharacterEllipsis;
		site.Margin = new Thickness(2.0, 0.0, 2.0, 7.0);
		Grid.SetRow(site, 2);
		content.Children.Add(site);

		Grid frame = new Grid
		{
			Width = 400.0,
			Height = 225.0,
			HorizontalAlignment = HorizontalAlignment.Stretch,
			Background = Ui.Brush(DS.Colors.Black)
		};
		Ui.ClipRounded(frame, 10.0);
		image = new Image
		{
			Stretch = Stretch.UniformToFill,
			HorizontalAlignment = HorizontalAlignment.Stretch,
			VerticalAlignment = VerticalAlignment.Stretch,
			Visibility = Visibility.Collapsed
		};
		AutomationProperties.SetName(image, "Live browser page preview");
		frame.Children.Add(image);

		unavailable = Ui.Text("Waiting for the next browser frame", 11.0, FontWeights.Medium, DS.White(0.52), TextAlignment.Center, 2);
		unavailable.HorizontalAlignment = HorizontalAlignment.Center;
		unavailable.VerticalAlignment = VerticalAlignment.Center;
		frame.Children.Add(unavailable);
		Grid.SetRow(frame, 3);
		content.Children.Add(frame);
		shell.Child = content;
		Children.Add(shell);
		AutomationProperties.SetName(this, "Live browser preview");
	}

	public void Show(BrowserPreviewFrame? preview)
	{
		if (preview is null)
		{
			Clear();
			return;
		}

		if (!Path.IsPathFullyQualified(preview.Path) || !File.Exists(preview.Path))
		{
			Clear();
			return;
		}

		string? hostName = null;
		if (Uri.TryCreate(preview.Url, UriKind.Absolute, out Uri? uri)
			&& (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
		{
			hostName = uri.Host;
		}

		title.Text = string.IsNullOrWhiteSpace(preview.Title) ? (hostName ?? "Browser") : preview.Title.Trim();
		site.Text = hostName ?? "Current browser tab";
		unavailable.Visibility = Visibility.Collapsed;
		image.Visibility = Visibility.Visible;
		try
		{
			Microsoft.UI.Xaml.Media.Imaging.BitmapImage bitmap = new Microsoft.UI.Xaml.Media.Imaging.BitmapImage
			{
				CreateOptions = Microsoft.UI.Xaml.Media.Imaging.BitmapCreateOptions.IgnoreImageCache,
				DecodePixelWidth = 880,
				UriSource = new Uri(Path.GetFullPath(preview.Path))
			};
			bitmap.ImageFailed += (_, _) =>
			{
				if (ReferenceEquals(image.Source, bitmap))
				{
					ShowUnavailable();
				}
			};
			image.Source = bitmap;
			Visibility = Visibility.Visible;
		}
		catch (UriFormatException)
		{
			ShowUnavailable();
		}
	}

	public void Clear()
	{
		image.Source = null;
		image.Visibility = Visibility.Collapsed;
		Visibility = Visibility.Collapsed;
	}

	private void ShowUnavailable()
	{
		image.Source = null;
		image.Visibility = Visibility.Collapsed;
		unavailable.Text = "Browser frame unavailable";
		unavailable.Visibility = Visibility.Visible;
		Visibility = Visibility.Visible;
	}
}
