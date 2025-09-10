# DirectoryWatcherLite

A simplified wrapper around .NET's FileSystemWatcher that makes it easy to monitor directory changes with built-in debouncing support.

## Features

- Simple API for monitoring directory changes
- Built-in debouncing to prevent duplicate events
- Single event handler for all types of changes
- Proper resource cleanup with IDisposable
- Support for monitoring subdirectories

## Usage

```csharp
using DirectoryWatcherLite;

// Create a watcher for a specific directory
using var watcher = new DirectoryWatcher(@"C:\MyFolder");

// Subscribe to changes
watcher.FileChanged += (sender, e) =>
{
    Console.WriteLine($"File {e.FullPath} was {e.ChangeType}");
};

// Start monitoring
watcher.Start();

// When done
watcher.Stop();
```

## Installation

```
dotnet add package DirectoryWatcherLite
```

## Configuration Options

- `path`: The directory to monitor
- `filter`: File pattern to watch (default: "*.*")
- `debounceMilliseconds`: Time to wait before triggering another event for the same file (default: 100ms)

## Benefits over raw FileSystemWatcher

1. Simplified configuration
2. Single event handler instead of multiple events
3. Built-in debouncing to prevent duplicate events
4. Proper resource management
5. Exception handling for common scenarios
