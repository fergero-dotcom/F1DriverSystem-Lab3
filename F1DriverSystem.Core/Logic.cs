using System;
using System.Collections.Generic;
using System.Linq;
using F1DriverSystem.DataAccessLayer;
using Ninject;

namespace F1DriverSystem.Core
{
    /// <summary>
    /// Бизнес-логика системы учёта гонщиков Формулы-1. Реализует интерфейс ILogic.
    /// Класс зависит только от абстракций IUnitOfWork и IDriverAnalyticsService,
    /// конкретные реализации внедряются IoC-контейнером (Ninject) через конструктор.
    /// Расчёты и фильтрация делегируются сервису аналитики.
    /// </summary>
    public class Logic : ILogic
    {
        private readonly IUnitOfWork unitOfWork;
        private readonly IRepository<Driver> repository;
        private readonly IDriverAnalyticsService analytics;

        /// <summary>
        /// Создаёт объект бизнес-логики с внедрёнными зависимостями.
        /// </summary>
        /// <param name="unitOfWork">Единица работы, внедряемая DI-контейнером.</param>
        /// <param name="analytics">Сервис аналитических расчётов.</param>
        [Inject]
        public Logic(IUnitOfWork unitOfWork, IDriverAnalyticsService analytics)
        {
            this.unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
            this.analytics = analytics ?? throw new ArgumentNullException(nameof(analytics));
            repository = unitOfWork.Drivers;
        }

        /// <summary>
        /// Создаёт объект бизнес-логики со стандартным сервисом аналитики.
        /// </summary>
        /// <param name="unitOfWork">Единица работы.</param>
        public Logic(IUnitOfWork unitOfWork) : this(unitOfWork, new DriverAnalyticsService())
        {
        }

        /// <summary>
        /// Находит минимальный свободный идентификатор.
        /// </summary>
        /// <returns>Первый незанятый положительный идентификатор.</returns>
        private int GetNextAvailableId()
        {
            var used = new HashSet<int>(repository.ReadAll().Select(x => x.Id));
            int id = 1;
            while (used.Contains(id)) id++;
            return id;
        }

        /// <summary>
        /// Проверяет корректность данных гонщика.
        /// </summary>
        /// <param name="name">Имя гонщика.</param>
        /// <param name="team">Название команды.</param>
        /// <param name="points">Количество очков.</param>
        /// <returns>true, если данные корректны.</returns>
        private bool IsValid(string name, string team, int points)
        {
            return !string.IsNullOrWhiteSpace(name) &&
                   !string.IsNullOrWhiteSpace(team) && points >= 0;
        }

        /// <summary>
        /// Добавляет нового гонщика и фиксирует изменения единицей работы.
        /// </summary>
        /// <param name="name">Имя гонщика.</param>
        /// <param name="team">Название команды.</param>
        /// <param name="points">Количество очков.</param>
        /// <returns>true, если гонщик успешно добавлен.</returns>
        public bool AddDriver(string name, string team, int points)
        {
            if (!IsValid(name, team, points)) return false;
            repository.Add(new Driver(GetNextAvailableId(), name.Trim(), team.Trim(), points));
            unitOfWork.Save();
            return true;
        }

        /// <summary>
        /// Возвращает список всех гонщиков, отсортированный по идентификатору.
        /// </summary>
        /// <returns>Список гонщиков.</returns>
        public List<Driver> GetAllDrivers()
        {
            return repository.ReadAll().OrderBy(x => x.Id).ToList();
        }

        /// <summary>
        /// Находит гонщика по идентификатору.
        /// </summary>
        /// <param name="id">Идентификатор гонщика.</param>
        /// <returns>Гонщик или null, если он не найден.</returns>
        public Driver FindById(int id)
        {
            return repository.ReadById(id);
        }

        /// <summary>
        /// Удаляет гонщика по идентификатору и фиксирует изменения единицей работы.
        /// </summary>
        /// <param name="id">Идентификатор гонщика.</param>
        /// <returns>true, если гонщик удалён.</returns>
        public bool DeleteDriver(int id)
        {
            bool deleted = repository.Delete(id);
            if (deleted) unitOfWork.Save();
            return deleted;
        }

        /// <summary>
        /// Обновляет данные гонщика и фиксирует изменения единицей работы.
        /// </summary>
        /// <param name="id">Идентификатор гонщика.</param>
        /// <param name="name">Новое имя.</param>
        /// <param name="team">Новая команда.</param>
        /// <param name="points">Новое количество очков.</param>
        /// <returns>true, если данные обновлены.</returns>
        public bool UpdateDriver(int id, string name, string team, int points)
        {
            if (!IsValid(name, team, points) || id <= 0) return false;
            bool updated = repository.Update(new Driver(id, name.Trim(), team.Trim(), points));
            if (updated) unitOfWork.Save();
            return updated;
        }

        /// <summary>
        /// Возвращает гонщиков указанной команды, делегируя отбор сервису аналитики.
        /// </summary>
        /// <param name="team">Название команды.</param>
        /// <returns>Список гонщиков команды.</returns>
        public List<Driver> GetDriversByTeam(string team)
        {
            return analytics.FilterByTeam(repository.ReadAll(), team);
        }

        /// <summary>
        /// Вычисляет среднее количество очков, делегируя расчёт сервису аналитики.
        /// </summary>
        /// <returns>Среднее количество очков (0, если гонщиков нет).</returns>
        public double CalculateAveragePoints()
        {
            return analytics.CalculateAveragePoints(repository.ReadAll());
        }
    }
}
