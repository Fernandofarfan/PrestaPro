-- Migración manual: aislamiento por prestamista en Prestatarios
-- Ejecutar en SQL Server para actualizar una base existente.
-- Para bases nuevas, EnsureCreated ya incluye la columna.

-- 1) Agregar columna si no existe
IF NOT EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('Prestatarios') AND name = 'idPrestamista'
)
BEGIN
    ALTER TABLE Prestatarios ADD idPrestamista int NOT NULL CONSTRAINT DF_Prestatarios_idPrestamista DEFAULT 1;
END
GO

-- 2) Backfill: asignar el prestamista dueño de los préstamos del prestatario
--    (fallback a 1 = usuario demo)
UPDATE pr
SET pr.idPrestamista = COALESCE(
    (SELECT TOP 1 p.idPrestamista FROM Prestamos p WHERE p.DNI_Prestatario = pr.DNI),
    1
)
FROM Prestatarios pr
WHERE pr.idPrestamista = 1;
GO

-- 3) (Opcional) Índice para filtrar por prestamista
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes WHERE name = 'IX_Prestatarios_idPrestamista'
)
BEGIN
    CREATE INDEX IX_Prestatarios_idPrestamista ON Prestatarios (idPrestamista);
END
GO
