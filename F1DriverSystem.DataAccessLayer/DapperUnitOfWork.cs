using System;
using System.Data;
using System.Data.SqlClient;
using F1DriverSystem.Core;
using F1DriverSystem.Models;

namespace F1DriverSystem.DataAccessLayer
{
    /// <summary>
    /// Общее SQL-подключение. Транзакция начинается при записи, а не при чтении.
    /// </summary>
    internal sealed class DapperSession : IDisposable
    {
        private readonly SqlConnection connection;
        private SqlTransaction transaction;
        private bool disposed;
        private bool faulted;

        public DapperSession(string connectionString) { connection = new SqlConnection(connectionString); }
        public bool HasTransaction { get { return transaction != null; } }

        private void EnsureAvailable()
        {
            if (disposed) throw new ObjectDisposedException(nameof(DapperSession));
            if (faulted) throw new InvalidOperationException("Сессия повреждена после ошибки отката. Создайте новую единицу работы.");
        }

        public TResult Run<TResult>(Func<IDbConnection, IDbTransaction, TResult> work, bool write)
        {
            EnsureAvailable();
            bool started = false;
            try
            {
                if (connection.State != ConnectionState.Open) connection.Open();
                if (write && transaction == null)
                {
                    transaction = connection.BeginTransaction();
                    started = true;
                }
                TResult result = work(connection, transaction);
                // Неуспешная запись без предыдущих изменений не оставляет пустую транзакцию.
                if (started && result is bool && !(bool)(object)result) Rollback();
                return result;
            }
            catch
            {
                try { Rollback(); } catch { /* Сохраняем исходную ошибку; сессия помечена повреждённой. */ }
                throw;
            }
        }

        public void Commit()
        {
            EnsureAvailable();
            if (transaction == null) return;
            try { transaction.Commit(); }
            catch
            {
                try { Rollback(); } catch { }
                throw;
            }
            finally
            {
                if (transaction != null)
                {
                    transaction.Dispose();
                    transaction = null;
                }
            }
        }

        public void Rollback()
        {
            EnsureAvailable();
            if (transaction == null) return;
            SqlTransaction pending = transaction;
            transaction = null;
            try
            {
                // При серверном откате или разрыве соединения транзакция уже завершена.
                if (pending.Connection != null) pending.Rollback();
            }
            catch
            {
                faulted = true;
                connection.Close();
                throw;
            }
            finally { pending.Dispose(); }
        }

        public void Dispose()
        {
            if (disposed) return;
            try { if (!faulted) Rollback(); }
            finally
            {
                disposed = true;
                connection.Dispose();
            }
        }
    }

    /// <summary>
    /// Объединяет репозитории в одной SQL-транзакции. Не поддерживает параллельные вызовы.
    /// </summary>
    public sealed class DapperUnitOfWork : ITransactionalUnitOfWork
    {
        private readonly DapperSession session;

        public DapperUnitOfWork(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("Строка подключения не задана.", nameof(connectionString));
            DatabaseInitializer.EnsureCreated(connectionString);
            session = new DapperSession(connectionString);
            Drivers = new DapperRepository<Driver>(session);
            Races = new DapperRepository<Race>(session);
        }

        public IRepository<Driver> Drivers { get; private set; }
        public IRepository<Race> Races { get; private set; }
        /// <summary>
        /// Показывает, есть ли транзакция, не открывая подключение.
        /// </summary>
        public bool HasActiveTransaction { get { return session.HasTransaction; } }
        public void Save() { session.Commit(); }
        public void Rollback() { session.Rollback(); }
        public void Dispose() { session.Dispose(); }
    }
}
