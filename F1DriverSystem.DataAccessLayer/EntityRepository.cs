using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using F1DriverSystem.Models;

namespace F1DriverSystem.DataAccessLayer
{
    /// <summary>
    /// Репозиторий на основе Entity Framework 6: CRUD-операции через DbContext.
    /// Работает в двух режимах: автономном (свой контекст на каждую операцию, сохранение сразу)
    /// и в составе единицы работы (общий контекст, сохранение выполняет IUnitOfWork.Save).
    /// </summary>
    /// <typeparam name="T">Тип доменной сущности.</typeparam>
    public class EntityRepository<T> : IRepository<T> where T : class, IDomainObject
    {
        private readonly string connectionString;
        private readonly DBContext sharedContext;

        /// <summary>
        /// Создаёт автономный репозиторий с указанной строкой подключения.
        /// </summary>
        /// <param name="connectionString">Строка подключения к базе данных.</param>
        public EntityRepository(string connectionString)
        {
            EntityMap.For<T>();
            this.connectionString = connectionString;
        }

        /// <summary>
        /// Создаёт репозиторий, работающий через общий контекст единицы работы.
        /// </summary>
        /// <param name="context">Общий контекст; его жизненным циклом управляет единица работы.</param>
        public EntityRepository(DBContext context)
        {
            EntityMap.For<T>();
            sharedContext = context ?? throw new ArgumentNullException(nameof(context));
        }

        /// <summary>
        /// Выполняет операцию в нужном контексте. В автономном режиме сразу сохраняет изменения.
        /// </summary>
        /// <typeparam name="TResult">Тип результата операции.</typeparam>
        /// <param name="work">Операция над контекстом.</param>
        /// <returns>Результат операции.</returns>
        private TResult Run<TResult>(Func<DBContext, TResult> work)
        {
            if (sharedContext != null) return work(sharedContext);
            using (var context = new DBContext(connectionString))
            {
                TResult result = work(context);
                context.SaveChanges();
                return result;
            }
        }

        /// <summary>
        /// Добавляет сущность в базу данных.
        /// </summary>
        /// <param name="entity">Добавляемая сущность.</param>
        public void Add(T entity)
        {
            Validate(entity);
            Run(context => { context.Set<T>().Add(entity); return true; });
        }

        /// <summary>
        /// Удаляет сущность из базы данных по идентификатору.
        /// </summary>
        /// <param name="id">Идентификатор сущности.</param>
        /// <returns>true, если сущность удалена.</returns>
        public bool Delete(int id)
        {
            return Run(context =>
            {
                T entity = context.Set<T>().Find(id);
                if (entity == null) return false;
                context.Set<T>().Remove(entity);
                return true;
            });
        }

        /// <summary>
        /// Возвращает все сущности из базы данных, отсортированные по идентификатору.
        /// </summary>
        /// <returns>Список всех сущностей.</returns>
        public List<T> ReadAll()
        {
            return Run(context => context.Set<T>().AsNoTracking().ToList().OrderBy(x => x.ID).ToList());
        }

        /// <summary>
        /// Находит сущность в базе данных по идентификатору.
        /// </summary>
        /// <param name="id">Идентификатор сущности.</param>
        /// <returns>Сущность или null, если она не найдена.</returns>
        public T ReadById(int id)
        {
            return Run(context =>
            {
                T entity = context.Set<T>().Find(id);
                if (entity != null && context.Entry(entity).State == EntityState.Unchanged)
                    context.Entry(entity).State = EntityState.Detached;
                return entity;
            });
        }

        /// <summary>
        /// Обновляет сущность в базе данных.
        /// </summary>
        /// <param name="entity">Сущность с обновлёнными данными.</param>
        /// <returns>true, если сущность обновлена.</returns>
        public bool Update(T entity)
        {
            Validate(entity);
            return Run(context =>
            {
                T stored = context.Set<T>().Find(entity.ID);
                if (stored == null) return false;
                context.Entry(stored).CurrentValues.SetValues(entity);
                return true;
            });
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
