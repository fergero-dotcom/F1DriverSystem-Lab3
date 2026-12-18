using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using F1DriverSystem.Core;
using F1DriverSystem.Models;

namespace F1DriverSystem.DataAccessLayer
{
    /// <summary>
    /// SQL-отображение плоской сущности с ключом Id. Новое отображение добавляется отдельным
    /// неабстрактным наследником с конструктором без параметров в этой сборке.
    /// Общий механизм не содержит условий по конкретным доменным типам.
    /// </summary>
    internal abstract class EntityMap
    {
        private static readonly Lazy<Dictionary<Type, EntityMap>> Maps =
            new Lazy<Dictionary<Type, EntityMap>>(Discover);

        public Type EntityType { get; private set; }
        public string Table { get; private set; }
        public string Columns { get; private set; }
        public string Parameters { get; private set; }
        public string Assignments { get; private set; }

        protected EntityMap(Type entityType, string table, params string[] columns)
        {
            if (entityType == null || !typeof(IDomainObject).IsAssignableFrom(entityType))
                throw new ArgumentException("Тип должен реализовывать IDomainObject.", nameof(entityType));
            if (columns == null || columns.Length < 2 || !columns.Contains("Id") ||
                columns.Distinct(StringComparer.OrdinalIgnoreCase).Count() != columns.Length)
                throw new ArgumentException("Нужны уникальные столбцы, включая Id.", nameof(columns));
            ValidateIdentifier(table);
            foreach (string column in columns)
            {
                ValidateIdentifier(column);
                var property = entityType.GetProperty(column);
                if (property == null || !property.CanRead || !property.CanWrite)
                    throw new ArgumentException("Нет доступного свойства " + column + " у " + entityType.Name);
            }
            EntityType = entityType;
            Table = "[dbo].[" + table + "]";
            Columns = string.Join(", ", columns.Select(x => "[" + x + "]"));
            Parameters = string.Join(", ", columns.Select(x => "@" + x));
            Assignments = string.Join(", ", columns.Where(x => x != "Id").Select(x => "[" + x + "]=@" + x));
        }

        private static void ValidateIdentifier(string value)
        {
            if (value == null || !Regex.IsMatch(value, @"\A[A-Za-z_][A-Za-z0-9_]*\z"))
                throw new ArgumentException("Недопустимый SQL-идентификатор.");
        }

        private static Dictionary<Type, EntityMap> Discover()
        {
            var result = new Dictionary<Type, EntityMap>();
            foreach (Type type in typeof(EntityMap).Assembly.GetTypes()
                .Where(x => !x.IsAbstract && typeof(EntityMap).IsAssignableFrom(x)))
            {
                var map = (EntityMap)Activator.CreateInstance(type, true);
                if (result.ContainsKey(map.EntityType))
                    throw new InvalidOperationException("Повторное отображение для " + map.EntityType.Name);
                result.Add(map.EntityType, map);
            }
            return result;
        }

        public static EntityMap For<T>()
        {
            EntityMap map;
            if (!Maps.Value.TryGetValue(typeof(T), out map))
                throw new NotSupportedException("Не настроено отображение сущности " + typeof(T).Name);
            return map;
        }
    }

    internal sealed class DriverEntityMap : EntityMap
    {
        public DriverEntityMap() : base(typeof(Driver), "Drivers", "Id", "Name", "Team", "Points") { }
    }

    internal sealed class RaceEntityMap : EntityMap
    {
        public RaceEntityMap() : base(typeof(Race), "Races", "Id", "Name", "Country", "Laps") { }
    }
}
