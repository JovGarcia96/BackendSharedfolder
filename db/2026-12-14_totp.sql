/* =====================================================================
   FinDrive · Migración 14/12/2026
   Doble factor de autenticación (TOTP / Google Authenticator)
   ---------------------------------------------------------------------
   - totp_secret:        secreto Base32 del usuario (se genera al vincular la app).
   - totp_habilitado:    1 cuando el usuario confirmó un código correcto.
   - totp_verificado_en: fecha de activación, para mostrarla en la vista.
   Idempotente: se puede ejecutar varias veces.
   ===================================================================== */

SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

IF COL_LENGTH('dbo.usuarios', 'totp_secret') IS NULL
    ALTER TABLE [dbo].[usuarios] ADD [totp_secret] [nvarchar](64) NULL;
GO

IF COL_LENGTH('dbo.usuarios', 'totp_habilitado') IS NULL
    ALTER TABLE [dbo].[usuarios] ADD [totp_habilitado] [bit] NOT NULL
        CONSTRAINT [DF_usuarios_totp_habilitado] DEFAULT ((0));
GO

IF COL_LENGTH('dbo.usuarios', 'totp_verificado_en') IS NULL
    ALTER TABLE [dbo].[usuarios] ADD [totp_verificado_en] [datetime] NULL;
GO

PRINT 'Migración 2026-12-14_totp aplicada correctamente.';
GO

/* ── Verificación ─────────────────────────────────────────────────────── */
SELECT COUNT(*) AS columnas_totp
FROM sys.columns
WHERE object_id = OBJECT_ID('dbo.usuarios')
  AND name IN ('totp_secret', 'totp_habilitado', 'totp_verificado_en');
GO
