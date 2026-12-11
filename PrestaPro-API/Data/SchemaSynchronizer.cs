using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Storage;
using PrestaPro.Models;

namespace PrestaPro.Data;

/// <summary>
/// El proyecto no usa migraciones de EF y EnsureCreated() sólo crea el esquema en una base vacía. Este sincronizador
/// compara el modelo con la base existente y agrega —nunca modifica ni elimina— las tablas, columnas e índices que
/// falten, generando el SQL con el proveedor activo (SQLite, PostgreSQL o SQL Server).
/// </summary>
public static class SchemaSynchronizer
{
    public static IReadOnlyList<string> SincronizarEsquema(PrestaProContext context)
    {
        if (!context.Database.IsRelational()) return Array.Empty<string>();

        var modelo = context.GetService<IDesignTimeModel>().Model;
        var operacionesModelo = context.GetService<IMigrationsModelDiffer>().GetDifferences(null, modelo.GetRelationalModel());
        var faltantes = CalcularOperacionesFaltantes(operacionesModelo, LeerEsquemaExistente(context));
        if (faltantes.Count == 0) return Array.Empty<string>();

        var comandos = context.GetService<IMigrationsSqlGenerator>().Generate(faltantes, modelo);
        context.GetService<IMigrationCommandExecutor>().ExecuteNonQuery(comandos, context.GetService<IRelationalConnection>());

        return comandos.Select(c => c.CommandText).ToList();
    }

    public static List<MigrationOperation> CalcularOperacionesFaltantes(
        IEnumerable<MigrationOperation> operacionesModelo,
        IReadOnlyDictionary<string, HashSet<string>> esquemaExistente)
    {
        var resultado = new List<MigrationOperation>();
        var tablasNuevas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var operacion in operacionesModelo)
        {
            switch (operacion)
            {
                case CreateTableOperation tabla when !esquemaExistente.ContainsKey(tabla.Name):
                    tablasNuevas.Add(tabla.Name);
                    resultado.Add(tabla);
                    break;

                case CreateTableOperation tabla:
                    var columnasExistentes = esquemaExistente[tabla.Name];
                    foreach (var columna in tabla.Columns.Where(c => !columnasExistentes.Contains(c.Name)))
                    {
                        columna.Table = tabla.Name;
                        columna.Schema = tabla.Schema;
                        AsignarValorPorDefecto(columna);
                        resultado.Add(columna);
                    }
                    break;

                case CreateIndexOperation indice when tablasNuevas.Contains(indice.Table):
                    resultado.Add(indice);
                    break;
            }
        }

        return resultado;
    }

    // Una columna NOT NULL agregada a una tabla con filas necesita un valor por defecto en todos los motores.
    private static void AsignarValorPorDefecto(AddColumnOperation columna)
    {
        if (columna.IsNullable || columna.IsRowVersion || columna.DefaultValue != null ||
            columna.DefaultValueSql != null || columna.ComputedColumnSql != null)
        {
            return;
        }

        var tipo = Nullable.GetUnderlyingType(columna.ClrType) ?? columna.ClrType;
        columna.DefaultValue = tipo == typeof(string) ? string.Empty
            : tipo == typeof(DateTime) ? DateTime.UnixEpoch
            : tipo == typeof(byte[]) ? Array.Empty<byte>()
            : tipo.IsValueType ? Activator.CreateInstance(tipo)
            : null;
    }

    private static Dictionary<string, HashSet<string>> LeerEsquemaExistente(PrestaProContext context)
    {
        var proveedor = context.Database.ProviderName ?? string.Empty;
        var consulta = proveedor.Contains("Sqlite", StringComparison.OrdinalIgnoreCase)
            ? "SELECT m.name, p.name FROM sqlite_master m JOIN pragma_table_info(m.name) p WHERE m.type = 'table' AND m.name NOT LIKE 'sqlite_%'"
            : proveedor.Contains("Npgsql", StringComparison.OrdinalIgnoreCase)
                ? "SELECT table_name, column_name FROM information_schema.columns WHERE table_schema = current_schema()"
                : "SELECT TABLE_NAME, COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = SCHEMA_NAME()";

        var esquema = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        var conexion = context.Database.GetDbConnection();
        var abrirConexion = conexion.State != ConnectionState.Open;
        if (abrirConexion) conexion.Open();
        try
        {
            using var comando = conexion.CreateCommand();
            comando.CommandText = consulta;
            comando.Transaction = context.Database.CurrentTransaction?.GetDbTransaction();
            using var lector = comando.ExecuteReader();
            while (lector.Read())
            {
                var tabla = lector.GetString(0);
                if (!esquema.TryGetValue(tabla, out var columnas))
                {
                    columnas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    esquema[tabla] = columnas;
                }
                columnas.Add(lector.GetString(1));
            }
        }
        finally
        {
            if (abrirConexion) conexion.Close();
        }

        return esquema;
    }
}
