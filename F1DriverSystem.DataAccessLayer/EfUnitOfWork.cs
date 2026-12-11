using System;
using System.Data.Entity;
using System.Linq;
using F1DriverSystem.Core;
using F1DriverSystem.Models;

namespace F1DriverSystem.DataAccessLayer
{
    /// <summary>
    /// Единица работы на Entity Framework 6: все репозитории работают через один контекст,
    /// а изменения фиксируются одним вызовом Save.
    /// </summary>
    public sealed class EfUnitOfWork : IUnitOfWork
    {
        private readonly DBContext context;

        /// <summary>
        /// Создаёт единицу работы и гарантирует наличие базы данных.
        /// </summary>
        /// <param name="connectionString">Строка подключения к базе данных.</param>
        public EfUnitOfWork(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("Строка подключения не задана.", nameof(connectionString));
            DatabaseInitializer.EnsureCreated(connectionString);
            context = new DBContext(connectionString);
            Drivers = new EntityRepository<Driver>(context);
            Races = new EntityRepository<Race>(context);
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
        /// Фиксирует все изменения одной операцией и очищает кэш контекста,
        /// чтобы долгоживущий объект (Singleton) не хранил устаревшие данные.
        /// </summary>
        public void Save()
        {
            try
            {
                context.SaveChanges();
            }
            finally
            {
                foreach (var entry in context.ChangeTracker.Entries().ToList())
                    entry.State = EntityState.Detached;
            }
        }

        /// <summary>
        /// Освобождает общий контекст.
        /// </summary>
        public void Dispose()
        {
            context.Dispose();
        }
    }
}
