using System;
using System.Configuration;
using F1DriverSystem.DataAccessLayer;
using F1DriverSystem.Models;
using Ninject;
using Ninject.Modules;

namespace F1DriverSystem.Core
{
    /// <summary>Регистрирует зависимости бизнес-логики и общую единицу работы.</summary>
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
            // Контейнер внедряет те же репозитории, которыми владеет единица работы.
            Bind<IRepository<Driver>>()
                .ToMethod(context => context.Kernel.Get<IUnitOfWork>().Drivers)
                .InSingletonScope();
            Bind<IRepository<Race>>()
                .ToMethod(context => context.Kernel.Get<IUnitOfWork>().Races)
                .InSingletonScope();
            Bind<IDriverAnalyticsService>().To<DriverAnalyticsService>().InSingletonScope();
            Bind<ILogic>().To<Logic>().InSingletonScope();
            Bind<IRaceLogic>().To<RaceLogic>().InSingletonScope();
        }

        /// <summary>Создаёт единицу работы выбранного провайдера.</summary>
        private static IUnitOfWork CreateUnitOfWork(string provider, string connectionString)
        {
            if (string.Equals(provider, "Dapper", StringComparison.OrdinalIgnoreCase))
                return new DapperUnitOfWork(connectionString);
            return new EfUnitOfWork(connectionString);
        }
    }
}
