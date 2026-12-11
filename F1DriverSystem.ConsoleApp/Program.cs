using System;
using System.Collections.Generic;
using System.Text;
using F1DriverSystem.Core;
using F1DriverSystem.Models;
using Ninject;

namespace F1DriverSystem.ConsoleApp
{
    /// <summary>
    /// Единое консольное приложение системы учёта Ф1: гонщики и этапы Гран-при.
    /// Приложение зависит только от абстракций ILogic и IRaceLogic,
    /// объекты бизнес-логики создаются через IoC-контейнер Ninject.
    /// </summary>
    internal class Program
    {
        private static IKernel ninjectKernel;
        private static ILogic driverLogic;
        private static IRaceLogic raceLogic;

        /// <summary>
        /// Точка входа в приложение.
        /// </summary>
        private static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            try
            {
                ninjectKernel = new StandardKernel(new SimpleConfigModule());
                driverLogic = ninjectKernel.Get<ILogic>();
                raceLogic = ninjectKernel.Get<IRaceLogic>();
                while (true)
                {
                    Console.Clear();
                    Console.WriteLine("СИСТЕМА УЧЁТА Ф1");
                    Console.WriteLine("Сезон 2026: данные после Гран-при Азербайджана (26.09.2026)");
                    Console.WriteLine("1. Гонщики");
                    Console.WriteLine("2. Этапы Гран-при");
                    Console.WriteLine("0. Выход");
                    Console.Write("Выбор: ");
                    string choice = Console.ReadLine();
                    if (choice == null || choice == "0") return 0;
                    switch (choice)
                    {
                        case "1": DriversMenu(); break;
                        case "2": RacesMenu(); break;
                        default:
                            Console.WriteLine("Неизвестная команда.");
                            Pause();
                            break;
                    }
                }
            }
            catch (OperationCanceledException) { return 0; }
            catch (Exception ex)
            {
                Console.Error.WriteLine("Ошибка: " + ex.Message);
                Console.Error.WriteLine("Проверьте SQL Server LocalDB и строку F1Database в App.config.");
                return 1;
            }
        }

        private static void Pause()
        {
            Console.WriteLine("\nНажмите Enter для возврата в меню...");
            Console.ReadLine();
        }

        #region Гонщики

        private static void DriversMenu()
        {
            while (true)
            {
                Console.Clear();
                Console.WriteLine("ГОНЩИКИ");
                Console.WriteLine("1. Показать всех гонщиков");
                Console.WriteLine("2. Добавить гонщика");
                Console.WriteLine("3. Удалить гонщика по ID");
                Console.WriteLine("4. Изменить данные гонщика");
                Console.WriteLine("5. Найти гонщиков по команде");
                Console.WriteLine("6. Рассчитать среднее количество очков");
                Console.WriteLine("0. Назад");
                Console.Write("Выбор: ");
                string choice = Console.ReadLine();
                if (choice == null || choice == "0") return;
                Console.Clear();
                switch (choice)
                {
                    case "1": PrintDrivers(driverLogic.GetAllDrivers()); break;
                    case "2": AddDriver(); break;
                    case "3": DeleteDriver(); break;
                    case "4": EditDriver(); break;
                    case "5": FilterDrivers(); break;
                    case "6":
                        Console.WriteLine("Среднее количество очков: " +
                            driverLogic.CalculateAveragePoints().ToString("F2"));
                        break;
                    default: Console.WriteLine("Неизвестная команда."); break;
                }
                Pause();
            }
        }

        private static void PrintDrivers(List<Driver> drivers)
        {
            if (drivers.Count == 0)
            {
                Console.WriteLine("Гонщики не найдены.");
                return;
            }
            foreach (Driver driver in drivers)
                Console.WriteLine("ID: " + driver.Id + " | " + driver.Name + " | Команда: " + driver.Team + " | Очки: " + driver.Points);
        }

        private static int ReadPoints()
        {
            while (true)
            {
                Console.Write("Очки (целое неотрицательное число): ");
                int points;
                if (int.TryParse(Console.ReadLine(), out points) && points >= 0) return points;
                Console.WriteLine("Введите 0 или больше.");
            }
        }

