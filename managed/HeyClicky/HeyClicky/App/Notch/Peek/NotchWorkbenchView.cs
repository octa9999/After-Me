using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HeyClicky.App.Design;
using HeyClicky.App.Home;
using HeyClicky.App.UI;
using HeyClicky.App.Documents;
using HeyClicky.Core.Work;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Web.WebView2.Core;
using Windows.UI;

namespace HeyClicky.App.Notch.Peek;

internal sealed class NotchWorkbenchView : Grid
{
	private readonly WorkspaceWorkbench workbench;
	private readonly string startingFile;
	private readonly StackPanel files = new() { Spacing = 3.0, Margin = new Thickness(6.0) };
	private readonly Grid editorHost = new();
	private readonly TextBox editor = new()
	{
		AcceptsReturn = true,
		TextWrapping = TextWrapping.Wrap,
		FontFamily = DS.Fonts.Mono,
		FontSize = 12.0,
		Padding = new Thickness(12.0),
		Background = Ui.Brush(HomeTheme.ComposerFieldFill),
		Foreground = Ui.Brush(HomeTheme.PrimaryText),
		BorderBrush = Ui.Brush(DS.White(0.08)),
		BorderThickness = new Thickness(1.0)
	};
	private readonly ComboBox createFormat = new() { SelectedIndex = 0, MinWidth = 220.0 };
	private readonly TextBlock status = Ui.Text("Workspace files", 10.5, FontWeights.Normal, HomeTheme.SecondaryText, TextAlignment.Left, 1);
	private string? selectedPath;
	private string savedText = string.Empty;
	private bool showingPreview;
	private CancellationTokenSource? runCancellation;
	private Pressable? stopButton;

