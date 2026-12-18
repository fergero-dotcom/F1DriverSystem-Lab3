namespace F1DriverSystem.DataAccessLayer
{
    /// <summary>
    /// Единица работы с откатом для последовательных вызовов.
    /// Чтение учитывает свои изменения; Save сохраняет их во всех репозиториях, Rollback и Dispose отменяют.
    /// Ошибка хранилища отменяет текущие изменения, ошибка аргумента до обращения к нему — нет.
    /// </summary>
    public interface ITransactionalUnitOfWork : IUnitOfWork
    {
        /// <summary>
        /// Отменяет изменения после последнего Save. Если изменений нет, ничего не делает.
        /// </summary>
        void Rollback();
    }
}
