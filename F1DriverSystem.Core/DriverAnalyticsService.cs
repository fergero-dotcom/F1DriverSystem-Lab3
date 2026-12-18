using System;
using System.Collections.Generic;
using System.Linq;

namespace F1DriverSystem.Core
{
    /// <summary>
    /// Стандартная реализация аналитических расчётов над гонщиками.
    /// </summary>
    public class DriverAnalyticsService : IDriverAnalyticsService
    {
        /// <summary>
        /// Отбирает гонщиков указанной команды без учёта регистра.
        /// </summary>
        /// <param name="drivers">Исходный список гонщиков.</param>
        /// <param name="team">Название команды.</param>
        /// <returns>Гонщики команды; пустой список, если название пустое или совпадений нет.</returns>
        public List<Driver> FilterByTeam(IEnumerable<Driver> drivers, string team)
        {
            if (drivers == null) throw new ArgumentNullException(nameof(drivers));
            if (string.IsNullOrWhiteSpace(team)) return new List<Driver>();
            string wanted = team.Trim();
            return drivers.Where(x =>
                string.Equals(x.Team, wanted, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        /// <summary>
        /// Вычисляет среднее количество очков.
        /// </summary>
        /// <param name="drivers">Исходный список гонщиков.</param>
        /// <returns>Среднее количество очков (0, если гонщиков нет).</returns>
        public double CalculateAveragePoints(IEnumerable<Driver> drivers)
        {
            if (drivers == null) throw new ArgumentNullException(nameof(drivers));
            var list = drivers.ToList();
            return list.Count == 0 ? 0 : list.Average(x => (double)x.Points);
        }
    }
}