        private static void AddDriver()
        {
            string name = ReadRequired("Имя гонщика: ");
            string team = ReadRequired("Команда: ");
            int points = ReadPoints();
            Console.WriteLine(driverLogic.AddDriver(name, team, points) ? "Гонщик добавлен." : "Ошибка добавления.");
        }

        private static void DeleteDriver()
        {
            PrintDrivers(driverLogic.GetAllDrivers());
            Console.Write("ID для удаления: ");
            int id;
            if (!int.TryParse(Console.ReadLine(), out id)) { Console.WriteLine("Неверный ID."); return; }
            Console.WriteLine(driverLogic.DeleteDriver(id) ? "Гонщик удалён." : "Гонщик не найден.");
        }

        private static void EditDriver()
        {
            PrintDrivers(driverLogic.GetAllDrivers());
            Console.Write("ID для изменения: ");
            int id;
            if (!int.TryParse(Console.ReadLine(), out id) || driverLogic.FindById(id) == null)
            { Console.WriteLine("Гонщик не найден."); return; }
            string name = ReadRequired("Новое имя: ");
            string team = ReadRequired("Новая команда: ");
            int points = ReadPoints();
            Console.WriteLine(driverLogic.UpdateDriver(id, name, team, points) ? "Данные обновлены." : "Ошибка обновления.");
        }

        private static void FilterDrivers()
        {
            string team = ReadRequired("Название команды: ");
            PrintDrivers(driverLogic.GetDriversByTeam(team));
        }

        #endregion

        #region Этапы

        private static void RacesMenu()
        {
            while (true)
            {
                Console.Clear();
                Console.WriteLine("КАТАЛОГ ГРАН-ПРИ");
                Console.WriteLine("1. Все этапы");
                Console.WriteLine("2. Найти по ID");
                Console.WriteLine("3. Добавить");
                Console.WriteLine("4. Изменить");
                Console.WriteLine("5. Удалить");
                Console.WriteLine("0. Назад");
                Console.Write("Выбор: ");
                string choice = Console.ReadLine();
                if (choice == null || choice == "0") return;
                Console.Clear();
                switch (choice)
                {
                    case "1":
                        var races = raceLogic.GetAllRaces();
                        if (races.Count == 0) Console.WriteLine("Каталог пуст.");
                        foreach (Race race in races) PrintRace(race);
                        break;
                    case "2":
                        PrintRace(raceLogic.FindById(ReadPositive("ID: ")));
                        break;
                    case "3":
                        Console.WriteLine(raceLogic.AddRace(ReadRequired("Название: "),
                            ReadRequired("Страна: "), ReadPositive("Количество кругов: "))
                            ? "Этап добавлен." : "Некорректные данные.");
                        break;
                    case "4":
                        int id = ReadPositive("ID: ");
                        if (raceLogic.FindById(id) == null)
                        {
                            Console.WriteLine("Этап не найден.");
                            break;
                        }
                        Console.WriteLine(raceLogic.UpdateRace(id, ReadRequired("Название: "),
                            ReadRequired("Страна: "), ReadPositive("Количество кругов: "))
                            ? "Этап изменён." : "Некорректные данные.");
                        break;
                    case "5":
                        Console.WriteLine(raceLogic.DeleteRace(ReadPositive("ID: "))
                            ? "Этап удалён." : "Этап не найден.");
                        break;
                    default:
                        Console.WriteLine("Неизвестная команда.");
                        break;
                }
                Pause();
            }
        }

        private static void PrintRace(Race race)
        {
            Console.WriteLine(race == null ? "Этап не найден." :
                "ID: " + race.Id + " | " + race.Name + " | Страна: " + race.Country + " | Круги: " + race.Laps);
        }

        private static int ReadPositive(string prompt)
        {
            while (true)
            {
                int value;
                if (int.TryParse(ReadRequired(prompt), out value) && value > 0) return value;
                Console.WriteLine("Введите целое число больше нуля.");
            }
        }

        #endregion

        private static string ReadRequired(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string value = Console.ReadLine();
                if (value == null) throw new OperationCanceledException();
                if (!string.IsNullOrWhiteSpace(value)) return value.Trim();
                Console.WriteLine("Поле не должно быть пустым.");
            }
        }
    }
}
