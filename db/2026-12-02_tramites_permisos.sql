/* =====================================================================================
   FinDrive · Migración Trámites como centro de control (2026-12-02)
   -------------------------------------------------------------------------------------
   Cambios:
   1. Módulos del menú (permisos_modulos) y su asignación a roles (roles_permisos_modulos).
   2. Módulos propios por usuario (usuarios_permisos_modulos): si el usuario tiene filas
      aquí, esos son EXACTAMENTE sus módulos; si no, hereda los del rol.
   3. Catálogo de requisitos: vigencia_dias y obligatorio.
   4. Documentos del trámite: vínculo al archivo subido, vencimiento, estado de
      validación, resultado del análisis, auditoría y hash SHA-256 (duplicados).
   5. Entregas por canal (notificaciones_canales): email / whatsapp / webpush con estado
      pendiente / enviado / fallido / simulado.

   El script es idempotente: puede ejecutarse varias veces sin error.
   No borra datos ni columnas existentes.
   ===================================================================================== */

SET NOCOUNT ON;
GO

/* 1. Catálogo de módulos --------------------------------------------------------------- */
IF OBJECT_ID('dbo.permisos_modulos', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.permisos_modulos (
        id          int IDENTITY(1,1) NOT NULL CONSTRAINT PK_permisos_modulos PRIMARY KEY,
        nombre      nvarchar(100) NOT NULL,
        clave       nvarchar(60)  NOT NULL,
        descripcion nvarchar(255) NULL,
        orden       int           NOT NULL CONSTRAINT DF_permisos_modulos_orden DEFAULT (0),
        activo      bit           NOT NULL CONSTRAINT DF_permisos_modulos_activo DEFAULT (1)
    );
    CREATE UNIQUE INDEX UX_permisos_modulos_clave ON dbo.permisos_modulos (clave);
    PRINT 'Tabla permisos_modulos creada.';
END
ELSE
    PRINT 'La tabla permisos_modulos ya existe.';
GO

IF NOT EXISTS (SELECT 1 FROM dbo.permisos_modulos WHERE clave = 'inicio')
BEGIN
    INSERT INTO dbo.permisos_modulos (nombre, clave, descripcion, orden, activo) VALUES
        ('Inicio',                 'inicio',               'Panel de inicio y actividad reciente', 1, 1),
        ('Trámites notariales',    'tramites-notariales',  'Expedientes, requisitos y vencimientos', 2, 1),
        ('Catálogo de bancos',     'banco',                'Bancos y banca primer piso', 3, 1),
        ('Giros comerciales',      'giros-comerciales',    'Giros y su relación con dominios', 4, 1),
        ('Banca primer piso',      'banca-primer-piso',    'Operación de banca primer piso', 5, 1),
        ('Banca segundo piso',     'banca-segundo-piso',   'Cuentas fintech y plataformas', 6, 1),
        ('Dominios',               'dominios',             'Dominios, vencimientos y renovaciones', 7, 1),
        ('Panel de control',       'panel-control',        'Usuarios, roles, permisos y niveles', 8, 1),
        ('Enviar notificaciones',  'enviar-notificaciones','Avisos manuales a usuarios', 9, 1),
        ('Mis archivos',           'mis-archivos',         'Carpetas y documentos del usuario', 10, 1),
        ('Compartidos',            'compartidos',          'Archivos compartidos con el usuario', 11, 1),
        ('Recientes',              'recientes',            'Actividad reciente', 12, 1),
        ('Configuraciones',        'configuraciones',      'Configuración y estado del sistema', 13, 1);
    PRINT 'Módulos base insertados.';
END
GO

IF OBJECT_ID('dbo.roles_permisos_modulos', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.roles_permisos_modulos (
        id                int IDENTITY(1,1) NOT NULL CONSTRAINT PK_roles_permisos_modulos PRIMARY KEY,
        rol_id            int NOT NULL,
        permiso_modulo_id int NOT NULL,
        fecha_asignacion  datetime2(7) NOT NULL CONSTRAINT DF_roles_permisos_modulos_fecha DEFAULT (GETDATE()),
        CONSTRAINT FK_roles_permisos_modulos_roles FOREIGN KEY (rol_id) REFERENCES dbo.roles (id) ON DELETE CASCADE,
        CONSTRAINT FK_roles_permisos_modulos_modulos FOREIGN KEY (permiso_modulo_id) REFERENCES dbo.permisos_modulos (id)
    );
    CREATE UNIQUE INDEX UX_roles_permisos_modulos ON dbo.roles_permisos_modulos (rol_id, permiso_modulo_id);
    PRINT 'Tabla roles_permisos_modulos creada.';
END
ELSE
    PRINT 'La tabla roles_permisos_modulos ya existe.';
GO

/* Herencia por defecto: el rol administrador recibe todos los módulos y el rol
   usuario los módulos básicos, solo si aún no tienen ninguno asignado. */
IF OBJECT_ID('dbo.roles_permisos_modulos', 'U') IS NOT NULL
BEGIN
    INSERT INTO dbo.roles_permisos_modulos (rol_id, permiso_modulo_id)
    SELECT r.id, p.id
    FROM dbo.roles r
    CROSS JOIN dbo.permisos_modulos p
    WHERE LOWER(r.nombre) LIKE '%admin%'
      AND NOT EXISTS (SELECT 1 FROM dbo.roles_permisos_modulos x WHERE x.rol_id = r.id);

    INSERT INTO dbo.roles_permisos_modulos (rol_id, permiso_modulo_id)
    SELECT r.id, p.id
    FROM dbo.roles r
    JOIN dbo.permisos_modulos p ON p.clave IN ('inicio', 'mis-archivos', 'tramites-notariales')
    WHERE LOWER(r.nombre) NOT LIKE '%admin%'
      AND NOT EXISTS (SELECT 1 FROM dbo.roles_permisos_modulos x WHERE x.rol_id = r.id);
    PRINT 'Módulos heredados por rol inicializados (solo roles sin módulos).';
END
GO

/* 2. Módulos propios por usuario ------------------------------------------------------- */
IF OBJECT_ID('dbo.usuarios_permisos_modulos', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.usuarios_permisos_modulos (
        id                int IDENTITY(1,1) NOT NULL CONSTRAINT PK_usuarios_permisos_modulos PRIMARY KEY,
        usuario_id        int NOT NULL,
        permiso_modulo_id int NOT NULL,
        fecha_asignacion  datetime2(7) NOT NULL CONSTRAINT DF_usuarios_permisos_modulos_fecha DEFAULT (GETDATE()),
        CONSTRAINT FK_usuarios_permisos_modulos_usuarios FOREIGN KEY (usuario_id) REFERENCES dbo.usuarios (id_usuario) ON DELETE CASCADE,
        CONSTRAINT FK_usuarios_permisos_modulos_modulos FOREIGN KEY (permiso_modulo_id) REFERENCES dbo.permisos_modulos (id)
    );
    CREATE UNIQUE INDEX UX_usuarios_permisos_modulos ON dbo.usuarios_permisos_modulos (usuario_id, permiso_modulo_id);
    PRINT 'Tabla usuarios_permisos_modulos creada.';
END
ELSE
    PRINT 'La tabla usuarios_permisos_modulos ya existe.';
GO

/* 3. Vigencia y obligatoriedad del catálogo de requisitos ------------------------------ */
IF COL_LENGTH('dbo.documentos_requeridos_catalogo', 'vigencia_dias') IS NULL
BEGIN
    ALTER TABLE dbo.documentos_requeridos_catalogo ADD vigencia_dias int NULL;
    PRINT 'Columna documentos_requeridos.vigencia_dias agregada.';
END
ELSE
    PRINT 'La columna documentos_requeridos.vigencia_dias ya existe.';
GO

IF COL_LENGTH('dbo.documentos_requeridos_catalogo', 'obligatorio') IS NULL
BEGIN
    ALTER TABLE dbo.documentos_requeridos_catalogo
        ADD obligatorio bit NOT NULL CONSTRAINT DF_documentos_requeridos_obligatorio DEFAULT (1);
    PRINT 'Columna documentos_requeridos.obligatorio agregada.';
END
ELSE
    PRINT 'La columna documentos_requeridos.obligatorio ya existe.';
GO

/* Vigencias típicas (solo donde aún no están definidas). */
UPDATE dbo.documentos_requeridos_catalogo SET vigencia_dias = 365 WHERE vigencia_dias IS NULL AND LOWER(nombre) LIKE '%ine%';
UPDATE dbo.documentos_requeridos_catalogo SET vigencia_dias = 90  WHERE vigencia_dias IS NULL AND (LOWER(nombre) LIKE '%constancia%' OR LOWER(nombre) LIKE '%situación fiscal%');
UPDATE dbo.documentos_requeridos_catalogo SET vigencia_dias = 30  WHERE vigencia_dias IS NULL AND (LOWER(nombre) LIKE '%comprobante%' OR LOWER(nombre) LIKE '%domicilio%');
GO

/* 4. Documentos del trámite ------------------------------------------------------------ */
IF COL_LENGTH('dbo.documentos_tramites', 'archivo_id') IS NULL
    ALTER TABLE dbo.documentos_tramites ADD archivo_id int NULL;
GO
IF COL_LENGTH('dbo.documentos_tramites', 'fecha_vencimiento') IS NULL
    ALTER TABLE dbo.documentos_tramites ADD fecha_vencimiento datetime2(7) NULL;
GO
IF COL_LENGTH('dbo.documentos_tramites', 'estado_validacion') IS NULL
    ALTER TABLE dbo.documentos_tramites
        ADD estado_validacion nvarchar(20) NOT NULL CONSTRAINT DF_documentos_tramite_estado_validacion DEFAULT ('sin_analizar');
GO
IF COL_LENGTH('dbo.documentos_tramites', 'resultado_analisis') IS NULL
    ALTER TABLE dbo.documentos_tramites ADD resultado_analisis nvarchar(max) NULL;
GO
IF COL_LENGTH('dbo.documentos_tramites', 'analizado_en') IS NULL
    ALTER TABLE dbo.documentos_tramites ADD analizado_en datetime2(7) NULL;
GO
IF COL_LENGTH('dbo.documentos_tramites', 'analizado_por_usuario_id') IS NULL
    ALTER TABLE dbo.documentos_tramites ADD analizado_por_usuario_id int NULL;
GO
IF COL_LENGTH('dbo.documentos_tramites', 'hash_archivo') IS NULL
    ALTER TABLE dbo.documentos_tramites ADD hash_archivo nvarchar(64) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_documentos_tramite_carpeta' AND object_id = OBJECT_ID('dbo.documentos_tramites'))
    CREATE INDEX IX_documentos_tramite_carpeta ON dbo.documentos_tramites (carpeta_id, eliminada) INCLUDE (fecha_vencimiento, estado_validacion);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_documentos_tramite_vencimiento' AND object_id = OBJECT_ID('dbo.documentos_tramites'))
    CREATE INDEX IX_documentos_tramite_vencimiento ON dbo.documentos_tramites (fecha_vencimiento) INCLUDE (carpeta_id, estado_validacion);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_documentos_tramite_hash' AND object_id = OBJECT_ID('dbo.documentos_tramites'))
    CREATE INDEX IX_documentos_tramite_hash ON dbo.documentos_tramites (hash_archivo);
GO

/* 5. Entregas por canal ---------------------------------------------------------------- */
IF OBJECT_ID('dbo.notificaciones_canales', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.notificaciones_canales (
        id_notificacion_canal int IDENTITY(1,1) NOT NULL CONSTRAINT PK_notificaciones_canales PRIMARY KEY,
        notificacion_id       int NOT NULL,
        usuario_id            int NOT NULL,
        canal                 nvarchar(20)  NOT NULL,
        destinatario          nvarchar(200) NULL,
        estado                nvarchar(20)  NOT NULL CONSTRAINT DF_notificaciones_canales_estado DEFAULT ('pendiente'),
        intentos              int           NOT NULL CONSTRAINT DF_notificaciones_canales_intentos DEFAULT (0),
        error                 nvarchar(500) NULL,
        fecha_creacion        datetime2(7)  NOT NULL CONSTRAINT DF_notificaciones_canales_fecha DEFAULT (GETDATE()),
        fecha_envio           datetime2(7)  NULL,
        CONSTRAINT FK_notificaciones_canales_notificaciones FOREIGN KEY (notificacion_id) REFERENCES dbo.notificaciones (id_notificacion) ON DELETE CASCADE,
        CONSTRAINT FK_notificaciones_canales_usuarios FOREIGN KEY (usuario_id) REFERENCES dbo.usuarios (id_usuario)
    );
    CREATE INDEX IX_notificaciones_canales_usuario ON dbo.notificaciones_canales (usuario_id, fecha_creacion DESC);
    CREATE INDEX IX_notificaciones_canales_estado ON dbo.notificaciones_canales (estado, canal);
    PRINT 'Tabla notificaciones_canales creada.';
END
ELSE
    PRINT 'La tabla notificaciones_canales ya existe.';
GO

PRINT 'Migración Trámites/permisos/canales terminada.';
GO
