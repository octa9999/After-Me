using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace HeyClicky.Core.Work;

public sealed record WorkspaceFileEntry(string Path, string Name, string Extension, long Length, DateTimeOffset LastModified);

public sealed record WorkspaceCreateResult(bool Created, string Path);

/// <summary>Bounded file operations for the user-visible agent workbench.</summary>
public sealed class WorkspaceWorkbench
{
	public const int MaximumTextBytes = 2_000_000;
	public const int MaximumListedFiles = 300;
	public const int MaximumDirectoryDepth = 6;

	private static readonly HashSet<string> EditableExtensions = new(StringComparer.OrdinalIgnoreCase)
	{
		".md", ".markdown", ".txt", ".csv", ".tsv", ".json", ".html", ".htm", ".css", ".js", ".mjs", ".ts", ".tsx", ".jsx", ".xml", ".yaml", ".yml", ".ps1", ".py", ".rs", ".toml", ".sql", ".log"
	};

	private static readonly UTF8Encoding StrictUtf8 = new(false, true);
	private readonly string root;

	public string RootPath => root;

	public WorkspaceWorkbench(string rootPath)
	{
		if (string.IsNullOrWhiteSpace(rootPath)) throw new ArgumentException("A workspace directory is required.", nameof(rootPath));
		root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(rootPath));
		if (!Directory.Exists(root)) throw new DirectoryNotFoundException("The agent workspace no longer exists.");
	}

	public IReadOnlyList<WorkspaceFileEntry> ListFiles()
	{
		List<WorkspaceFileEntry> files = new();
		Visit(root, 0, files);
		return files.OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase).ToArray();
	}

	public string ReadText(string path)
	{
		string fullPath = Resolve(path);
		EnsureEditable(fullPath);
		FileInfo info = new(fullPath);
		if (!info.Exists) throw new FileNotFoundException("The selected workspace file was removed.", fullPath);
		if (info.Length > MaximumTextBytes) throw new InvalidDataException("This file is too large to edit in Open Clicky.");
		EnsureNoLinks(fullPath);
		return StrictUtf8.GetString(File.ReadAllBytes(fullPath));
	}

	public void SaveText(string path, string contents)
	{
		string fullPath = Resolve(path);
		EnsureEditable(fullPath);
		EnsureNoLinks(fullPath);
		if (!File.Exists(fullPath)) throw new FileNotFoundException("The selected workspace file was removed.", fullPath);
		byte[] bytes = StrictUtf8.GetBytes(contents ?? string.Empty);
		if (bytes.Length > MaximumTextBytes) throw new InvalidDataException("The edited file is too large to save.");
		string tempPath = Path.Combine(Path.GetDirectoryName(fullPath)!, "." + Path.GetFileName(fullPath) + "." + Guid.NewGuid().ToString("N") + ".tmp");
		try
		{
			File.WriteAllBytes(tempPath, bytes);
			File.Move(tempPath, fullPath, overwrite: true);
		}
		finally
		{
			if (File.Exists(tempPath)) File.Delete(tempPath);
		}
	}

	public WorkspaceCreateResult CreateText(string fileName, string contents)
	{
		if (string.IsNullOrWhiteSpace(fileName) || fileName != Path.GetFileName(fileName) || fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
			throw new ArgumentException("Use a file name without folder separators.", nameof(fileName));
		string fullPath = Resolve(Path.Combine(root, fileName));
		EnsureEditable(fullPath);
		byte[] bytes = StrictUtf8.GetBytes(contents ?? string.Empty);
		if (bytes.Length > MaximumTextBytes) throw new InvalidDataException("The new file is too large to save.");
		try
		{
			using FileStream stream = new(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
			stream.Write(bytes);
			return new WorkspaceCreateResult(true, fullPath);
		}
		catch (IOException) when (File.Exists(fullPath))
		{
			return new WorkspaceCreateResult(false, fullPath);
		}
	}

	public static bool CanEdit(string path) => EditableExtensions.Contains(Path.GetExtension(path));

	private void Visit(string directory, int depth, List<WorkspaceFileEntry> files)
	{
		if (depth > MaximumDirectoryDepth || files.Count >= MaximumListedFiles) return;
		foreach (string file in Directory.EnumerateFiles(directory))
		{
			if (files.Count >= MaximumListedFiles) return;
			try
			{
				FileInfo info = new(file);
				if ((info.Attributes & FileAttributes.ReparsePoint) != 0) continue;
				files.Add(new WorkspaceFileEntry(info.FullName, info.Name, info.Extension, info.Length, new DateTimeOffset(info.LastWriteTimeUtc)));
			}
			catch (IOException) { }
			catch (UnauthorizedAccessException) { }
		}
		if (depth == MaximumDirectoryDepth) return;
		foreach (string child in Directory.EnumerateDirectories(directory))
		{
			if (files.Count >= MaximumListedFiles) return;
			try
			{
				if ((File.GetAttributes(child) & FileAttributes.ReparsePoint) == 0) Visit(child, depth + 1, files);
			}
			catch (IOException) { }
			catch (UnauthorizedAccessException) { }
		}
	}

	private string Resolve(string path)
	{
		string fullPath = Path.GetFullPath(Path.IsPathRooted(path) ? path : Path.Combine(root, path));
		string rootPrefix = root + Path.DirectorySeparatorChar;
		if (!fullPath.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase))
			throw new UnauthorizedAccessException("Workspace actions are limited to this agent's folder.");
		EnsureNoLinks(fullPath);
		return fullPath;
	}

	private void EnsureEditable(string path)
	{
		if (!CanEdit(path)) throw new InvalidOperationException("Only text and script files can be edited in the workbench.");
	}

	private void EnsureNoLinks(string path)
	{
		string? directory = Path.GetDirectoryName(path);
		if (directory == null) throw new UnauthorizedAccessException("The file path is invalid.");
		string current = directory;
		while (!string.Equals(current, root, StringComparison.OrdinalIgnoreCase))
		{
			if (!current.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
				throw new UnauthorizedAccessException("Workspace actions are limited to this agent's folder.");
			if (Directory.Exists(current) && (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
				throw new UnauthorizedAccessException("Workspace actions cannot follow linked folders.");
			current = Path.GetDirectoryName(current) ?? root;
		}
		if (!string.Equals(directory, root, StringComparison.OrdinalIgnoreCase) && !Directory.Exists(directory))
			throw new DirectoryNotFoundException("The selected workspace folder no longer exists.");
		if (File.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
			throw new UnauthorizedAccessException("Workspace actions cannot follow linked files.");
	}
}
