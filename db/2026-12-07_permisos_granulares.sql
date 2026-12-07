/* ============================================================================
   FinDrive Summa — Permisos granulares de archivos y carpetas
   Fecha: 2026-12-07

   Agrega los permisos que faltaban y los lleva a los tres niveles que los
   necesitan:
     • compartir_permisos  → comparticiones (lo que se otorga por recurso)
     • roles               → lo máximo que puede hacer un rol
     • niveles_acceso      → lo máximo que puede hacer un usuario según su alta
                             (Banca Primer Piso, Segundo Piso, ...)

   Permiso efectivo = compartición ∩ rol ∩ nivel de acceso.
   El propietario del recurso y el administrador (rol Administrador o nivel 1)
   conservan todos los permisos.

   El script es idempotente: se puede ejecutar varias veces.
   ========================================================================== */

SET NOCOUNT ON;
GO

/* ── 1. COMPARTICIONES ────────────────────────────────────────────────────── */
IF COL_LENGTH('dbo.comparticiones', 'can_descargar') IS NULL
    ALTER TABLE dbo.comparticiones ADD can_descargar BIT NOT NULL CONSTRAINT DF_comparticiones_can_descargar DEFAULT (0);
GO
IF COL_LENGTH('dbo.comparticiones', 'can_mover') IS NULL
    ALTER TABLE dbo.comparticiones ADD can_mover BIT NOT NULL CONSTRAINT DF_comparticiones_can_mover DEFAULT (0);
GO
IF COL_LENGTH('dbo.comparticiones', 'can_copiar') IS NULL
    ALTER TABLE dbo.comparticiones ADD can_copiar BIT NOT NULL CONSTRAINT DF_comparticiones_can_copiar DEFAULT (0);
GO
IF COL_LENGTH('dbo.comparticiones', 'can_compartir') IS NULL
    ALTER TABLE dbo.comparticiones ADD can_compartir BIT NOT NULL CONSTRAINT DF_comparticiones_can_compartir DEFAULT (0);
GO

-- Compatibilidad con los permisos existentes: quien podía leer podía descargar,
-- imprimir y copiar; quien podía modificar, podía mover; el nivel "compartir"
-- (can_eliminar = 1) ya podía re-compartir.
UPDATE dbo.comparticiones SET can_descargar = 1 WHERE can_leer = 1 AND can_descargar = 0;
UPDATE dbo.comparticiones SET can_copiar    = 1 WHERE can_leer = 1 AND can_copiar = 0;
UPDATE dbo.comparticiones SET can_mover     = 1 WHERE can_modificar = 1 AND can_mover = 0;
UPDATE dbo.comparticiones SET can_compartir = 1 WHERE can_eliminar = 1 AND can_compartir = 0;
GO

/* ── 2. ROLES ─────────────────────────────────────────────────────────────── */
IF COL_LENGTH('dbo.roles', 'can_ver') IS NULL
    ALTER TABLE dbo.roles ADD can_ver BIT NOT NULL CONSTRAINT DF_roles_can_ver DEFAULT (1);
GO
IF COL_LENGTH('dbo.roles', 'can_leer') IS NULL
    ALTER TABLE dbo.roles ADD can_leer BIT NOT NULL CONSTRAINT DF_roles_can_leer DEFAULT (1);
GO
IF COL_LENGTH('dbo.roles', 'can_descargar') IS NULL
    ALTER TABLE dbo.roles ADD can_descargar BIT NOT NULL CONSTRAINT DF_roles_can_descargar DEFAULT (1);
GO
IF COL_LENGTH('dbo.roles', 'can_imprimir') IS NULL
    ALTER TABLE dbo.roles ADD can_imprimir BIT NOT NULL CONSTRAINT DF_roles_can_imprimir DEFAULT (1);
GO
IF COL_LENGTH('dbo.roles', 'can_modificar') IS NULL
    ALTER TABLE dbo.roles ADD can_modificar BIT NOT NULL CONSTRAINT DF_roles_can_modificar DEFAULT (1);
GO
IF COL_LENGTH('dbo.roles', 'can_mover') IS NULL
    ALTER TABLE dbo.roles ADD can_mover BIT NOT NULL CONSTRAINT DF_roles_can_mover DEFAULT (1);
GO
IF COL_LENGTH('dbo.roles', 'can_copiar') IS NULL
    ALTER TABLE dbo.roles ADD can_copiar BIT NOT NULL CONSTRAINT DF_roles_can_copiar DEFAULT (1);
