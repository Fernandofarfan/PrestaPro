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
/// Convierte bases creadas cuando el DNI era clave única de toda la plataforma a la clave (empresa, DNI), para que
/// un mismo cliente pueda operar con varias empresas. Es idempotente: en bases ya convertidas no hace cambios.
/// </summary>
public static class MigracionPrestatariosMultiEmpresa
{
    public static IReadOnlyList<string> Ejecutar(PrestaProContext context)
    {
        if (!context.Database.IsRelational()) return Array.Empty<string>();

        var cambios = new List<string>();
        var motor = DetectarMotor(context);
        var sql = context.GetService<ISqlGenerationHelper>();
        var modelo = context.GetService<IDesignTimeModel>().Model;
        string Q(string identificador) => sql.DelimitIdentifier(identificador);

        var prestatario = modelo.FindEntityType(typeof(Prestatario))!;
        var prestamo = modelo.FindEntityType(typeof(Prestamo))!;
        var documento = modelo.FindEntityType(typeof(Documento))!;
        string Col(IEntityType tipo, string propiedad) => tipo.FindProperty(propiedad)!.GetColumnName();

        var tPrestatarios = prestatario.GetTableName()!;
        var tPrestamos = prestamo.GetTableName()!;
        var tDocumentos = documento.GetTableName()!;
        var cDni = Col(prestatario, nameof(Prestatario.Dni));
        var cEmpresa = Col(prestatario, nameof(Prestatario.IdPrestamista));
        var cPrestamoDni = Col(prestamo, nameof(Prestamo.DniPrestatario));
        var cPrestamoEmpresa = Col(prestamo, nameof(Prestamo.IdPrestamista));
        var cPrestamoId = Col(prestamo, nameof(Prestamo.IdPrestamo));
        var cDocEmpresa = Col(documento, nameof(Documento.IdPrestamista));
        var cDocTipo = Col(documento, nameof(Documento.EntidadTipo));
        var cDocEntidad = Col(documento, nameof(Documento.EntidadId));

        // 1. Documentos anteriores a la columna de empresa: se asignan según la entidad (mientras el DNI aún es único).
        var sqlDocumentosDeClientes =
            $"UPDATE {Q(tDocumentos)} SET {Q(cDocEmpresa)} = (SELECT MIN(p.{Q(cEmpresa)}) FROM {Q(tPrestatarios)} p WHERE p.{Q(cDni)} = {Q(tDocumentos)}.{Q(cDocEntidad)}) " +
            $"WHERE {Q(cDocEmpresa)} IS NULL AND LOWER({Q(cDocTipo)}) = 'prestatario'";
        var sqlDocumentosDePrestamos =
            $"UPDATE {Q(tDocumentos)} SET {Q(cDocEmpresa)} = (SELECT pr.{Q(cPrestamoEmpresa)} FROM {Q(tPrestamos)} pr WHERE pr.{Q(cPrestamoId)} = {Q(tDocumentos)}.{Q(cDocEntidad)}) " +
            $"WHERE {Q(cDocEmpresa)} IS NULL AND LOWER({Q(cDocTipo)}) = 'prestamo'";
        var documentos = context.Database.ExecuteSqlRaw(sqlDocumentosDeClientes) + context.Database.ExecuteSqlRaw(sqlDocumentosDePrestamos);
        if (documentos > 0) cambios.Add($"Documentos asociados a su empresa: {documentos}");

        if (ColumnasClavePrimaria(context, motor, tPrestatarios).Count == 2) return cambios;

        // 2. Copias de clientes para préstamos registrados en una empresa distinta a la del cliente (no se modifica el préstamo).
        var columnas = prestatario.GetProperties().Select(p => p.GetColumnName()).ToList();
        var valores = columnas.Select(c =>
            c == cEmpresa ? $"pr.{Q(cPrestamoEmpresa)}" :
            c == Col(prestatario, nameof(Prestatario.SaldoAFavor)) ? "0" :
            c == Col(prestatario, nameof(Prestatario.IdGarante)) ? "CAST(NULL AS INTEGER)" :
            $"p.{Q(c)}");
        var insertarCopias =
            $"INSERT INTO {Q(tPrestatarios)} ({string.Join(", ", columnas.Select(Q))}) " +
            $"SELECT DISTINCT {string.Join(", ", valores)} FROM {Q(tPrestamos)} pr " +
            $"JOIN {Q(tPrestatarios)} p ON p.{Q(cDni)} = pr.{Q(cPrestamoDni)} " +
            $"WHERE p.{Q(cEmpresa)} <> pr.{Q(cPrestamoEmpresa)} " +
            $"AND NOT EXISTS (SELECT 1 FROM {Q(tPrestatarios)} x WHERE x.{Q(cEmpresa)} = pr.{Q(cPrestamoEmpresa)} AND x.{Q(cDni)} = pr.{Q(cPrestamoDni)})";

        var claveForanea = prestamo.GetForeignKeys().Single(fk => fk.PrincipalEntityType == prestatario);
        var operaciones = new List<MigrationOperation>();
        operaciones.AddRange(ClavesForaneas(context, motor, tPrestamos, tPrestatarios)
            .Select(nombre => new DropForeignKeyOperation { Name = nombre, Table = tPrestamos }));
        operaciones.Add(new DropPrimaryKeyOperation { Name = NombreClavePrimaria(context, motor, tPrestatarios) ?? "PK", Table = tPrestatarios });
        operaciones.Add(new AddPrimaryKeyOperation { Name = prestatario.FindPrimaryKey()!.GetName()!, Table = tPrestatarios, Columns = new[] { cEmpresa, cDni } });

        var agregarFk = new AddForeignKeyOperation
        {
            Name = claveForanea.GetConstraintName()!,
            Table = tPrestamos,
            Columns = new[] { cPrestamoEmpresa, cPrestamoDni },
            PrincipalTable = tPrestatarios,
            PrincipalColumns = new[] { cEmpresa, cDni },
            OnDelete = ReferentialAction.NoAction
        };

        var generador = context.GetService<IMigrationsSqlGenerator>();
        if (motor == Motor.Sqlite)
        {
            // SQLite no permite cambiar claves: EF reconstruye Prestatarios y Prestamos con la definición del modelo.
            // Las FK se desactivan antes porque EF copia los préstamos mientras la tabla padre aún tiene la clave anterior;
            // el PRAGMA es por conexión, así que la conexión se mantiene abierta durante todo el proceso.
            context.Database.OpenConnection();
            try
            {
                context.Database.ExecuteSqlRaw("PRAGMA foreign_keys = OFF");
                context.GetService<IMigrationCommandExecutor>().ExecuteNonQuery(generador.Generate(operaciones, modelo), context.GetService<IRelationalConnection>());
                var copias = context.Database.ExecuteSqlRaw(insertarCopias);
                context.Database.ExecuteSqlRaw("PRAGMA foreign_keys = ON");

                var inconsistencias = Consultar(context, $"SELECT COUNT(*) FROM pragma_foreign_key_check('{tPrestamos}')").FirstOrDefault();
                cambios.Add($"Clave de {tPrestatarios} migrada a (empresa, DNI); copias de clientes creadas: {copias}");
                if (inconsistencias != "0") cambios.Add($"Atención: {inconsistencias} préstamos sin cliente asociado en su empresa.");
            }
            finally
            {
                context.Database.CloseConnection();
            }
            return cambios;
        }

        using var transaccion = context.Database.BeginTransaction();
        foreach (var comando in generador.Generate(operaciones, modelo))
        {
            context.Database.ExecuteSqlRaw(comando.CommandText);
        }
        var copiasCreadas = context.Database.ExecuteSqlRaw(insertarCopias);
        foreach (var comando in generador.Generate(new List<MigrationOperation> { agregarFk }, modelo))
        {
            context.Database.ExecuteSqlRaw(comando.CommandText);
        }
        transaccion.Commit();

        cambios.Add($"Clave de {tPrestatarios} migrada a (empresa, DNI); copias de clientes creadas: {copiasCreadas}");
        return cambios;
    }

