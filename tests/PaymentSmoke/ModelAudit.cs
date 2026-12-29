using LVTN_HoangHung.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

internal static class ModelAudit
{
    public static async Task VerifyAsync(AppDbContext db)
    {
        var schema = db.GetService<IDesignTimeModel>().Model.GetRelationalModel();
        var tables = schema.Tables.ToArray();
        var expected = new HashSet<string>(StringComparer.Ordinal);
        foreach (var table in tables)
        {
            foreach (var col in table.Columns)
            {
                var properties = col.PropertyMappings.Select(p => p.Property).ToList();
                var identity = properties.Any(p => p.GetValueGenerationStrategy() == SqlServerValueGenerationStrategy.IdentityColumn);
                var computed = properties.Any(p => p.GetComputedColumnSql() != null);
                var type = col.StoreType.ToLowerInvariant().Replace(" ", "");
                expected.Add($"{table.Name}.{col.Name} {type} nullable={Flag(col.IsNullable)} identity={Flag(identity)} computed={Flag(computed)}");
            }
            foreach (var c in table.PrimaryKey!.Columns) expected.Add($"PK {table.Name}.{c.Name}");
            foreach (var fk in table.ForeignKeyConstraints)
                expected.Add($"FK {table.Name}.{Names(fk.Columns)} -> {fk.PrincipalTable.Name}.{Names(fk.PrincipalColumns)}");
            foreach (var index in table.Indexes.Where(i => i.IsUnique))
                expected.Add($"UQ {table.Name}.{Names(index.Columns)} {Filter(index.Filter)}");
            foreach (var key in table.UniqueConstraints.Where(k => k != table.PrimaryKey))
                expected.Add($"UQ {table.Name}.{Names(key.Columns)} ");
        }
        var actual = new HashSet<string>(StringComparer.Ordinal);
        await db.Database.OpenConnectionAsync();
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = """
            SELECT t.name,c.name,TYPE_NAME(c.user_type_id)
                + CASE WHEN TYPE_NAME(c.user_type_id) IN ('decimal','numeric') THEN CONCAT('(',c.precision,',',c.scale,')')
                       WHEN TYPE_NAME(c.user_type_id) IN ('nvarchar','nchar','varchar','char','varbinary')
                         THEN CONCAT('(',CASE WHEN c.max_length=-1 THEN 'max'
                             ELSE CAST(c.max_length / IIF(TYPE_NAME(c.user_type_id) IN ('nvarchar','nchar'),2,1) AS varchar(10)) END,')')
                       WHEN TYPE_NAME(c.user_type_id) IN ('datetime2','time','datetimeoffset') THEN CONCAT('(',c.scale,')')
                       ELSE '' END, c.is_nullable, c.is_identity, c.is_computed
            FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id
            WHERE t.schema_id=SCHEMA_ID('dbo') AND t.is_ms_shipped=0 AND t.name<>'sysdiagrams';
            SELECT t.name,COL_NAME(i.object_id,i.column_id)
            FROM sys.tables t JOIN sys.indexes k ON k.object_id=t.object_id AND k.is_primary_key=1
            JOIN sys.index_columns i ON i.object_id=t.object_id AND i.index_id=k.index_id
            WHERE t.schema_id=SCHEMA_ID('dbo') AND t.is_ms_shipped=0 AND t.name<>'sysdiagrams';
            SELECT OBJECT_NAME(f.parent_object_id),
                   STRING_AGG(COL_NAME(f.parent_object_id,c.parent_column_id),',') WITHIN GROUP (ORDER BY c.constraint_column_id),
                   OBJECT_NAME(f.referenced_object_id),
                   STRING_AGG(COL_NAME(f.referenced_object_id,c.referenced_column_id),',') WITHIN GROUP (ORDER BY c.constraint_column_id)
            FROM sys.foreign_keys f JOIN sys.foreign_key_columns c ON f.object_id=c.constraint_object_id
            WHERE f.schema_id=SCHEMA_ID('dbo') AND f.is_disabled=0 AND f.is_not_trusted=0
            GROUP BY f.object_id, f.parent_object_id, f.referenced_object_id;
            SELECT t.name, STRING_AGG(c.name,',') WITHIN GROUP (ORDER BY x.key_ordinal), i.filter_definition
            FROM sys.tables t JOIN sys.indexes i ON i.object_id=t.object_id
            JOIN sys.index_columns x ON x.object_id=t.object_id AND x.index_id=i.index_id
            JOIN sys.columns c ON c.object_id=t.object_id AND c.column_id=x.column_id
            WHERE t.schema_id=SCHEMA_ID('dbo') AND t.is_ms_shipped=0 AND t.name<>'sysdiagrams'
                AND i.is_unique=1 AND i.is_primary_key=0 AND i.is_disabled=0 AND x.is_included_column=0
            GROUP BY t.name, i.index_id, i.filter_definition;
            """;
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            actual.Add($"{reader[0]}.{reader[1]} {reader[2]} nullable={Flag(reader.GetBoolean(3))} identity={Flag(reader.GetBoolean(4))} computed={Flag(reader.GetBoolean(5))}");
        await reader.NextResultAsync();
        while (await reader.ReadAsync()) actual.Add($"PK {reader[0]}.{reader[1]}");
        await reader.NextResultAsync();
        while (await reader.ReadAsync()) actual.Add($"FK {reader[0]}.{reader[1]} -> {reader[2]}.{reader[3]}");
        await reader.NextResultAsync();
        while (await reader.ReadAsync()) actual.Add($"UQ {reader[0]}.{reader[1]} {Filter(reader[2].ToString())}");
        foreach (var diff in expected.Except(actual)) Console.WriteLine("EF only: " + diff);
        foreach (var diff in actual.Except(expected)) Console.WriteLine("SQL only: " + diff);
        if (tables.Length != 22 || !expected.SetEquals(actual)) throw new Exception("Schema mismatch");
        Console.WriteLine($"PASS EF/SQL {tables.Length} tables, {tables.Sum(t=>t.Columns.Count())} columns (type, size, precision, scale, nullability, identity, computed), {tables.Length} PK, {tables.Sum(t=>t.ForeignKeyConstraints.Count())} FK, {expected.Count(x=>x.StartsWith("UQ "))} unique keys");
        static string Names(IEnumerable<IColumn> columns) => string.Join(",", columns.Select(c=>c.Name));
        static string Filter(string? filter) => (filter ?? "").Trim('(',')');
        static int Flag(bool value) => value ? 1 : 0;
    }
}
