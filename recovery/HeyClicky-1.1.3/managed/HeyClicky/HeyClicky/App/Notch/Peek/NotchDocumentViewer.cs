using System;
using System.IO;
using System.Linq;
using HeyClicky.App.Design;
using HeyClicky.App.Home;
using HeyClicky.App.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace HeyClicky.App.Notch.Peek;

public sealed class NotchDocumentViewer : Grid
{
	private readonly Border pane;

	private readonly DispatcherQueue dq;

	private FileSystemWatcher? watcher;

	private DispatcherQueueTimer? mountTimer;

	private DispatcherQueueTimer? reloadTimer;

	private string? shownPath;

	private bool showingWorkbench;

	private int version;

	public NotchDocumentViewer(INotchHost host)
	{
		dq = DispatcherQueue.GetForCurrentThread();
		pane = new Border
		{
			Background = Ui.Brush(HomeTheme.SidebarFill),
			CornerRadius = new CornerRadius(12.0),
			BorderBrush = Ui.Brush(DS.White(0.08)),
			BorderThickness = new Thickness(1.0),
			Margin = new Thickness(4.0, 6.0, 4.0, 4.0)
		};
		base.Children.Add(pane);
		base.Unloaded += delegate
		{
			StopWatching();
		};
	}

	public void Show(string? path)
	{
		if (path == shownPath)
		{
			return;
		}
		shownPath = path;
		int v = ++version;
		pane.Child = null;
		StopWatching();
		if (path == null)
		{
			return;
		}
		mountTimer?.Stop();
		mountTimer = dq.CreateTimer().Rooted();
		mountTimer.Interval = NotchPeekLayout.DocumentMountDelay;
		mountTimer.IsRepeating = false;
		mountTimer.Tick += delegate
		{
			if (v == version)
			{
				Mount(path, v);
			}
		};
		mountTimer.Start();
	}

	public void ToggleWorkbench()
	{
		if (string.IsNullOrWhiteSpace(shownPath)) return;
		showingWorkbench = !showingWorkbench;
		Mount(shownPath, version);
	}

	private void Mount(string path, int v)
	{
		if (v != version)
		{
			return;
		}
		if (showingWorkbench)
		{
			try
			{
				pane.Child = new NotchWorkbenchView(path);
				Ui.ClipRounded(pane, 12.0);
				return;
			}
			catch (Exception ex)
			{
				Log.Warn("notch-work", "mount failed: " + ex.Message);
				pane.Child = NotchDocumentRenderers.Message("This work folder couldn’t be opened.");
				return;
			}
		}
		INotchDocumentRenderer notchDocumentRenderer = NotchExtensions.DocumentRenderers.FirstOrDefault((INotchDocumentRenderer r) => r.CanRender(path));
		INotchDocumentRenderer notchDocumentRenderer2 = notchDocumentRenderer ?? NotchDocumentRenderers.For(path);
		try
		{
			pane.Child = notchDocumentRenderer2.Render(path, delegate
			{
				dq.TryEnqueue(delegate
				{
					if (v == version)
					{
						Mount(path, v);
					}
				});
			});
		}
		catch (Exception ex)
		{
			Log.Warn("notch-doc", "render " + Path.GetFileName(path) + " failed: " + ex.Message);
			pane.Child = NotchDocumentRenderers.Message("This document couldn’t be loaded.");
		}
		Ui.ClipRounded(pane, 12.0);
		if (notchDocumentRenderer == null)
		{
			Watch(path, v);
		}
		Log.Info("notch-doc", $"showing {Path.GetFileName(path)} ({ChatBlockViews.Kind(path)})");
	}

	private void Watch(string path, int v)
	{
		try
		{
			string directoryName = Path.GetDirectoryName(path);
			if (directoryName == null || !Directory.Exists(directoryName))
			{
				return;
			}
			watcher = new FileSystemWatcher(directoryName, Path.GetFileName(path))
			{
				NotifyFilter = (NotifyFilters.Size | NotifyFilters.LastWrite),
				EnableRaisingEvents = true
			};
			watcher.Changed += delegate
			{
				dq.TryEnqueue(delegate
				{
					if (v == version)
					{
						reloadTimer?.Stop();
						reloadTimer = dq.CreateTimer().Rooted();
						reloadTimer.Interval = TimeSpan.FromMilliseconds(300L, 0L);
						reloadTimer.IsRepeating = false;
						reloadTimer.Tick += delegate
						{
							if (v == version)
							{
								Mount(path, v);
							}
						};
						reloadTimer.Start();
					}
				});
			};
		}
		catch (Exception ex)
		{
			Log.Warn("notch-doc", "watch: " + ex.Message);
		}
	}

	private void StopWatching()
	{
		watcher?.Dispose();
		watcher = null;
	}
}
