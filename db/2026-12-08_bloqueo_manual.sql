/* =====================================================================
   FinDrive · Migración 08/12/2026
   Bloqueo manual de usuarios por un administrador
   ---------------------------------------------------------------------
   Distingue el bloqueo hecho a propósito por un administrador del bloqueo
   automático por intentos fallidos. Con bloqueado_manual = 1 el login
   muestra el aviso "El usuario ha sido bloqueado. Contacta a soporte
   técnico o al responsable de tu área." y no se desbloquea solo.
   Idempotente.
   ===================================================================== */

SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

IF COL_LENGTH('dbo.usuarios', 'bloqueado_manual') IS NULL
    ALTER TABLE [dbo].[usuarios] ADD [bloqueado_manual] [bit] NOT NULL
        CONSTRAINT [DF_usuarios_bloqueado_manual] DEFAULT ((0));
GO

PRINT 'Migración 2026-12-08_bloqueo_manual aplicada correctamente.';
GO