	public NotchWorkbenchView(string artifactPath)
	{
		startingFile = Path.GetFullPath(artifactPath);
		string root = Path.GetDirectoryName(startingFile) ?? throw new InvalidOperationException("The artifact has no workspace folder.");
		workbench = new WorkspaceWorkbench(root);
		Background = Ui.Brush(HomeTheme.SidebarFill);
		RowSpacing = 8.0;
		Margin = new Thickness(14.0, 12.0, 14.0, 14.0);
		RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		RowDefinitions.Add(new RowDefinition { Height = new GridLength(1.0, GridUnitType.Star) });
		RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

		StackPanel toolbar = new() { Orientation = Orientation.Horizontal, Spacing = 6.0 };
		toolbar.Children.Add(Action("New file", "Create a text file in this work folder", NewFileAsync));
		toolbar.Children.Add(Action("Save", "Save the current file", Save));
		toolbar.Children.Add(Action("Preview", "Preview this file", TogglePreview));
		toolbar.Children.Add(Action("Refresh", "Refresh the workspace file list", () => RefreshFiles(selectedPath)));
		toolbar.Children.Add(Action("Run", "Run this script after confirmation", RunScriptAsync));
		stopButton = Action("Stop", "Stop the running script", () => runCancellation?.Cancel());
		stopButton.Visibility = Visibility.Collapsed;
		toolbar.Children.Add(stopButton);
		Children.Add(toolbar);

		Grid workspace = new() { ColumnSpacing = 8.0 };
		workspace.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190.0) });
		workspace.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
		Border fileFrame = new()
		{
			Background = Ui.Brush(DS.White(0.035)),
			BorderBrush = Ui.Brush(DS.White(0.07)),
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(9.0),
			Child = new ScrollViewer
			{
				Content = files,
				VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
				HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
			}
		};
		workspace.Children.Add(fileFrame);
		Border editFrame = new()
		{
			Background = Ui.Brush(HomeTheme.ComposerFieldFill),
			BorderBrush = Ui.Brush(DS.White(0.07)),
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(9.0),
			Child = editorHost
		};
		Grid.SetColumn(editFrame, 1);
		workspace.Children.Add(editFrame);
		Grid.SetRow(workspace, 1);
		Children.Add(workspace);
		Grid.SetRow(status, 2);
		Children.Add(status);
		AutomationProperties.SetName(editor, "Workspace file editor");
		RefreshFiles(startingFile);
	}

	private Pressable Action(string label, string tip, Action action)
	{
		Pressable button = new()
		{
			Padding = new Thickness(9.0, 5.0, 9.0, 5.0),
			CornerRadius = new CornerRadius(7.0),
			Background = Ui.Brush(DS.White(0.06)),
			VerticalAlignment = VerticalAlignment.Center
		};
		TextBlock text = Ui.Text(label, 10.5, FontWeights.Medium, HomeTheme.PrimaryText, TextAlignment.Center, 1);
		button.Children.Add(text);
		button.Tip(tip);
		AutomationProperties.SetName(button, label);
		button.HoverChanged += hovered => button.Background = Ui.Brush(DS.White(hovered ? 0.12 : 0.06));
		button.Click += action;
		return button;
	}

	private void RefreshFiles(string? selectPath = null)
	{
		files.Children.Clear();
		var entries = workbench.ListFiles();
		if (entries.Count == 0)
		{
			files.Children.Add(Ui.Text("No files in this work folder yet.", 10.5, FontWeights.Normal, HomeTheme.SecondaryText, TextAlignment.Left, 0, wrap: true));
			return;
		}
		foreach (WorkspaceFileEntry entry in entries)
		{
			string entryPath = entry.Path;
			Pressable row = new()
			{
				Padding = new Thickness(8.0, 7.0, 8.0, 7.0),
				CornerRadius = new CornerRadius(7.0),
				Background = Ui.Brush(string.Equals(selectedPath, entryPath, StringComparison.OrdinalIgnoreCase) ? DS.White(0.12) : DS.White(0.0)),
				HorizontalAlignment = HorizontalAlignment.Stretch
			};
			StackPanel labels = new() { Spacing = 2.0 };
			TextBlock name = Ui.Text(entry.Name, 10.5, FontWeights.Medium, HomeTheme.PrimaryText, TextAlignment.Left, 1);
			name.TextTrimming = TextTrimming.CharacterEllipsis;
			labels.Children.Add(name);
			labels.Children.Add(Ui.Text((entry.Extension.Length > 0 ? entry.Extension.ToUpperInvariant() + " · " : "") + FormatSize(entry.Length), 9.0, FontWeights.Normal, HomeTheme.SecondaryText, TextAlignment.Left, 1));
			row.Children.Add(labels);
			row.Tip(entry.Path);
			AutomationProperties.SetName(row, entry.Name);
			row.HoverChanged += hovered =>
			{
				if (!string.Equals(selectedPath, entryPath, StringComparison.OrdinalIgnoreCase))
					row.Background = Ui.Brush(DS.White(hovered ? 0.08 : 0.0));
			};
			row.Click += async () => await SelectFileAsync(entryPath);
			files.Children.Add(row);
		}
		string first = entries.FirstOrDefault(entry => string.Equals(entry.Path, selectPath, StringComparison.OrdinalIgnoreCase))?.Path
			?? entries.FirstOrDefault(entry => string.Equals(entry.Path, selectedPath, StringComparison.OrdinalIgnoreCase))?.Path
			?? entries[0].Path;
		if (selectedPath == null || !File.Exists(selectedPath)) _ = SelectFileAsync(first);
	}

	private async Task SelectFileAsync(string path)
	{
		if (selectedPath != null && IsDirty())
		{
			ContentDialog decision = new()
			{
				Title = "Save your changes?",
				Content = "This file has edits that have not been saved.",
				PrimaryButtonText = "Save",
				SecondaryButtonText = "Discard",
				CloseButtonText = "Keep editing",
				DefaultButton = ContentDialogButton.Primary,
				XamlRoot = XamlRoot
			};
			ContentDialogResult result = await decision.ShowAsync();
			if (result == ContentDialogResult.None) return;
			if (result == ContentDialogResult.Primary) Save();
		}
		try
		{
			selectedPath = path;
			showingPreview = false;
			savedText = workbench.ReadText(path);
			editor.Text = savedText;
			editor.IsReadOnly = false;
			editorHost.Children.Clear();
			editorHost.Children.Add(editor);
			status.Text = Path.GetRelativePath(workbench.RootPath, path);
			RefreshFiles(path);
		}
		catch (InvalidOperationException)
		{
			selectedPath = path;
			editorHost.Children.Clear();
			editorHost.Children.Add(CreatePreview(path));
			status.Text = Path.GetFileName(path) + " · read-only preview";
		}
		catch (Exception ex)
		{
			status.Text = "Could not open file: " + ex.Message;
		}
	}

	private bool IsDirty() => selectedPath != null && !showingPreview && !editor.IsReadOnly && !string.Equals(editor.Text, savedText, StringComparison.Ordinal);

	private void Save()
	{
		if (selectedPath == null || editor.IsReadOnly || showingPreview) return;
		try
		{
			workbench.SaveText(selectedPath, editor.Text);
			savedText = editor.Text;
			status.Text = "Saved · " + Path.GetFileName(selectedPath);
		}
		catch (Exception ex)
		{
			status.Text = "Save failed: " + ex.Message;
		}
	}

	private async void NewFileAsync()
	{
		TextBox name = new() { Text = "notes.md", MinWidth = 280.0 };
		createFormat.Items.Clear();
		createFormat.Items.Add("Markdown (.md)");
		createFormat.Items.Add("Text (.txt)");
		createFormat.Items.Add("CSV (.csv)");
		createFormat.Items.Add("JSON (.json)");
		createFormat.Items.Add("HTML page (.html)");
		createFormat.SelectedIndex = 0;
		ContentDialog dialog = new()
		{
			Title = "Create a work document",
			Content = new StackPanel
			{
				Spacing = 8.0,
				Children =
				{
					(UIElement)Ui.Text("Creates a new file in this agent’s work folder.", 11.0, FontWeights.Normal, HomeTheme.SecondaryText, TextAlignment.Left, 0, wrap: true),
					(UIElement)Ui.Text("File name", 10.5, FontWeights.Medium, HomeTheme.PrimaryText, TextAlignment.Left, 1),
					(UIElement)name,
					(UIElement)Ui.Text("Format", 10.5, FontWeights.Medium, HomeTheme.PrimaryText, TextAlignment.Left, 1),
					(UIElement)createFormat
				}
			},
			PrimaryButtonText = "Create",
			CloseButtonText = "Cancel",
			DefaultButton = ContentDialogButton.Primary,
			XamlRoot = XamlRoot
		};
		if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
		try
		{
			string[] extensions = { ".md", ".txt", ".csv", ".json", ".html" };
			string extension = extensions[Math.Clamp(createFormat.SelectedIndex, 0, extensions.Length - 1)];
			string nameWithoutExtension = Path.GetFileNameWithoutExtension(name.Text.Trim());
			string fileName = nameWithoutExtension + extension;
			string template = extension switch
			{
				".md" => "# New document\n\nStart writing here.\n",
				".csv" => "Title,Description\n",
				".json" => "{}\n",
				".html" => "<!doctype html>\n<html lang=\"en\">\n<head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width, initial-scale=1\"><title>New page</title></head>\n<body>\n  <h1>New page</h1>\n</body>\n</html>\n",
				_ => string.Empty
			};
			WorkspaceCreateResult result = workbench.CreateText(fileName, template);
			if (!result.Created)
			{
				status.Text = "That file already exists; nothing was overwritten.";
				return;
			}
			RefreshFiles(result.Path);
			await SelectFileAsync(result.Path);
			editor.Focus(FocusState.Programmatic);
			status.Text = "Created · " + Path.GetFileName(result.Path);
		}
		catch (Exception ex)
		{
			status.Text = "Could not create file: " + ex.Message;
		}
	}

	private void TogglePreview()
	{
		if (selectedPath == null || !WorkspaceWorkbench.CanEdit(selectedPath)) return;
		if (!showingPreview && IsDirty())
		{
			status.Text = "Save your edits before previewing.";
			return;
		}
		showingPreview = !showingPreview;
		editorHost.Children.Clear();
		if (showingPreview)
			editorHost.Children.Add(CreatePreview(selectedPath));
		else
			editorHost.Children.Add(editor);
		status.Text = showingPreview ? "Preview · " + Path.GetFileName(selectedPath) : Path.GetRelativePath(workbench.RootPath, selectedPath);
	}

	private FrameworkElement CreatePreview(string path)
	{
		string extension = Path.GetExtension(path).ToLowerInvariant();
		if (extension is ".html" or ".htm" or ".xhtml")
		{
			WebView2 view = new() { DefaultBackgroundColor = Color.FromArgb(255, 255, 255, 255) };
			_ = LoadSafeHtmlPreviewAsync(view, path);
			return new Grid
			{
				Children =
				{
					view,
					new Border
					{
						Background = Ui.Brush(DS.Hex(0xE8EEF9FF)),
						CornerRadius = new CornerRadius(6.0),
						Padding = new Thickness(8.0, 5.0, 8.0, 5.0),
						Margin = new Thickness(8.0),
						HorizontalAlignment = HorizontalAlignment.Left,
						VerticalAlignment = VerticalAlignment.Top,
						IsHitTestVisible = false,
						Child = Ui.Text("Isolated preview · scripts and network disabled", 9.0, FontWeights.Medium, HomeTheme.SecondaryText, TextAlignment.Left, 1)
					}
				}
			};
		}
		if (extension is ".csv" or ".tsv")
			return DocumentViewers.CreateViewer(path) ?? NotchDocumentRenderers.For(path).Render(path, () => { });
		if (extension == ".json")
		{
			try
			{
				using System.Text.Json.JsonDocument document = System.Text.Json.JsonDocument.Parse(workbench.ReadText(path));
				string formatted = System.Text.Json.JsonSerializer.Serialize(document.RootElement, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
				return new ScrollViewer
				{
					Content = new TextBlock
					{
						Text = formatted,
						FontFamily = DS.Fonts.Mono,
						FontSize = 12.0,
						Foreground = Ui.Brush(HomeTheme.PrimaryText),
						TextWrapping = TextWrapping.Wrap,
						IsTextSelectionEnabled = true,
						Margin = new Thickness(16.0)
					},
					VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
					HorizontalScrollBarVisibility = ScrollBarVisibility.Auto
				};
			}
			catch
			{
				status.Text = "JSON is not valid yet; showing its current text.";
			}
		}
		return NotchDocumentRenderers.For(path).Render(path, () => { });
	}

	private async Task LoadSafeHtmlPreviewAsync(WebView2 view, string path)
	{
		try
		{
			await view.EnsureCoreWebView2Async();
			CoreWebView2 core = view.CoreWebView2;
			core.Settings.AreDefaultContextMenusEnabled = false;
			core.Settings.AreDevToolsEnabled = false;
			core.Settings.IsStatusBarEnabled = false;
			core.Settings.IsScriptEnabled = false;
			core.Settings.IsWebMessageEnabled = false;
			core.NavigationStarting += delegate(CoreWebView2 _, CoreWebView2NavigationStartingEventArgs e)
			{
				if (!string.Equals(e.Uri, "about:blank", StringComparison.OrdinalIgnoreCase)) e.Cancel = true;
			};
			core.NewWindowRequested += delegate(CoreWebView2 _, CoreWebView2NewWindowRequestedEventArgs e) { e.Handled = true; };
			string policy = "default-src 'none'; img-src data: blob:; style-src 'unsafe-inline' data:; font-src data:; connect-src 'none'; form-action 'none'; base-uri 'none'; frame-src 'none'; object-src 'none'; script-src 'none'";
			string html = "<!doctype html><html><head><meta charset=\"utf-8\"><meta http-equiv=\"Content-Security-Policy\" content=\"" + policy + "\"></head><body>" + workbench.ReadText(path) + "</body></html>";
			core.NavigateToString(html);
		}
		catch (Exception ex)
		{
			Log.Info("notch-work", "HTML preview unavailable: " + ex.Message);
			status.Text = "HTML preview unavailable; choose Edit or Open in app.";
		}
	}

	private async void RunScriptAsync()
	{
		if (selectedPath == null || !new[] { ".ps1", ".py", ".js" }.Contains(Path.GetExtension(selectedPath), StringComparer.OrdinalIgnoreCase))
		{
			status.Text = "Select a .ps1, .py, or .js file to run.";
			return;
		}
		if (IsDirty())
		{
			status.Text = "Save the script before running it.";
			return;
		}
		ContentDialog approval = new()
		{
			Title = "Run this script?",
			Content = "This script will run as your Windows user. It can access files and network resources available to your account. Only run code you trust. Open Clicky will stop it after 45 seconds.",
			PrimaryButtonText = "Run script",
			CloseButtonText = "Cancel",
			DefaultButton = ContentDialogButton.Close,
			XamlRoot = XamlRoot
		};
		if (await approval.ShowAsync() != ContentDialogResult.Primary) return;
		runCancellation?.Cancel();
		runCancellation?.Dispose();
		runCancellation = new CancellationTokenSource();
		if (stopButton != null) stopButton.Visibility = Visibility.Visible;
		status.Text = "Running · " + Path.GetFileName(selectedPath);
		try
		{
			WorkspaceScriptResult result = await WorkspaceScriptRunner.RunAsync(workbench, selectedPath, confirmed: true, cancellationToken: runCancellation.Token);
			string output = string.IsNullOrWhiteSpace(result.Output) ? "(no output)" : result.Output;
			ContentDialog report = new()
			{
				Title = result.TimedOut ? "Script timed out" : "Script finished · exit " + result.ExitCode,
				Content = new ScrollViewer { MaxHeight = 360.0, Content = new TextBlock { Text = output, TextWrapping = TextWrapping.Wrap, FontFamily = DS.Fonts.Mono, FontSize = 11.0, IsTextSelectionEnabled = true } },
				CloseButtonText = "Close",
				XamlRoot = XamlRoot
			};
			await report.ShowAsync();
			status.Text = result.TimedOut ? "Stopped after 45 seconds." : "Finished · exit " + result.ExitCode;
		}
		catch (OperationCanceledException)
		{
			status.Text = "Script stopped.";
		}
		catch (Exception ex)
		{
			status.Text = "Script failed: " + ex.Message;
		}
		finally
		{
			if (stopButton != null) stopButton.Visibility = Visibility.Collapsed;
			runCancellation?.Dispose();
			runCancellation = null;
		}
	}

	private static string FormatSize(long bytes) => bytes < 1024 ? bytes + " B" : bytes < 1024 * 1024 ? (bytes / 1024.0).ToString("0.#") + " KB" : (bytes / 1024.0 / 1024.0).ToString("0.#") + " MB";
}
