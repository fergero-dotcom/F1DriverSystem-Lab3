using System;
using F1DriverSystem.Core;
using F1DriverSystem.Models;

namespace F1DriverSystem.DataAccessLayer
{
    /// <summary>
    /// Абстракция единицы работы: объединяет репозитории и фиксирует все изменения одной операцией.
    /// Не зависит от способа хранения данных.
    /// </summary>
    public interface IUnitOfWork : IDisposable
    {
        /// <summary>
        /// Репозиторий гонщиков.
        /// </summary>
        IRepository<Driver> Drivers { get; }

        /// <summary>
        /// Репозиторий этапов.
        /// </summary>
        IRepository<Race> Races { get; }

        /// <summary>
        /// Фиксирует все накопленные изменения.
        /// </summary>
        void Save();
    }
}
