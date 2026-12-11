using F1DriverSystem.Core;
using F1DriverSystem.DataAccessLayer;
using F1DriverSystem.Models;

namespace F1DriverSystem.Tests
{
    /// <summary>
    /// Единица работы в памяти для юнит-тестов: репозитории без базы данных, счётчик вызовов Save.
    /// </summary>
    internal sealed class MemoryUnitOfWork : IUnitOfWork
    {
        /// <summary>
        /// Создаёт пустую единицу работы.
        /// </summary>
        public MemoryUnitOfWork()
        {
            Drivers = new MemoryRepository<Driver>();
            Races = new MemoryRepository<Race>();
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
        /// Количество вызовов Save; нужно, чтобы тесты могли проверить фиксацию изменений.
        /// </summary>
        public int SaveCount { get; private set; }

        /// <summary>
        /// Данные хранятся в памяти сразу, поэтому Save лишь увеличивает счётчик.
        /// </summary>
        public void Save()
        {
            SaveCount++;
        }

        /// <summary>
        /// Нечего освобождать: ресурсов нет.
        /// </summary>
        public void Dispose()
        {
        }
    }
}
