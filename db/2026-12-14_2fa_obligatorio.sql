/* =====================================================================
   FinDrive · Migración 14/12/2026
   Activación obligatoria del doble factor
   ---------------------------------------------------------------------
   - totp_obligatorio: 1 cuando la cuenta todavía debe activar Google
     Authenticator. Se marca sola en el primer inicio de sesión y en el
     alta de usuarios nuevos; se limpia cuando el usuario confirma el
     código de 6 dígitos.
   Idempotente: se puede ejecutar varias veces.
   ===================================================================== */

SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

IF COL_LENGTH('dbo.usuarios', 'totp_obligatorio') IS NULL
    ALTER TABLE [dbo].[usuarios] ADD [totp_obligatorio] [bit] NOT NULL
        CONSTRAINT [DF_usuarios_totp_obligatorio] DEFAULT ((0));
GO

/* Los usuarios que nunca entraron quedan marcados para activar el doble
   factor en su primer inicio de sesión. */
UPDATE [dbo].[usuarios]
SET [totp_obligatorio] = 1
WHERE [ultimo_acceso] IS NULL
  AND [totp_habilitado] = 0;
GO

PRINT 'Migración 2026-12-14_2fa_obligatorio aplicada correctamente.';
GO

/* ── Verificación ─────────────────────────────────────────────────────── */
SELECT COUNT(*) AS columna_totp_obligatorio
FROM sys.columns
WHERE object_id = OBJECT_ID('dbo.usuarios')
  AND name = 'totp_obligatorio';
GO
