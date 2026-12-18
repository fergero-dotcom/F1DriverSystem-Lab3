using System;
using F1DriverSystem.Core;
using F1DriverSystem.Models;

namespace F1DriverSystem.DataAccessLayer
{
    /// <summary>Общий EF-контекст: Save сохраняет группу изменений, Rollback отменяет её.</summary>
    public sealed class EfUnitOfWork : ITransactionalUnitOfWork
    {
        private readonly DBContext context;
        private bool disposed;

        public EfUnitOfWork(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("Строка подключения не задана.", nameof(connectionString));
            DatabaseInitializer.EnsureCreated(connectionString);
            context = new DBContext(connectionString);
            Drivers = new EntityRepository<Driver>(context);
            Races = new EntityRepository<Race>(context);
        }

        public IRepository<Driver> Drivers { get; private set; }
        public IRepository<Race> Races { get; private set; }

        /// <summary>EF сохраняет группу в транзакции; после успеха или ошибки очищает отслеживание.</summary>
        public void Save()
        {
            EnsureNotDisposed();
            try { context.SaveChanges(); }
            finally { EntityRepository<Driver>.ClearPending(context); }
        }

        public void Rollback()
        {
            EnsureNotDisposed();
            EntityRepository<Driver>.ClearPending(context);
        }

        public void Dispose()
        {
            if (disposed) return;
            try { Rollback(); }
            finally
            {
                disposed = true;
                context.Dispose();
            }
        }

        private void EnsureNotDisposed()
        {
            if (disposed) throw new ObjectDisposedException(nameof(EfUnitOfWork));
        }
    }
}
