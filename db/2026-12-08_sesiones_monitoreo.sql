/* =====================================================================
   FinDrive · Migración 08/12/2026
   Módulo de supervisión de sesiones (solo super administradores)
   ---------------------------------------------------------------------
   Agrega a sesiones_activas los datos que muestra el nuevo módulo:
   última actividad, fecha y motivo de cierre, ubicación aproximada y
   dispositivo/navegador/sistema operativo detectados del User-Agent.

   Es idempotente: puede ejecutarse varias veces sin error y sobre bases
   que ya tengan algunas de las columnas.
   ===================================================================== */

SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

IF COL_LENGTH('dbo.sesiones_activas', 'ultima_actividad') IS NULL
    ALTER TABLE [dbo].[sesiones_activas] ADD [ultima_actividad] [datetime] NULL;
GO
IF COL_LENGTH('dbo.sesiones_activas', 'fecha_cierre') IS NULL
    ALTER TABLE [dbo].[sesiones_activas] ADD [fecha_cierre] [datetime] NULL;
GO
IF COL_LENGTH('dbo.sesiones_activas', 'motivo_cierre') IS NULL
    ALTER TABLE [dbo].[sesiones_activas] ADD [motivo_cierre] [varchar](50) NULL;
GO
IF COL_LENGTH('dbo.sesiones_activas', 'ubicacion') IS NULL
    ALTER TABLE [dbo].[sesiones_activas] ADD [ubicacion] [varchar](150) NULL;
GO
IF COL_LENGTH('dbo.sesiones_activas', 'dispositivo') IS NULL
    ALTER TABLE [dbo].[sesiones_activas] ADD [dispositivo] [varchar](50) NULL;
GO
IF COL_LENGTH('dbo.sesiones_activas', 'navegador') IS NULL
    ALTER TABLE [dbo].[sesiones_activas] ADD [navegador] [varchar](80) NULL;
GO
IF COL_LENGTH('dbo.sesiones_activas', 'sistema_operativo') IS NULL
    ALTER TABLE [dbo].[sesiones_activas] ADD [sistema_operativo] [varchar](80) NULL;
GO

-- Las sesiones anteriores a esta versión no tienen última actividad: se toma su inicio
-- para que el corte por inactividad funcione desde el primer momento.
UPDATE [dbo].[sesiones_activas]
   SET [ultima_actividad] = [fecha_inicio]
 WHERE [ultima_actividad] IS NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_sesiones_activas_monitoreo' AND object_id = OBJECT_ID('dbo.sesiones_activas'))
    CREATE INDEX [IX_sesiones_activas_monitoreo] ON [dbo].[sesiones_activas] ([activa], [fecha_inicio] DESC);
GO

PRINT 'Migración 2026-12-08_sesiones_monitoreo aplicada correctamente.';
GO
