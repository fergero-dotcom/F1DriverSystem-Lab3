using System;
using System.Collections.Generic;
using System.Linq;
using F1DriverSystem.DataAccessLayer;
using F1DriverSystem.Models;
using Ninject;

namespace F1DriverSystem.Core
{
    /// <summary>Управляет каталогом этапов через внедрённый репозиторий и единицу работы.</summary>
    public class RaceLogic : IRaceLogic
    {
        private readonly IUnitOfWork unitOfWork;
        private readonly IRepository<Race> repository;

        /// <summary>Получает репозиторий этапов и единицу работы, которой он принадлежит.</summary>
        /// <param name="repository">Репозиторий этапов.</param>
        /// <param name="unitOfWork">Единица работы, фиксирующая изменения репозитория.</param>
        [Inject]
        public RaceLogic(IRepository<Race> repository, IUnitOfWork unitOfWork)
        {
            this.repository = repository ?? throw new ArgumentNullException(nameof(repository));
            this.unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
            if (!ReferenceEquals(repository, unitOfWork.Races))
                throw new ArgumentException("Репозиторий должен принадлежать переданной единице работы.", nameof(repository));
        }

        /// <summary>Сохраняет совместимость с клиентами, передающими только единицу работы.</summary>
        public RaceLogic(IUnitOfWork unitOfWork)
            : this((unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork))).Races, unitOfWork)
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

        /// <summary>Возвращает все этапы по возрастанию идентификатора.</summary>
        public List<Race> GetAllRaces()
        {
            return repository.ReadAll().OrderBy(x => x.Id).ToList();
        }

        /// <summary>Возвращает этап по идентификатору или null, если запись не найдена.</summary>
        public Race FindById(int id)
        {
            return repository.ReadById(id);
        }

        /// <summary>Добавляет этап и сохраняет изменения; возвращает false при некорректных данных.</summary>
        public bool AddRace(string name, string country, int laps)
        {
            if (!IsValid(name, country, laps)) return false;
            repository.Add(new Race(GetNextAvailableId(), name.Trim(), country.Trim(), laps));
            unitOfWork.Save();
            return true;
        }

        /// <summary>Обновляет этап; возвращает false при некорректных данных или отсутствии записи.</summary>
        public bool UpdateRace(int id, string name, string country, int laps)
        {
            if (!IsValid(name, country, laps) || id <= 0) return false;
            bool updated = repository.Update(new Race(id, name.Trim(), country.Trim(), laps));
            if (updated) unitOfWork.Save();
            return updated;
        }

        /// <summary>Удаляет этап и сохраняет изменения; возвращает false, если запись не найдена.</summary>
        public bool DeleteRace(int id)
        {
            bool deleted = repository.Delete(id);
            if (deleted) unitOfWork.Save();
            return deleted;
        }

        /// <summary>Проверяет обязательные строки и положительное количество кругов.</summary>
        private static bool IsValid(string name, string country, int laps)
        {
            return !string.IsNullOrWhiteSpace(name) &&
                   !string.IsNullOrWhiteSpace(country) && laps > 0;
        }
    }
}
