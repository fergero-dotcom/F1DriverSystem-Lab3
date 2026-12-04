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
    /// Репозиторий на основе Dapper: CRUD-операции выполняются SQL-запросами.
    /// Работает в двух режимах: автономном (своё подключение на каждую операцию, запись сразу)
    /// и в составе единицы работы (общее подключение и транзакция, фиксация в IUnitOfWork.Save).
    /// </summary>
    /// <typeparam name="T">Тип доменной сущности.</typeparam>
    public class DapperRepository<T> : IRepository<T> where T : class, IDomainObject
    {
        private readonly string connectionString;
        private readonly DapperSession session;
        private readonly EntityMap map;

        /// <summary>
        /// Создаёт автономный репозиторий с указанной строкой подключения.
        /// </summary>
        /// <param name="connectionString">Строка подключения к базе данных.</param>
        public DapperRepository(string connectionString)
        {
            this.connectionString = connectionString;
            map = EntityMap.For<T>();
        }

        /// <summary>
        /// Создаёт репозиторий, работающий через общую сессию единицы работы.
        /// </summary>
        /// <param name="session">Общее подключение с транзакцией; его жизненным циклом управляет единица работы.</param>
        internal DapperRepository(DapperSession session)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            map = EntityMap.For<T>();
        }

        /// <summary>
        /// Выполняет операцию в нужном подключении: в автономном режиме — своё, без транзакции;
        /// в режиме единицы работы — общее, в рамках текущей транзакции.
        /// </summary>
        /// <typeparam name="TResult">Тип результата операции.</typeparam>
        /// <param name="work">Операция над подключением и транзакцией.</param>
        /// <returns>Результат операции.</returns>
        private TResult Run<TResult>(Func<IDbConnection, IDbTransaction, TResult> work)
        {
            if (session != null) return work(session.Connection, session.Transaction);
            using (var connection = new SqlConnection(connectionString))
                return work(connection, null);
        }

        /// <summary>
        /// Добавляет сущность в базу данных.
        /// </summary>
        /// <param name="entity">Добавляемая сущность.</param>
        public void Add(T entity)
        {
            Validate(entity);
            Run((connection, transaction) => connection.Execute(
                "INSERT INTO " + map.Table + " (" + map.Columns + ") VALUES (" + map.Parameters + ")",
                entity, transaction));
        }

        /// <summary>
        /// Удаляет сущность из базы данных по идентификатору.
        /// </summary>
        /// <param name="id">Идентификатор сущности.</param>
        /// <returns>true, если сущность удалена.</returns>
        public bool Delete(int id)
        {
            return Run((connection, transaction) => connection.Execute(
                "DELETE FROM " + map.Table + " WHERE [Id]=@Id", new { Id = id }, transaction) > 0);
        }

        /// <summary>
        /// Возвращает все сущности из базы данных, отсортированные по идентификатору.
        /// </summary>
        /// <returns>Список всех сущностей.</returns>
        public List<T> ReadAll()
        {
            return Run((connection, transaction) => connection.Query<T>(
                "SELECT " + map.Columns + " FROM " + map.Table + " ORDER BY [Id]",
                null, transaction).ToList());
        }

        /// <summary>
        /// Находит сущность в базе данных по идентификатору.
        /// </summary>
        /// <param name="id">Идентификатор сущности.</param>
        /// <returns>Сущность или null, если она не найдена.</returns>
        public T ReadById(int id)
        {
            return Run((connection, transaction) => connection.QuerySingleOrDefault<T>(
                "SELECT " + map.Columns + " FROM " + map.Table + " WHERE [Id]=@Id",
                new { Id = id }, transaction));
        }

        /// <summary>
        /// Обновляет сущность в базе данных.
        /// </summary>
        /// <param name="entity">Сущность с обновлёнными данными.</param>
        /// <returns>true, если сущность обновлена.</returns>
        public bool Update(T entity)
        {
            Validate(entity);
            return Run((connection, transaction) => connection.Execute(
                "UPDATE " + map.Table + " SET " + map.Assignments + " WHERE [Id]=@Id",
                entity, transaction) > 0);
        }

        /// <summary>
        /// Проверяет корректность сущности перед записью в базу данных.
        /// </summary>
        /// <param name="entity">Проверяемая сущность.</param>
        private static void Validate(T entity)
        {
            if (entity == null) throw new ArgumentNullException(nameof(entity));
            if (entity.ID <= 0) throw new ArgumentOutOfRangeException(nameof(entity), "ID должен быть положительным.");
        }
    }
}
