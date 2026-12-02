/* =====================================================================================
   FinDrive · Migración de integración frontend/API (2026-12-02)
   -------------------------------------------------------------------------------------
   Cambios:
   1. comparticiones.fecha_expiracion  → vencimiento opcional de los permisos.
   2. Índices para la ACL (destino + activo) y para la bitácora del dashboard.
   3. Columnas de Azure Blob en archivos (idempotente; si ya existen no hace nada).
   4. Restricción de fecha futura para nuevas comparticiones (solo si no existe).

   El script es idempotente: puede ejecutarse varias veces sin error.
   No borra datos ni columnas existentes.
   ===================================================================================== */

SET NOCOUNT ON;
GO

/* 1. Fecha de expiración de comparticiones ------------------------------------------- */
IF COL_LENGTH('dbo.comparticiones', 'fecha_expiracion') IS NULL
BEGIN
    ALTER TABLE dbo.comparticiones ADD fecha_expiracion datetime2(7) NULL;
    PRINT 'Columna comparticiones.fecha_expiracion agregada.';
END
ELSE
    PRINT 'La columna comparticiones.fecha_expiracion ya existe.';
GO

/* 2. Índices -------------------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_comparticiones_destino_activo' AND object_id = OBJECT_ID('dbo.comparticiones'))
BEGIN
    CREATE INDEX IX_comparticiones_destino_activo
        ON dbo.comparticiones (usuario_destino_id, activo)
        INCLUDE (fecha_expiracion, tipo_recurso, recurso_archivo_id, recurso_carpeta_id);
    PRINT 'Índice IX_comparticiones_destino_activo creado.';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_comparticiones_origen' AND object_id = OBJECT_ID('dbo.comparticiones'))
BEGIN
    CREATE INDEX IX_comparticiones_origen
        ON dbo.comparticiones (usuario_origen_id, activo, fecha_comparticion DESC);
    PRINT 'Índice IX_comparticiones_origen creado.';
END
GO

IF OBJECT_ID('dbo.actividad_log', 'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_actividad_log_fecha' AND object_id = OBJECT_ID('dbo.actividad_log'))
BEGIN
    CREATE INDEX IX_actividad_log_fecha
        ON dbo.actividad_log (fecha_creacion DESC)
        INCLUDE (usuario_id, usuario_compartido_con_id, accion, tipo_recurso, recurso_nombre, modulo);
    PRINT 'Índice IX_actividad_log_fecha creado.';
END
GO

IF OBJECT_ID('dbo.archivos', 'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_archivos_modulo' AND object_id = OBJECT_ID('dbo.archivos'))
BEGIN
    CREATE INDEX IX_archivos_modulo
        ON dbo.archivos (modulo_origen, eliminada)
        INCLUDE (tamano, tipo_archivo);
    PRINT 'Índice IX_archivos_modulo creado.';
END
GO

/* 3. Columnas de Azure Blob en archivos (idempotente) --------------------------------- */
IF COL_LENGTH('dbo.archivos', 'nombre_blob_azure') IS NULL
    ALTER TABLE dbo.archivos ADD nombre_blob_azure nvarchar(500) NULL;
GO
IF COL_LENGTH('dbo.archivos', 'contenedor_azure') IS NULL
    ALTER TABLE dbo.archivos ADD contenedor_azure nvarchar(100) NULL;
GO
IF COL_LENGTH('dbo.archivos', 'ruta_azure') IS NULL
    ALTER TABLE dbo.archivos ADD ruta_azure nvarchar(1000) NULL;
GO

/* 4. Validación de fecha futura -------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_comparticiones_fecha_expiracion')
BEGIN
    ALTER TABLE dbo.comparticiones WITH NOCHECK
        ADD CONSTRAINT CK_comparticiones_fecha_expiracion
        CHECK (fecha_expiracion IS NULL OR fecha_expiracion > '2020-01-01');
    PRINT 'Restricción CK_comparticiones_fecha_expiracion creada.';
END
GO

PRINT 'Migración de integración FinDrive completada.';
GO
