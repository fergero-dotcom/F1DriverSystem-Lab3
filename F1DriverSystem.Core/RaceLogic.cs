using System;
using System.Collections.Generic;
using System.Linq;
using F1DriverSystem.DataAccessLayer;
using F1DriverSystem.Models;

namespace F1DriverSystem.Core
{
    /// <summary>
    /// Бизнес-логика каталога этапов (Гран-при). Реализует интерфейс IRaceLogic.
    /// Класс зависит только от абстракции IUnitOfWork, конкретная реализация
    /// внедряется IoC-контейнером (Ninject) через конструктор.
    /// </summary>
    public class RaceLogic : IRaceLogic
    {
        private readonly IUnitOfWork unitOfWork;
        private readonly IRepository<Race> repository;

        /// <summary>
        /// Создаёт объект бизнес-логики с внедрённой единицей работы.
        /// </summary>
        /// <param name="unitOfWork">Единица работы, внедряемая DI-контейнером.</param>
        public RaceLogic(IUnitOfWork unitOfWork)
        {
            this.unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
            repository = unitOfWork.Races;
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
        /// Возвращает список всех этапов, отсортированный по идентификатору.
        /// </summary>
        /// <returns>Список этапов.</returns>
        public List<Race> GetAllRaces()
        {
            return repository.ReadAll().OrderBy(x => x.Id).ToList();
        }

        /// <summary>
        /// Находит этап по идентификатору.
        /// </summary>
        /// <param name="id">Идентификатор этапа.</param>
        /// <returns>Этап или null, если он не найден.</returns>
        public Race FindById(int id)
        {
            return repository.ReadById(id);
        }

        /// <summary>
        /// Добавляет новый этап и фиксирует изменения единицей работы.
        /// </summary>
        /// <param name="name">Название этапа.</param>
        /// <param name="country">Страна проведения.</param>
        /// <param name="laps">Количество кругов.</param>
        /// <returns>true, если этап успешно добавлен.</returns>
        public bool AddRace(string name, string country, int laps)
        {
            if (!IsValid(name, country, laps)) return false;
            repository.Add(new Race(GetNextAvailableId(), name.Trim(), country.Trim(), laps));
            unitOfWork.Save();
            return true;
        }

        /// <summary>
        /// Обновляет данные этапа и фиксирует изменения единицей работы.
        /// </summary>
        /// <param name="id">Идентификатор этапа.</param>
        /// <param name="name">Новое название.</param>
        /// <param name="country">Новая страна проведения.</param>
        /// <param name="laps">Новое количество кругов.</param>
        /// <returns>true, если данные обновлены.</returns>
        public bool UpdateRace(int id, string name, string country, int laps)
        {
            if (!IsValid(name, country, laps) || id <= 0) return false;
            bool updated = repository.Update(new Race(id, name.Trim(), country.Trim(), laps));
            if (updated) unitOfWork.Save();
            return updated;
        }

        /// <summary>
        /// Удаляет этап по идентификатору и фиксирует изменения единицей работы.
        /// </summary>
        /// <param name="id">Идентификатор этапа.</param>
        /// <returns>true, если этап удалён.</returns>
        public bool DeleteRace(int id)
        {
            bool deleted = repository.Delete(id);
            if (deleted) unitOfWork.Save();
            return deleted;
        }

        /// <summary>
        /// Проверяет корректность данных этапа.
        /// </summary>
        /// <param name="name">Название этапа.</param>
        /// <param name="country">Страна проведения.</param>
        /// <param name="laps">Количество кругов.</param>
        /// <returns>true, если данные корректны.</returns>
        private static bool IsValid(string name, string country, int laps)
        {
            return !string.IsNullOrWhiteSpace(name) &&
                   !string.IsNullOrWhiteSpace(country) && laps > 0;
        }
    }
}
