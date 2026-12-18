using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using Dapper;
using F1DriverSystem.Models;

namespace F1DriverSystem.DataAccessLayer
{
    /// <summary>
    /// SQL-репозиторий: автономная запись фиксируется сразу; внутри UoW — только при Save.
    /// Чтение возвращает независимые объекты и видит собственные изменения текущей транзакции.
    /// </summary>
    public class DapperRepository<T> : IRepository<T> where T : class, IDomainObject
    {
        private readonly string connectionString;
        private readonly DapperSession session;
        private readonly EntityMap map;

        public DapperRepository(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("Строка подключения не задана.", nameof(connectionString));
            this.connectionString = connectionString;
            map = EntityMap.For<T>();
        }

        internal DapperRepository(DapperSession session)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            map = EntityMap.For<T>();
        }

        private TResult Run<TResult>(Func<IDbConnection, IDbTransaction, TResult> work, bool write = false)
        {
            if (session != null) return session.Run(work, write);
            using (var connection = new SqlConnection(connectionString))
                return work(connection, null);
        }

        public void Add(T entity)
        {
            Validate(entity);
            Run((connection, transaction) => connection.Execute(
                "INSERT INTO " + map.Table + " (" + map.Columns + ") VALUES (" + map.Parameters + ")",
                entity, transaction), true);
        }

        public bool Delete(int id)
        {
            return Run((connection, transaction) => connection.Execute(
                "DELETE FROM " + map.Table + " WHERE [Id]=@Id", new { Id = id }, transaction) > 0, true);
        }

        public List<T> ReadAll()
        {
            return Run((connection, transaction) => connection.Query<T>(
                "SELECT " + map.Columns + " FROM " + map.Table + " ORDER BY [Id]",
                null, transaction).ToList());
        }

        public T ReadById(int id)
        {
            return Run((connection, transaction) => connection.QuerySingleOrDefault<T>(
                "SELECT " + map.Columns + " FROM " + map.Table + " WHERE [Id]=@Id",
                new { Id = id }, transaction));
        }

        public bool Update(T entity)
        {
            Validate(entity);
            return Run((connection, transaction) => connection.Execute(
                "UPDATE " + map.Table + " SET " + map.Assignments + " WHERE [Id]=@Id",
                entity, transaction) > 0, true);
        }

        private static void Validate(T entity)
        {
            if (entity == null) throw new ArgumentNullException(nameof(entity));
            if (entity.ID <= 0) throw new ArgumentOutOfRangeException(nameof(entity), "ID должен быть положительным.");
        }
    }
}