GO
IF COL_LENGTH('dbo.roles', 'can_eliminar') IS NULL
    ALTER TABLE dbo.roles ADD can_eliminar BIT NOT NULL CONSTRAINT DF_roles_can_eliminar DEFAULT (1);
GO
IF COL_LENGTH('dbo.roles', 'can_compartir') IS NULL
    ALTER TABLE dbo.roles ADD can_compartir BIT NOT NULL CONSTRAINT DF_roles_can_compartir DEFAULT (0);
GO

-- El rol Administrador puede compartir; los demás se ajustan desde la pantalla.
UPDATE dbo.roles SET can_compartir = 1 WHERE nombre = 'Administrador' AND can_compartir = 0;
GO

/* ── 3. NIVELES DE ACCESO ─────────────────────────────────────────────────── */
IF COL_LENGTH('dbo.niveles_acceso', 'can_ver') IS NULL
    ALTER TABLE dbo.niveles_acceso ADD can_ver BIT NOT NULL CONSTRAINT DF_niveles_can_ver DEFAULT (1);
GO
IF COL_LENGTH('dbo.niveles_acceso', 'can_leer') IS NULL
    ALTER TABLE dbo.niveles_acceso ADD can_leer BIT NOT NULL CONSTRAINT DF_niveles_can_leer DEFAULT (1);
GO
IF COL_LENGTH('dbo.niveles_acceso', 'can_descargar') IS NULL
    ALTER TABLE dbo.niveles_acceso ADD can_descargar BIT NOT NULL CONSTRAINT DF_niveles_can_descargar DEFAULT (1);
GO
IF COL_LENGTH('dbo.niveles_acceso', 'can_imprimir') IS NULL
    ALTER TABLE dbo.niveles_acceso ADD can_imprimir BIT NOT NULL CONSTRAINT DF_niveles_can_imprimir DEFAULT (1);
GO
IF COL_LENGTH('dbo.niveles_acceso', 'can_modificar') IS NULL
    ALTER TABLE dbo.niveles_acceso ADD can_modificar BIT NOT NULL CONSTRAINT DF_niveles_can_modificar DEFAULT (1);
GO
IF COL_LENGTH('dbo.niveles_acceso', 'can_mover') IS NULL
    ALTER TABLE dbo.niveles_acceso ADD can_mover BIT NOT NULL CONSTRAINT DF_niveles_can_mover DEFAULT (1);
GO
IF COL_LENGTH('dbo.niveles_acceso', 'can_copiar') IS NULL
    ALTER TABLE dbo.niveles_acceso ADD can_copiar BIT NOT NULL CONSTRAINT DF_niveles_can_copiar DEFAULT (1);
GO
IF COL_LENGTH('dbo.niveles_acceso', 'can_eliminar') IS NULL
    ALTER TABLE dbo.niveles_acceso ADD can_eliminar BIT NOT NULL CONSTRAINT DF_niveles_can_eliminar DEFAULT (1);
GO
IF COL_LENGTH('dbo.niveles_acceso', 'can_compartir') IS NULL
    ALTER TABLE dbo.niveles_acceso ADD can_compartir BIT NOT NULL CONSTRAINT DF_niveles_can_compartir DEFAULT (0);
GO

-- Perfil sugerido para la banca de segundo piso: consulta, imprime y descarga,
-- pero no modifica ni elimina (se puede cambiar desde la pantalla de niveles).
UPDATE dbo.niveles_acceso
SET can_modificar = 0, can_mover = 0, can_eliminar = 0, can_compartir = 0
WHERE nombre LIKE '%Segundo%' AND can_modificar = 1;
GO

/* ── 4. VERIFICACIÓN ──────────────────────────────────────────────────────── */
SELECT 'comparticiones' AS tabla, COUNT(*) AS columnas_nuevas
FROM sys.columns
WHERE object_id = OBJECT_ID('dbo.comparticiones')
  AND name IN ('can_descargar', 'can_mover', 'can_copiar', 'can_compartir')
UNION ALL
SELECT 'roles', COUNT(*)
FROM sys.columns
WHERE object_id = OBJECT_ID('dbo.roles')
  AND name IN ('can_ver', 'can_leer', 'can_descargar', 'can_imprimir', 'can_modificar',
               'can_mover', 'can_copiar', 'can_eliminar', 'can_compartir')
UNION ALL
SELECT 'niveles_acceso', COUNT(*)
FROM sys.columns
WHERE object_id = OBJECT_ID('dbo.niveles_acceso')
  AND name IN ('can_ver', 'can_leer', 'can_descargar', 'can_imprimir', 'can_modificar',
               'can_mover', 'can_copiar', 'can_eliminar', 'can_compartir');
GO
