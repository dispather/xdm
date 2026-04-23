using System;
using System.Threading;

namespace XDM.Core
{
    public class CancelFlag : IDisposable
    {
        public static CancelFlag None = new CancelFlag();

        private bool _cancelled = false;
        private ReaderWriterLockSlim locker = new(LockRecursionPolicy.SupportsRecursion);
        private volatile bool _disposed = false;

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _cancelled = true;
            try { locker.Dispose(); } catch { }
            GC.SuppressFinalize(this);
        }

        public void Cancel()
        {
            if (_disposed) return;
            try
            {
                locker.EnterWriteLock();
                this._cancelled = true;
            }
            catch (ObjectDisposedException) { }
            finally
            {
                try { locker.ExitWriteLock(); } catch { }
            }
        }

        public bool IsCancellationRequested
        {
            get
            {
                if (_disposed) return true;
                try
                {
                    locker.EnterReadLock();
                    return this._cancelled;
                }
                catch (ObjectDisposedException)
                {
                    return true;
                }
                finally
                {
                    try { locker.ExitReadLock(); } catch { }
                }
            }
        }

        public void ThrowIfCancellationRequested()
        {
            if (_disposed) throw new OperationCanceledException();
            try
            {
                locker.EnterReadLock();
                if (this._cancelled)
                {
                    throw new OperationCanceledException();
                }
            }
            catch (ObjectDisposedException)
            {
                throw new OperationCanceledException();
            }
            finally
            {
                try { locker.ExitReadLock(); } catch { }
            }
        }
    }
}
