using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace ErccDev.Foundation.Core.Save
{
    /// <summary>
    /// The background writes of every SaveFileStorage: one worker, oldest first, and one waiting job per file.
    /// Whoever touches a file claims its path first, so the newest data always wins, whatever thread it comes from.
    /// </summary>
    internal static class SaveWriteQueue
    {
        private sealed class Job
        {
            public string          Path;
            public string          FileName;
            public string          Text;
            public SaveFileStorage Storage;

            // Continuations never run on the thread that completes the task, so game code never runs inside a claim.
            public readonly TaskCompletionSource<bool> Done = new(TaskCreationOptions.RunContinuationsAsynchronously);
        }

        // Windows and macOS treat a.json and A.json as one file.
#if UNITY_EDITOR_WIN || UNITY_EDITOR_OSX || UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX
        private static readonly StringComparer PathComparer = StringComparer.OrdinalIgnoreCase;
#else
        private static readonly StringComparer PathComparer = StringComparer.Ordinal;
#endif

        // Threads hang the browser, so on Web every write is inline.
#if UNITY_WEBGL && !UNITY_EDITOR
        private const bool HasThreads = false;
#else
        private const bool HasThreads = true;
#endif

        // Lock order: _gate is never taken while holding _disk, and neither runs Unity calls or game code.
        private static readonly object _gate = new();   // guards the fields below
        private static readonly object _disk = new();   // one disk change at a time, for every file

        private static readonly List<Job>       _waiting = new();              // oldest first, one per path
        private static readonly HashSet<string> _claimed = new(PathComparer);  // paths being written, read or deleted
        private static readonly HashSet<string> _wanted  = new(PathComparer);  // paths a caller waits for: the worker leaves them alone
        private static bool                     _working;

        private static readonly ConcurrentQueue<(string fileName, Exception error)> _failures = new();   // for the main thread

        /// <summary>True while paused and from the start of quit: the app may be killed, so nothing is left for later.</summary>
        internal static bool Inline { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            SettleAll();
            Inline = false;
            while (_failures.TryDequeue(out _)) { }
        }

        // ---------- API ----------

        /// <summary>Queues the text, or replaces the one still waiting for that file and shares its task. Main thread.</summary>
        public static Task WriteAsync(SaveFileStorage storage, string fileName, string text)
        {
            string path       = KeyOf(storage.PathOf(fileName));
            bool   background = HasThreads && !Inline && SaveStoreFlusher.Ensure();   // without a flusher nobody settles on pause
            Job    job;

            lock (_gate)
            {
                job = WaitingFor(path);
                if (job == null) _waiting.Add(job = new Job { Path = path });

                job.Storage  = storage;
                job.FileName = fileName;
                job.Text     = text;

                if (background && !_working)
                {
                    _working = true;
                    Task.Run(Work);
                }
            }

            if (!background) Settle(path);
            return job.Done.Task;
        }

        /// <summary>
        /// Runs a disk change of one file now, after the write that is running for it. A waiting write is dropped, because
        /// this change is newer, and its task ends with the result of the change.
        /// </summary>
        public static void RunNow(string path, Action change)
        {
            path = KeyOf(path);
            var       dropped = Claim(path);
            Exception error   = null;
            try                 { Locked(change); }
            catch (Exception e) { error = e; throw; }
            finally             { Release(path, dropped, error); }
        }

        /// <summary>Returns when nothing is pending for that file: a waiting write runs here, a running one is waited for.</summary>
        public static void Settle(string path)
        {
            path = KeyOf(path);
            var job = Claim(path);
            if (job != null) Run(job);
            else             Release(path, null, null);
        }

        /// <summary>Returns when nothing is pending at all.</summary>
        public static void SettleAll()
        {
            while (Next(false) is { } job) Run(job);
        }

        /// <summary>Runs a disk change while no other thread changes the disk.</summary>
        public static void Locked(Action change)
        {
            lock (_disk) change();
        }

        // ---------- Errors ----------

        /// <summary>Logs the error now and keeps it for RaiseFailures. Any thread.</summary>
        public static void Report(string fileName, Exception error)
        {
            Debug.LogException(error);
            _failures.Enqueue((fileName, error));
        }

        /// <summary>
        /// Raises SaveService.WriteFailed for the errors so far. Main thread. The ones a handler causes, for example by
        /// saving again on a full disk, wait for the next call.
        /// </summary>
        public static void RaiseFailures()
        {
            for (int left = _failures.Count; left > 0 && _failures.TryDequeue(out var failure); left--)
                SaveService.RaiseWriteFailed(failure.fileName, failure.error);
        }

        // ---------- Jobs ----------

        private static void Work()
        {
            while (Next(true) is { } job) Run(job);
        }

        /// <summary>
        /// Claims the oldest job whose file is free. The worker gets null, and ends, when no job is waiting;
        /// SettleAll gets it only when the running ones have ended too.
        /// </summary>
        private static Job Next(bool worker)
        {
            lock (_gate)
            {
                while (true)
                {
                    foreach (var job in _waiting)
                    {
                        if (_wanted.Contains(job.Path) || !_claimed.Add(job.Path)) continue;
                        _waiting.Remove(job);
                        return job;
                    }

                    if (_waiting.Count == 0 && (worker || _claimed.Count == 0))
                    {
                        if (worker) _working = false;
                        return null;
                    }
                    Monitor.Wait(_gate);
                }
            }
        }

        /// <summary>Writes a claimed job and releases its path. The log comes last, because its listeners are game code and may save or load.</summary>
        private static void Run(Job job)
        {
            Exception error = null;
            try                 { job.Storage.WriteText(job.Path, job.Text); }
            catch (Exception e) { error = e; _failures.Enqueue((job.FileName, e)); }
            finally             { Release(job.Path, job, error); }

            if (error != null) Debug.LogException(error);
        }

        /// <summary>Waits until nobody uses the path and takes it, with its waiting job (null when there is none).</summary>
        private static Job Claim(string path)
        {
            lock (_gate)
            {
                while (!_claimed.Add(path))
                {
                    _wanted.Add(path);
                    Monitor.Wait(_gate);
                }
                _wanted.Remove(path);

                var job = WaitingFor(path);
                if (job != null) _waiting.Remove(job);
                return job;
            }
        }

        /// <summary>The task ends before the path is free, so whoever waited for the path already sees its result.</summary>
        private static void Release(string path, Job job, Exception error)
        {
            if (error == null) job?.Done.TrySetResult(true);
            else if (job != null)
            {
                job.Done.TrySetException(error);
                _ = job.Done.Task.Exception;   // observed: a game may ignore the task
            }

            lock (_gate)
            {
                _claimed.Remove(path);
                Monitor.PulseAll(_gate);
            }
        }

        private static Job WaitingFor(string path)
        {
            foreach (var job in _waiting)
                if (PathComparer.Equals(job.Path, path)) return job;
            return null;
        }

        private static string KeyOf(string path) => Path.GetFullPath(path);
    }
}
