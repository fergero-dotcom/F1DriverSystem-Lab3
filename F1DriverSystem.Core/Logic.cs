using System;
using System.Collections.Generic;
using System.Linq;
using F1DriverSystem.DataAccessLayer;
using Ninject;

namespace F1DriverSystem.Core
{
    /// <summary>
    /// Управляет гонщиками через внедрённый репозиторий и единицу работы.
    /// Расчёты и фильтрацию делегирует сервису аналитики.
    /// </summary>
    public class Logic : ILogic
    {
        private readonly IUnitOfWork unitOfWork;
        private readonly IRepository<Driver> repository;
        private readonly IDriverAnalyticsService analytics;

        /// <summary>Получает зависимости через конструктор; репозиторий принадлежит указанной единице работы.</summary>
        /// <param name="repository">Репозиторий гонщиков.</param>
        /// <param name="unitOfWork">Единица работы, фиксирующая изменения репозитория.</param>
        /// <param name="analytics">Сервис аналитических расчётов.</param>
        [Inject]
        public Logic(IRepository<Driver> repository, IUnitOfWork unitOfWork,
            IDriverAnalyticsService analytics)
        {
            this.repository = repository ?? throw new ArgumentNullException(nameof(repository));
            this.unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
            this.analytics = analytics ?? throw new ArgumentNullException(nameof(analytics));
            if (!ReferenceEquals(repository, unitOfWork.Drivers))
                throw new ArgumentException("Репозиторий должен принадлежать переданной единице работы.", nameof(repository));
        }

        /// <summary>Сохраняет совместимость с клиентами, передающими единицу работы и аналитику.</summary>
        public Logic(IUnitOfWork unitOfWork, IDriverAnalyticsService analytics)
            : this((unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).Drivers,
                unitOfWork, analytics)
        {
        }

        /// <summary>Создаёт бизнес-логику со стандартным сервисом аналитики.</summary>
        public Logic(IUnitOfWork unitOfWork) : this(unitOfWork, new DriverAnalyticsService())
        {
        }

        /// <summary>Возвращает первый незанятый положительный идентификатор.</summary>
        private int GetNextAvailableId()
        {
            var used = new HashSet<int>(repository.ReadAll().Select(x => x.Id));
            int id = 1;
            while (used.Contains(id)) id++;
            return id;
        }

        /// <summary>Проверяет обязательные строки и неотрицательное количество очков.</summary>
        private bool IsValid(string name, string team, int points)
        {
            return !string.IsNullOrWhiteSpace(name) &&
                   !string.IsNullOrWhiteSpace(team) && points >= 0;
        }

        /// <summary>Добавляет гонщика и сохраняет изменения; возвращает false при некорректных данных.</summary>
        public bool AddDriver(string name, string team, int points)
        {
            if (!IsValid(name, team, points)) return false;
            repository.Add(new Driver(GetNextAvailableId(), name.Trim(), team.Trim(), points));
            unitOfWork.Save();
            return true;
        }

        /// <summary>Возвращает всех гонщиков по возрастанию идентификатора.</summary>
        public List<Driver> GetAllDrivers()
        {
            return repository.ReadAll().OrderBy(x => x.Id).ToList();
        }

        /// <summary>Возвращает гонщика по идентификатору или null, если запись не найдена.</summary>
        public Driver FindById(int id)
        {
            return repository.ReadById(id);
        }

        /// <summary>Удаляет гонщика и сохраняет изменения; возвращает false, если запись не найдена.</summary>
        public bool DeleteDriver(int id)
        {
            bool deleted = repository.Delete(id);
            if (deleted) unitOfWork.Save();
            return deleted;
        }

        /// <summary>Обновляет гонщика; возвращает false при некорректных данных или отсутствии записи.</summary>
        public bool UpdateDriver(int id, string name, string team, int points)
        {
            if (!IsValid(name, team, points) || id <= 0) return false;
            bool updated = repository.Update(new Driver(id, name.Trim(), team.Trim(), points));
            if (updated) unitOfWork.Save();
            return updated;
        }

        /// <summary>Возвращает гонщиков указанной команды с помощью сервиса аналитики.</summary>
        public List<Driver> GetDriversByTeam(string team)
        {
            return analytics.FilterByTeam(repository.ReadAll(), team);
        }

        /// <summary>Возвращает среднее количество очков; для пустого списка возвращает 0.</summary>
        public double CalculateAveragePoints()
        {
            return analytics.CalculateAveragePoints(repository.ReadAll());
        }
    }
}