    private enum Motor { Sqlite, Postgres, SqlServer }

    private static Motor DetectarMotor(PrestaProContext context)
    {
        var proveedor = context.Database.ProviderName ?? string.Empty;
        if (proveedor.Contains("Sqlite", StringComparison.OrdinalIgnoreCase)) return Motor.Sqlite;
        return proveedor.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) ? Motor.Postgres : Motor.SqlServer;
    }

    private static string EsquemaActual(Motor motor) => motor == Motor.Postgres ? "current_schema()" : "SCHEMA_NAME()";

    private static List<string> ColumnasClavePrimaria(PrestaProContext context, Motor motor, string tabla) =>
        Consultar(context, motor == Motor.Sqlite
            ? $"SELECT name FROM pragma_table_info('{tabla}') WHERE pk > 0"
            : "SELECT kcu.column_name FROM information_schema.table_constraints tc " +
              "JOIN information_schema.key_column_usage kcu ON tc.constraint_name = kcu.constraint_name AND tc.table_schema = kcu.table_schema AND tc.table_name = kcu.table_name " +
              $"WHERE tc.table_schema = {EsquemaActual(motor)} AND tc.table_name = '{tabla}' AND tc.constraint_type = 'PRIMARY KEY'");

    private static string? NombreClavePrimaria(PrestaProContext context, Motor motor, string tabla) =>
        motor == Motor.Sqlite ? null : Consultar(context,
            "SELECT constraint_name FROM information_schema.table_constraints " +
            $"WHERE table_schema = {EsquemaActual(motor)} AND table_name = '{tabla}' AND constraint_type = 'PRIMARY KEY'").FirstOrDefault();

    private static List<string> ClavesForaneas(PrestaProContext context, Motor motor, string tabla, string tablaReferenciada) =>
        motor == Motor.Sqlite
            ? Consultar(context, $"SELECT DISTINCT 'FK_' || id FROM pragma_foreign_key_list('{tabla}') WHERE \"table\" = '{tablaReferenciada}'")
            : Consultar(context,
                "SELECT DISTINCT rc.constraint_name FROM information_schema.referential_constraints rc " +
                "JOIN information_schema.table_constraints fk ON fk.constraint_name = rc.constraint_name AND fk.constraint_schema = rc.constraint_schema " +
                "JOIN information_schema.table_constraints pk ON pk.constraint_name = rc.unique_constraint_name AND pk.constraint_schema = rc.unique_constraint_schema " +
                $"WHERE fk.table_schema = {EsquemaActual(motor)} AND fk.table_name = '{tabla}' AND pk.table_name = '{tablaReferenciada}'");

    private static List<string> Consultar(PrestaProContext context, string consulta)
    {
        var resultado = new List<string>();
        var conexion = context.Database.GetDbConnection();
        var abrirConexion = conexion.State != ConnectionState.Open;
        if (abrirConexion) conexion.Open();
        try
        {
            using var comando = conexion.CreateCommand();
            comando.CommandText = consulta;
            comando.Transaction = context.Database.CurrentTransaction?.GetDbTransaction();
            using var lector = comando.ExecuteReader();
            while (lector.Read()) resultado.Add(lector.GetValue(0)?.ToString() ?? string.Empty);
        }
        finally
        {
            if (abrirConexion) conexion.Close();
        }
        return resultado;
    }
}
