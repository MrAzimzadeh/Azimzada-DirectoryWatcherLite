using System;
using System.IO;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace DirectoryWatcherLite
{
    /// <summary>
    /// A simplified wrapper around FileSystemWatcher that provides debounced file system monitoring.
    /// </summary>
    public class DirectoryWatcher : IDisposable
    {
        private readonly FileSystemWatcher _watcher;
        private readonly ConcurrentDictionary<string, DateTime> _lastEvents;
        private readonly int _debounceMilliseconds;
        private bool _disposed;

        /// <summary>
        /// Event that is raised when a file is changed, created, deleted, or renamed in the monitored directory.
        /// </summary>
        public event EventHandler<FileSystemEventArgs>? FileChanged;

        /// <summary>
        /// Initializes a new instance of the DirectoryWatcher class.
        /// </summary>
        /// <param name="path">The directory to monitor for changes.</param>
        /// <param name="filter">The file type filter (e.g. "*.txt"). Default is "*.*" for all files.</param>
        /// <param name="debounceMilliseconds">Time in milliseconds to wait before raising another event for the same file. Default is 100ms.</param>
        /// <exception cref="ArgumentException">Thrown when path is null or empty.</exception>
        /// <exception cref="DirectoryNotFoundException">Thrown when the specified directory does not exist.</exception>
        public DirectoryWatcher(string path, string filter = "*.*", int debounceMilliseconds = 100)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Path cannot be empty", nameof(path));

            if (!Directory.Exists(path))
                throw new DirectoryNotFoundException($"Directory not found: {path}");

            _debounceMilliseconds = debounceMilliseconds;
            _lastEvents = new ConcurrentDictionary<string, DateTime>();
            
            _watcher = new FileSystemWatcher(path, filter)
            {
                IncludeSubdirectories = true,
                EnableRaisingEvents = false
            };

            // Combine all events into a single handler
            _watcher.Created += OnFileSystemEvent;
            _watcher.Changed += OnFileSystemEvent;
            _watcher.Deleted += OnFileSystemEvent;
            _watcher.Renamed += OnRenamedEvent;
        }

        /// <summary>
        /// Starts monitoring the directory for changes.
        /// </summary>
        /// <exception cref="ObjectDisposedException">Thrown when the DirectoryWatcher has been disposed.</exception>
        public void Start()
        {
            ThrowIfDisposed();
            _watcher.EnableRaisingEvents = true;
        }

        /// <summary>
        /// Stops monitoring the directory for changes.
        /// </summary>
        /// <exception cref="ObjectDisposedException">Thrown when the DirectoryWatcher has been disposed.</exception>
        public void Stop()
        {
            ThrowIfDisposed();
            _watcher.EnableRaisingEvents = false;
        }

        private void OnFileSystemEvent(object sender, FileSystemEventArgs e)
        {
            HandleEvent(e);
        }

        private void OnRenamedEvent(object sender, RenamedEventArgs e)
        {
            HandleEvent(e);
        }

        private void HandleEvent(FileSystemEventArgs e)
        {
            var now = DateTime.UtcNow;
            
            // If we've seen this file recently, ignore the event
            if (_lastEvents.TryGetValue(e.FullPath, out DateTime lastEvent) &&
                (now - lastEvent).TotalMilliseconds < _debounceMilliseconds)
            {
                return;
            }

            _lastEvents.AddOrUpdate(e.FullPath, now, (_, _) => now);
            
            // Clean up old entries after a delay
            // Clean up the event record after twice the debounce time
            _ = Task.Delay(_debounceMilliseconds * 2).ContinueWith(_ =>
            {
                _lastEvents.TryRemove(e.FullPath, out DateTime _);
            });

            FileChanged?.Invoke(this, e);
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(DirectoryWatcher));
        }

        /// <summary>
        /// Disposes of the resources used by the DirectoryWatcher.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            _watcher.Dispose();
            _disposed = true;
        }
    }
}
