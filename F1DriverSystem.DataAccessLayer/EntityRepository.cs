using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using F1DriverSystem.Models;

namespace F1DriverSystem.DataAccessLayer
{
    /// <summary>
    /// Репозиторий EF для плоских сущностей. Чтение возвращает копии с учётом своих изменений.
    /// Без UoW запись сохраняется сразу, с UoW — при Save. Связанные объекты не копируются.
    /// </summary>
    public class EntityRepository<T> : IRepository<T> where T : class, IDomainObject
    {
        private readonly string connectionString;
        private readonly DBContext sharedContext;

        public EntityRepository(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("Строка подключения не задана.", nameof(connectionString));
            this.connectionString = connectionString;
        }

        /// <summary>
        /// Общий контекст и сохранение контролирует вызывающий код.
        /// </summary>
        public EntityRepository(DBContext context)
        {
            sharedContext = context ?? throw new ArgumentNullException(nameof(context));
        }

        private TResult Run<TResult>(Func<DBContext, TResult> work)
        {
            if (sharedContext != null)
            {
                try { return work(sharedContext); }
                catch
                {
                    ClearPending(sharedContext);
                    throw;
                }
            }
            using (var context = new DBContext(connectionString))
            {
                TResult result = work(context);
                context.SaveChanges();
                return result;
            }
        }

        internal static void ClearPending(DBContext context)
        {
            foreach (var entry in context.ChangeTracker.Entries().ToList())
                entry.State = EntityState.Detached;
        }

        private static T Snapshot(DBContext context, T entity)
        {
            return (T)context.Entry(entity).CurrentValues.ToObject();
        }

        private static T FindCurrent(DBContext context, int id)
        {
            var tracked = context.ChangeTracker.Entries<T>().SingleOrDefault(x => x.Entity.ID == id);
            if (tracked != null)
                return tracked.State == EntityState.Deleted ? null : tracked.Entity;
            return context.Set<T>().Find(id);
        }

        /// <summary>
        /// Добавляет копию сущности. При работе с UoW сохраняет её после Save.
        /// </summary>
        public void Add(T entity)
        {
            Validate(entity);
            Run(context =>
            {
                var deleted = context.ChangeTracker.Entries<T>()
                    .SingleOrDefault(x => x.Entity.ID == entity.ID && x.State == EntityState.Deleted);
                if (deleted != null)
                {
                    deleted.CurrentValues.SetValues(entity);
                    deleted.State = EntityState.Modified;
                }
                else
                {
                    if (FindCurrent(context, entity.ID) != null)
                        throw new InvalidOperationException("Сущность с таким ID уже существует.");
                    T copy = context.Set<T>().Create();
                    context.Set<T>().Add(copy);
                    context.Entry(copy).CurrentValues.SetValues(entity);
                }
                return true;
            });
        }

        /// <summary>
        /// Удаляет запись. Возвращает false, если записи нет или она уже удалена.
        /// </summary>
        public bool Delete(int id)
        {
            return Run(context =>
            {
                T stored = FindCurrent(context, id);
                if (stored == null) return false;
                context.Set<T>().Remove(stored);
                return true;
            });
        }

        /// <summary>
        /// Возвращает копии по ID с учётом добавлений, изменений и удалений.
        /// </summary>
        public List<T> ReadAll()
        {
            return Run(context =>
            {
                var result = context.Set<T>().AsNoTracking().ToList().ToDictionary(x => x.ID);
                foreach (var entry in context.ChangeTracker.Entries<T>().ToList())
                {
                    if (entry.State == EntityState.Deleted) result.Remove(entry.Entity.ID);
                    else if (entry.State == EntityState.Added || entry.State == EntityState.Modified)
                        result[entry.Entity.ID] = (T)entry.CurrentValues.ToObject();
                }
                return result.Values.OrderBy(x => x.ID).ToList();
            });
        }

        /// <summary>
        /// Возвращает копию записи или null, если она не найдена.
        /// </summary>
        public T ReadById(int id)
        {
            return Run(context =>
            {
                T stored = FindCurrent(context, id);
                if (stored == null) return null;
                T copy = Snapshot(context, stored);
                if (context.Entry(stored).State == EntityState.Unchanged)
                    context.Entry(stored).State = EntityState.Detached;
                return copy;
            });
        }

        /// <summary>
        /// Обновляет запись. Возвращает false, если она не найдена.
        /// </summary>
        public bool Update(T entity)
        {
            Validate(entity);
            return Run(context =>
            {
                T stored = FindCurrent(context, entity.ID);
                if (stored == null) return false;
                context.Entry(stored).CurrentValues.SetValues(entity);
                return true;
            });
        }

        private static void Validate(T entity)
        {
            if (entity == null) throw new ArgumentNullException(nameof(entity));
            if (entity.ID <= 0) throw new ArgumentOutOfRangeException(nameof(entity), "ID должен быть положительным.");
        }
    }
}
