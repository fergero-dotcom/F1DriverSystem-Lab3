using System.Collections.Generic;

namespace F1DriverSystem.Core
{
    /// <summary>
    /// Абстракция аналитических расчётов над гонщиками.
    /// Работает только с переданными данными и не обращается к хранилищу.
    /// </summary>
    public interface IDriverAnalyticsService
    {
        /// <summary>
        /// Отбирает гонщиков указанной команды без учёта регистра.
        /// </summary>
        /// <param name="drivers">Исходный список гонщиков.</param>
        /// <param name="team">Название команды.</param>
        /// <returns>Гонщики команды; пустой список, если название пустое или совпадений нет.</returns>
        List<Driver> FilterByTeam(IEnumerable<Driver> drivers, string team);

        /// <summary>
        /// Вычисляет среднее количество очков.
        /// </summary>
        /// <param name="drivers">Исходный список гонщиков.</param>
        /// <returns>Среднее количество очков (0, если гонщиков нет).</returns>
        double CalculateAveragePoints(IEnumerable<Driver> drivers);
    }
}
