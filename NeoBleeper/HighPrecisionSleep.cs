// NeoBleeper - AI-enabled tune creation software using the system speaker (aka PC Speaker) on the motherboard
// Copyright (C) 2023 GeniusPilot2016
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with this program. If not, see <https://www.gnu.org/licenses/>.

namespace NeoBleeper
{
    public static class HighPrecisionSleep
    {
        // Single shared timer for all sleep requests
        private static readonly MultimediaTimer _sharedTimer;
        private static readonly object _sync = new();
        // dueTime (ms since epoch) -> synchronous or asynchronous waiters
        private static readonly SortedList<long, List<object>> _schedule = new();

        private sealed class AsyncWaiter
        {
            public TaskCompletionSource<bool> Completion { get; } =
                new(TaskCreationOptions.RunContinuationsAsynchronously);
            public CancellationToken Token { get; init; }
            public CancellationTokenRegistration Registration { get; set; }
        }

        static HighPrecisionSleep()
        {
            _sharedTimer = new MultimediaTimer { Interval = 1 };
            _sharedTimer.Tick += SharedTimer_Tick;
            _sharedTimer.Start();
        }

        private static void SharedTimer_Tick(object? sender, EventArgs e)
        {
            long now = DateTime.UtcNow.Ticks / TimeSpan.TicksPerMillisecond;

            List<KeyValuePair<long, List<object>>> due = null;
            lock (_sync)
            {
                if (_schedule.Count == 0) return;
                int idx = 0;
                for (; idx < _schedule.Count; idx++)
                {
                    if (_schedule.Keys[idx] <= now) continue;
                    break;
                }
                if (idx == 0) return;
                due = _schedule.Take(idx).ToList();
                for (int i = 0; i < idx; i++) _schedule.RemoveAt(0);
            }

            if (due != null)
            {
                foreach (var kv in due)
                {
                    foreach (var waiter in kv.Value)
                    {
                        try
                        {
                            if (waiter is ManualResetEventSlim mre)
                                mre.Set();
                            else if (waiter is AsyncWaiter asyncWaiter && asyncWaiter.Completion.TrySetResult(true))
                                DisposeRegistrationWhenComplete(asyncWaiter);
                        }
                        catch
                        {
                            // Ignore exceptions from waiters, as they may have been disposed or already completed
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Blocks the current thread for the specified number of milliseconds.
        /// </summary>
        /// <remarks>If the value of milliseconds is less than or equal to zero, the method returns
        /// immediately without blocking. This method suspends only the calling thread and does not affect other
        /// threads.</remarks>
        /// <param name="milliseconds">The number of milliseconds for which the current thread is to be suspended. Must be greater than zero.</param>
        public static void Sleep(int milliseconds)
        {
            if (milliseconds <= 0) return;

            using var mre = new ManualResetEventSlim(false);
            long due = DateTime.UtcNow.Ticks / TimeSpan.TicksPerMillisecond + milliseconds;

            lock (_sync)
            {
                if (!_schedule.TryGetValue(due, out var list))
                {
                    list = new List<object>();
                    _schedule.Add(due, list);
                }
                list.Add(mre);
            }

            // Wait synchronously
            mre.Wait();
        }

        public static Task SleepAsync(int milliseconds, CancellationToken token = default)
        {
            if (token.IsCancellationRequested)
                return Task.FromCanceled(token);
            if (milliseconds <= 0) return Task.CompletedTask;

            var waiter = new AsyncWaiter { Token = token };
            try
            {
                token.ThrowIfCancellationRequested();
                long due = DateTime.UtcNow.Ticks / TimeSpan.TicksPerMillisecond + milliseconds;

                lock (_sync)
                {
                    if (!_schedule.TryGetValue(due, out var list))
                    {
                        list = new List<object>();
                        _schedule.Add(due, list);
                    }
                    list.Add(waiter);
                }

                if (token.CanBeCanceled)
                {
                    waiter.Registration = token.Register(() => CancelWaiter(waiter));
                    DisposeRegistrationWhenComplete(waiter);
                }
            }
            catch (OperationCanceledException)
            {
                waiter.Completion.TrySetCanceled(token);
            }
            catch (Exception ex)
            {
                waiter.Completion.TrySetException(ex);
            }
            return waiter.Completion.Task;
        }

        private static void CancelWaiter(AsyncWaiter waiter)
        {
            lock (_sync)
            {
                for (int i = 0; i < _schedule.Count; i++)
                {
                    List<object> waiters = _schedule.Values[i];
                    if (!waiters.Remove(waiter))
                        continue;

                    if (waiters.Count == 0)
                        _schedule.RemoveAt(i);
                    break;
                }
            }

            waiter.Completion.TrySetCanceled(waiter.Token);
        }

        private static void DisposeRegistrationWhenComplete(AsyncWaiter waiter)
        {
            _ = waiter.Completion.Task.ContinueWith(
                _ => waiter.Registration.Dispose(),
                CancellationToken.None,
                TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);
        }

        public static void Shutdown()
        {
            List<object> waiters;
            lock (_sync)
            {
                waiters = _schedule.Values.SelectMany(items => items).ToList();
                _schedule.Clear();
                _sharedTimer?.Stop();
                _sharedTimer?.Dispose();
            }

            foreach (object waiter in waiters)
            {
                if (waiter is ManualResetEventSlim mre)
                    mre.Set();
                else if (waiter is AsyncWaiter asyncWaiter && asyncWaiter.Completion.TrySetResult(true))
                    DisposeRegistrationWhenComplete(asyncWaiter);
            }
        }
    }
}