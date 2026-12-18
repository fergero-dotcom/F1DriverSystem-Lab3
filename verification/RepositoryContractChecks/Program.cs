using System;
using System.Data.SqlClient;
using System.Linq;
using F1DriverSystem.Core;
using F1DriverSystem.DataAccessLayer;
using F1DriverSystem.Models;

internal static class Program
{
    private static int passed;
    private const int Id = 100001;

    private static void Check(bool value, string message)
    {
        if (!value) throw new Exception(message);
        passed++;
        Console.WriteLine("OK: " + message);
    }

    private static void Scenarios(Func<ITransactionalUnitOfWork> create, string label, string connection)
    {
        using (var uow = create())
        {
            Check(uow.Drivers.ReadById(Id) == null, label + " initially absent");
            uow.Drivers.ReadAll();
            var dapper = uow as DapperUnitOfWork;
            if (dapper != null) Check(!dapper.HasActiveTransaction, "Dapper read does not start transaction");
            Check(!uow.Drivers.Delete(Id), label + " missing Delete");
            Check(!uow.Drivers.Update(new Driver(Id, "missing", "A", 1)), label + " missing Update");
            if (dapper != null) Check(!dapper.HasActiveTransaction, "Dapper missing writes close empty transaction");

            var input = new Driver(Id, "Original", "A", 10);
            uow.Drivers.Add(input);
            input.Points = 999;
            Check(uow.Drivers.ReadById(Id).Points == 10, label + " input mutation does not write");
            Check(uow.Drivers.ReadAll().Single(x => x.Id == Id).Points == 10, label + " pending Add in ReadAll");
            var snapshot = uow.Drivers.ReadById(Id);
            snapshot.Points = 888;
            Check(uow.Drivers.ReadById(Id).Points == 10, label + " pending ReadById is snapshot");
            var allSnapshot = uow.Drivers.ReadAll().Single(x => x.Id == Id);
            allSnapshot.Points = 777;
            Check(uow.Drivers.ReadById(Id).Points == 10, label + " pending ReadAll is snapshot");
            Check(uow.Drivers.Update(new Driver(Id, "Updated", "A", 20)), label + " update pending Add");
            Check(uow.Drivers.ReadAll().Single(x => x.Id == Id).Points == 20, label + " pending Update in ReadAll");
            Check(!uow.Drivers.Delete(Id + 1), label + " false Delete preserves earlier changes");
            Check(uow.Drivers.ReadById(Id).Points == 20, label + " previous pending state preserved");
            uow.Races.Add(new Race(Id, "Pending", "Country", 30));
            uow.Rollback();
            Check(uow.Drivers.ReadById(Id) == null && uow.Races.ReadById(Id) == null,
                label + " Rollback covers both repositories");
            uow.Rollback();

            uow.Drivers.Add(new Driver(Id, "Saved", "A", 30));
            uow.Races.Add(new Race(Id, "Saved", "Country", 40));
            uow.Save();
            using (var observer = create())
            {
                Check(observer.Drivers.ReadById(Id).Points == 30, label + " Save visible to another UoW");
                Check(observer.Races.ReadById(Id).Laps == 40, label + " Save covers both repositories");
            }
            Check(uow.Drivers.Update(new Driver(Id, "Changed", "B", 40)), label + " update saved row");
            Check(uow.Drivers.ReadAll().Single(x => x.Id == Id).Points == 40, label + " pending saved-row Update");
            Check(uow.Drivers.Delete(Id), label + " Delete pending Update");
            Check(!uow.Drivers.Delete(Id), label + " repeated Delete is false");
            Check(uow.Drivers.ReadById(Id) == null && uow.Drivers.ReadAll().All(x => x.Id != Id),
                label + " pending Delete in both reads");
            uow.Drivers.Add(new Driver(Id, "Readded", "C", 50));
            Check(uow.Drivers.ReadById(Id).Points == 50, label + " readd deleted key before Save");
            uow.Rollback();
            Check(uow.Drivers.ReadById(Id).Points == 30, label + " rollback restores saved row");

            uow.Drivers.Add(new Driver(Id + 1, "Before failure", "A", 1));
            bool failed = false;
            try
            {
                uow.Drivers.Add(new Driver(Id, "Duplicate", "A", 1));
                uow.Save();
            }
            catch (Exception) { failed = true; }
            Check(failed, label + " duplicate rejected");
            Check(uow.Drivers.ReadById(Id + 1) == null, label + " failed storage operation cancels group");
            Check(uow.Drivers.ReadById(Id).Points == 30, label + " failure preserves committed state");

            uow.Drivers.Add(new Driver(Id + 1, "Disposable", "A", 1));
        }
        using (var observer = create())
        {
            Check(observer.Drivers.ReadById(Id + 1) == null, label + " Dispose rolls back");
            Check(observer.Drivers.Delete(Id) && observer.Races.Delete(Id), label + " cleanup Delete");
            observer.Save();
        }
        // Автономные репозитории сохраняют прежний контракт немедленной записи.
        var ef = new EntityRepository<Driver>(connection);
        var sql = new DapperRepository<Driver>(connection);
        ef.Add(new Driver(Id, "Standalone", "A", 5));
        Check(sql.ReadById(Id).Points == 5, label + " standalone EF to Dapper");
        Check(sql.Delete(Id) && ef.ReadById(Id) == null, label + " standalone Dapper to EF");
    }

    private static int Main()
    {
        string supplied = Environment.GetEnvironmentVariable("F1_TEST_CONNECTION");
        if (string.IsNullOrWhiteSpace(supplied))
        {
            Console.Error.WriteLine("Set F1_TEST_CONNECTION to a SQL Server connection string. A temporary database will be created and removed.");
            return 2;
        }
        var builder = new SqlConnectionStringBuilder(supplied);
        string database = "F1Contract_" + Guid.NewGuid().ToString("N");
        builder.InitialCatalog = database;
        string connection = builder.ConnectionString;
        bool initialized = false;
        try
        {
            DatabaseInitializer.EnsureCreated(connection);
            initialized = true;
            Scenarios(() => new EfUnitOfWork(connection), "EF", connection);
            Scenarios(() => new DapperUnitOfWork(connection), "Dapper", connection);
            Console.WriteLine("PASS: " + passed + " checks");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("FAIL after " + passed + " checks: " + ex);
            return 1;
        }
        finally
        {
            if (initialized)
            {
                SqlConnection.ClearAllPools();
                builder.InitialCatalog = "master";
                using (var sql = new SqlConnection(builder.ConnectionString))
                using (var command = sql.CreateCommand())
                {
                    sql.Open();
                    command.CommandText = "ALTER DATABASE [" + database + "] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [" + database + "];";
                    command.ExecuteNonQuery();
                }
            }
        }
    }
}
