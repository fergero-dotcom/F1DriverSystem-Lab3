using System;
using System.Data;
using System.Data.SqlClient;
using F1DriverSystem.Core;
using F1DriverSystem.Models;

namespace F1DriverSystem.DataAccessLayer
{
    /// <summary>
    /// Общая сессия Dapper: одно подключение и текущая транзакция для всех репозиториев единицы работы.
    /// </summary>
    internal sealed class DapperSession : IDisposable
    {
        private readonly SqlConnection connection;
        private SqlTransaction transaction;

        /// <summary>
        /// Создаёт сессию с указанной строкой подключения. Подключение открывается при первом обращении.
        /// </summary>
        /// <param name="connectionString">Строка подключения к базе данных.</param>
        public DapperSession(string connectionString)
        {
            connection = new SqlConnection(connectionString);
        }

        /// <summary>
        /// Открытое подключение к базе данных.
        /// </summary>
        public IDbConnection Connection
        {
            get
            {
                if (connection.State != ConnectionState.Open) connection.Open();
                return connection;
            }
        }

        /// <summary>
        /// Текущая транзакция; создаётся при первом обращении после предыдущей фиксации.
        /// </summary>
        public IDbTransaction Transaction
        {
            get
            {
                IDbConnection opened = Connection;
                if (transaction == null) transaction = connection.BeginTransaction();
                return transaction;
            }
        }

        /// <summary>
        /// Фиксирует текущую транзакцию. Если транзакции нет, ничего не делает.
        /// </summary>
        public void Commit()
        {
            if (transaction == null) return;
            try
            {
                transaction.Commit();
            }
            finally
            {
                transaction.Dispose();
                transaction = null;
            }
        }

        /// <summary>
        /// Отменяет текущую транзакцию. Если транзакции нет, ничего не делает.
        /// </summary>
        public void Rollback()
        {
            if (transaction == null) return;
            try
            {
                transaction.Rollback();
            }
            catch (InvalidOperationException)
            {
            }
            finally
            {
                transaction.Dispose();
                transaction = null;
            }
        }

        /// <summary>
        /// Отменяет незафиксированные изменения и закрывает подключение.
        /// </summary>
        public void Dispose()
        {
            Rollback();
            connection.Dispose();
        }
    }

    /// <summary>
    /// Единица работы на Dapper: все репозитории работают через одно подключение и транзакцию,
    /// а изменения фиксируются одним вызовом Save.
    /// </summary>
    public sealed class DapperUnitOfWork : IUnitOfWork
    {
        private readonly DapperSession session;

        /// <summary>
        /// Создаёт единицу работы и гарантирует наличие базы данных.
        /// </summary>
        /// <param name="connectionString">Строка подключения к базе данных.</param>
        public DapperUnitOfWork(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("Строка подключения не задана.", nameof(connectionString));
            DatabaseInitializer.EnsureCreated(connectionString);
            session = new DapperSession(connectionString);
            Drivers = new DapperRepository<Driver>(session);
            Races = new DapperRepository<Race>(session);
        }

        /// <summary>
        /// Репозиторий гонщиков.
        /// </summary>
        public IRepository<Driver> Drivers { get; private set; }

        /// <summary>
        /// Репозиторий этапов.
        /// </summary>
        public IRepository<Race> Races { get; private set; }

        /// <summary>
        /// Фиксирует все изменения текущей транзакции одной операцией.
        /// </summary>
        public void Save()
        {
            session.Commit();
        }

        /// <summary>
        /// Освобождает общее подключение.
        /// </summary>
        public void Dispose()
        {
            session.Dispose();
        }
    }
}
