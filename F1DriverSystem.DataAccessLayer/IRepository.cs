using System.Collections.Generic;
using F1DriverSystem.Models;

namespace F1DriverSystem.DataAccessLayer
{
    /// <summary>
    /// Описывает чтение сущностей без операций изменения.
    /// </summary>
    /// <typeparam name="T">Тип доменной сущности.</typeparam>
    public interface IReadOnlyRepository<T> where T : class, IDomainObject
    {
        /// <summary>
        /// Возвращает все сущности из хранилища.
        /// </summary>
        /// <returns>Список сущностей; пустой список, если записей нет. Никогда не возвращает null.</returns>
        List<T> ReadAll();

        /// <summary>
        /// Находит сущность по идентификатору.
        /// </summary>
        /// <param name="id">Идентификатор сущности.</param>
        /// <returns>Сущность или null, если она не найдена.</returns>
        T ReadById(int id);
    }

    /// <summary>
    /// Описывает добавление, изменение и удаление сущностей.
    /// </summary>
    /// <typeparam name="T">Тип доменной сущности.</typeparam>
    public interface IWriteOnlyRepository<T> where T : class, IDomainObject
    {
        /// <summary>
        /// Добавляет сущность в хранилище.
        /// </summary>
        /// <param name="entity">Добавляемая сущность с положительным идентификатором.</param>
        /// <exception cref="System.ArgumentNullException">Параметр entity равен null.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">Идентификатор сущности не положителен.</exception>
        void Add(T entity);

        /// <summary>
        /// Обновляет сущность в хранилище по её идентификатору.
        /// </summary>
        /// <param name="entity">Сущность с идентификатором существующей записи и новыми значениями.</param>
        /// <returns>true, если запись найдена и обновлена; false, если записи с таким идентификатором нет.</returns>
        /// <exception cref="System.ArgumentNullException">Параметр entity равен null.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">Идентификатор сущности не положителен.</exception>
        bool Update(T entity);

        /// <summary>
        /// Удаляет сущность по идентификатору.
        /// </summary>
        /// <param name="id">Идентификатор сущности.</param>
        /// <returns>true, если запись найдена и удалена; false, если записи с таким идентификатором нет.</returns>
        bool Delete(int id);
    }

    /// <summary>
    /// Объединяет чтение и изменение сущностей.
    /// Если нужна только часть операций, используйте отдельный интерфейс.
    /// </summary>
    /// <typeparam name="T">Тип доменной сущности.</typeparam>
    public interface IRepository<T> : IReadOnlyRepository<T>, IWriteOnlyRepository<T>
        where T : class, IDomainObject
    {
    }
}
