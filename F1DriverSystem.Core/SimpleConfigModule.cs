using System;
using System.Configuration;
using F1DriverSystem.DataAccessLayer;
using Ninject.Modules;

namespace F1DriverSystem.Core
{
    /// <summary>Регистрирует единицу работы, сервис аналитики и бизнес-логику в Ninject.</summary>
    public class SimpleConfigModule : NinjectModule
    {
        public override void Load()
        {
            string provider = ConfigurationManager.AppSettings["RepositoryProvider"] ?? "EF";
            if (!string.Equals(provider, "EF", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(provider, "Dapper", StringComparison.OrdinalIgnoreCase))
                throw new ConfigurationErrorsException("RepositoryProvider должен быть EF или Dapper.");

            var setting = ConfigurationManager.ConnectionStrings["F1Database"];
            if (setting == null || string.IsNullOrWhiteSpace(setting.ConnectionString))
                throw new ConfigurationErrorsException("В App.config отсутствует или пуста строка подключения F1Database.");

            string connectionString = setting.ConnectionString;
            Bind<IUnitOfWork>()
                .ToMethod(context => CreateUnitOfWork(provider, connectionString))
                .InSingletonScope();
            Bind<IDriverAnalyticsService>().To<DriverAnalyticsService>().InSingletonScope();
            Bind<ILogic>().To<Logic>().InSingletonScope();
            Bind<IRaceLogic>().To<RaceLogic>().InSingletonScope();
        }

        /// <summary>
        /// Создаёт единицу работы выбранного провайдера.
        /// </summary>
        /// <param name="provider">Провайдер доступа к данным: EF или Dapper.</param>
        /// <param name="connectionString">Строка подключения к базе данных.</param>
        /// <returns>Единица работы указанного провайдера.</returns>
        private static IUnitOfWork CreateUnitOfWork(string provider, string connectionString)
        {
            if (string.Equals(provider, "Dapper", StringComparison.OrdinalIgnoreCase))
                return new DapperUnitOfWork(connectionString);
            return new EfUnitOfWork(connectionString);
        }
    }
}
