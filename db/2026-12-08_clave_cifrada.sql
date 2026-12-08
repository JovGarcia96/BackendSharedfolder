/* =====================================================================
   FinDrive · Migración 08/12/2026
   Copia cifrada de la contraseña para consulta del administrador
   ---------------------------------------------------------------------
   Guarda la última contraseña asignada desde el panel, cifrada con AES-256
   (Servicios/ClaveVisible.cs). El login sigue validando contra el hash; esta
   columna solo alimenta el botón "ver contraseña" del panel de usuarios.
   Idempotente.
   ===================================================================== */

SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

IF COL_LENGTH('dbo.usuarios', 'clave_cifrada') IS NULL
    ALTER TABLE [dbo].[usuarios] ADD [clave_cifrada] [nvarchar](400) NULL;
GO

PRINT 'Migración 2026-12-08_clave_cifrada aplicada correctamente.';
GO
