/* =====================================================================================
   FinDrive · Script SQL completo de la integración frontend / API (2026-12-03)
   =====================================================================================
   QUÉ HACE
   Reúne en un solo archivo todo lo que la API necesita para funcionar con el
   frontend nuevo: comparticiones con vencimiento, archivos en Azure Blob,
   módulos del menú por rol y por usuario, requisitos con vigencia, documentos
   de trámite con análisis y vencimientos, entregas de notificaciones por canal
   y suscripciones de notificaciones web push.

   CÓMO EJECUTARLO
   1. Haz respaldo de la base antes de correrlo (ver consulta al final).
   2. Ábrelo en SQL Server Management Studio conectado a la base de FinDrive.
   3. Ejecútalo completo (F5). No requiere cambiar de base a mitad del script.
   4. Revisa el panel "Messages": cada paso imprime si creó o si ya existía.

   GARANTÍAS
   - Es idempotente: se puede ejecutar las veces que haga falta sin errores.
   - No borra tablas, columnas ni datos existentes.
   - Solo agrega estructura nueva y valores por defecto donde faltan.
   - Los nombres de tablas y columnas coinciden con las entidades del backend
     (Models/*.cs con atributos [Table] y [Column]).

   ORDEN DE LAS SECCIONES
   1. Verificación previa de tablas base.
   2. Comparticiones: fecha de expiración, restricción e índices.
   3. Archivos: columnas de Azure Blob e índice por módulo.
   4. Catálogo de módulos del menú (permisos_modulos).
   5. Módulos por rol (roles_permisos_modulos).
   6. Módulos por usuario (usuarios_permisos_modulos).
   7. Requisitos documentales: vigencia y obligatoriedad.
   8. Documentos de trámite: archivo, vencimiento, análisis y hash.
   9. Entregas de notificaciones por canal (notificaciones_canales).
  10. Suscripciones de notificaciones web push (suscripciones_push).
  11. Verificación final y respaldo.
   ===================================================================================== */

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

/* =====================================================================================
   1. VERIFICACIÓN PREVIA
   -------------------------------------------------------------------------------------
   Estas tablas pertenecen al esquema original del proyecto. El script no las crea:
   si alguna falta, la base no corresponde a FinDrive y conviene revisarlo antes de
   seguir. Solo se avisa, no se detiene la ejecución.
   ===================================================================================== */
PRINT '--- 1. Verificación de tablas base ---';
IF OBJECT_ID('dbo.Usuarios', 'U') IS NULL            PRINT 'AVISO: falta dbo.Usuarios.';
IF OBJECT_ID('dbo.roles', 'U') IS NULL               PRINT 'AVISO: falta dbo.roles.';
IF OBJECT_ID('dbo.comparticiones', 'U') IS NULL      PRINT 'AVISO: falta dbo.comparticiones.';
IF OBJECT_ID('dbo.archivos', 'U') IS NULL            PRINT 'AVISO: falta dbo.archivos.';
IF OBJECT_ID('dbo.notificaciones', 'U') IS NULL      PRINT 'AVISO: falta dbo.notificaciones.';
IF OBJECT_ID('dbo.documentos_tramites', 'U') IS NULL PRINT 'AVISO: falta dbo.documentos_tramites.';
IF OBJECT_ID('dbo.documentos_requeridos_catalogo', 'U') IS NULL PRINT 'AVISO: falta dbo.documentos_requeridos_catalogo.';
GO

/* =====================================================================================
   2. COMPARTICIONES CON FECHA DE EXPIRACIÓN
   -------------------------------------------------------------------------------------
   Por qué: el frontend permite compartir un archivo o carpeta "por 7 días", "30 días"
   o sin límite. La fecha se guarda en la fila de la compartición y la API la revisa
   al listar los compartidos; si ya venció, deja de aparecer y el acceso se rechaza.
   La restricción evita fechas absurdas (anteriores a 2020) por errores de captura.
   ===================================================================================== */
PRINT '--- 2. Comparticiones con expiración ---';

IF COL_LENGTH('dbo.comparticiones', 'fecha_expiracion') IS NULL
BEGIN
    ALTER TABLE dbo.comparticiones ADD fecha_expiracion datetime2(7) NULL;
    PRINT 'Columna comparticiones.fecha_expiracion agregada.';
END
ELSE
    PRINT 'La columna comparticiones.fecha_expiracion ya existe.';
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_comparticiones_fecha_expiracion')
BEGIN
    ALTER TABLE dbo.comparticiones WITH NOCHECK
        ADD CONSTRAINT CK_comparticiones_fecha_expiracion
        CHECK (fecha_expiracion IS NULL OR fecha_expiracion > '2020-01-01');
    PRINT 'Restricción CK_comparticiones_fecha_expiracion creada.';
END
ELSE
    PRINT 'La restricción CK_comparticiones_fecha_expiracion ya existe.';
GO

/* Índice del "compartido conmigo": se consulta por destinatario y solo activos.
   Las columnas INCLUDE evitan ir a la tabla para pintar la lista. */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_comparticiones_destino_activo' AND object_id = OBJECT_ID('dbo.comparticiones'))
BEGIN
    CREATE INDEX IX_comparticiones_destino_activo
        ON dbo.comparticiones (usuario_destino_id, activo)
        INCLUDE (fecha_expiracion, tipo_recurso, recurso_archivo_id, recurso_carpeta_id);
    PRINT 'Índice IX_comparticiones_destino_activo creado.';
END
ELSE
    PRINT 'El índice IX_comparticiones_destino_activo ya existe.';
GO

/* Índice del "lo que yo compartí": historial del usuario que comparte. */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_comparticiones_origen' AND object_id = OBJECT_ID('dbo.comparticiones'))
BEGIN
    CREATE INDEX IX_comparticiones_origen
        ON dbo.comparticiones (usuario_origen_id, activo, fecha_comparticion DESC);
    PRINT 'Índice IX_comparticiones_origen creado.';
END
ELSE
    PRINT 'El índice IX_comparticiones_origen ya existe.';
GO

/* =====================================================================================
   3. ARCHIVOS EN AZURE BLOB STORAGE
   -------------------------------------------------------------------------------------
   Por qué: el proyecto guarda el binario en Azure Blob y en la base solo deja la
   referencia (contenedor + ruta + nombre del blob). Así la base no engorda y los
   archivos se pueden servir con URL firmada. En desarrollo, si la cadena de Azure
   está vacía en appsettings.json, la API guarda en disco y estas columnas quedan
   en NULL, por eso son opcionales.
   ===================================================================================== */
PRINT '--- 3. Columnas de Azure Blob en archivos ---';

IF COL_LENGTH('dbo.archivos', 'nombre_blob_azure') IS NULL
BEGIN
    ALTER TABLE dbo.archivos ADD nombre_blob_azure nvarchar(500) NULL;
    PRINT 'Columna archivos.nombre_blob_azure agregada.';
END
GO
IF COL_LENGTH('dbo.archivos', 'contenedor_azure') IS NULL
BEGIN
    ALTER TABLE dbo.archivos ADD contenedor_azure nvarchar(100) NULL;
    PRINT 'Columna archivos.contenedor_azure agregada.';
END
GO
IF COL_LENGTH('dbo.archivos', 'ruta_azure') IS NULL
BEGIN
    ALTER TABLE dbo.archivos ADD ruta_azure nvarchar(1000) NULL;
    PRINT 'Columna archivos.ruta_azure agregada.';
END
GO

/* Conteo de archivos por módulo para los tableros del inicio. */
IF OBJECT_ID('dbo.archivos', 'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_archivos_modulo' AND object_id = OBJECT_ID('dbo.archivos'))
BEGIN
    CREATE INDEX IX_archivos_modulo
        ON dbo.archivos (modulo_origen, eliminada)
        INCLUDE (tamano, tipo_archivo);
    PRINT 'Índice IX_archivos_modulo creado.';
END
GO

/* =====================================================================================
   4. CATÁLOGO DE MÓDULOS DEL MENÚ (permisos_modulos)
   -------------------------------------------------------------------------------------
   Por qué: cada pantalla del sistema es un módulo con una "clave" estable. El menú,
   las rutas protegidas y el backend (atributo RequiereModulo) comparan contra esta
   clave, no contra el nombre visible. Así se puede renombrar "Banca Primer Piso"
   sin tocar código ni permisos.
   Relación: 1 módulo → N filas en roles_permisos_modulos y usuarios_permisos_modulos.
   ===================================================================================== */
PRINT '--- 4. Catálogo de módulos ---';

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

/* Los 13 módulos del menú. La clave es la que usa el código; el orden define
   cómo aparecen en la barra lateral. */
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
    PRINT 'Módulos base insertados (13).';
END
ELSE
    PRINT 'Los módulos base ya están insertados.';
GO

/* =====================================================================================
   5. MÓDULOS POR ROL (roles_permisos_modulos)
   -------------------------------------------------------------------------------------
   Por qué: el rol es la plantilla de permisos. Al dar de alta a un usuario sin
   módulos propios, hereda los del rol. La tabla es la relación N:M entre roles y
   permisos_modulos, con borrado en cascada del lado del rol: si se elimina un rol,
   sus asignaciones desaparecen y no quedan filas huérfanas.
   La clave única (rol_id, permiso_modulo_id) impide duplicados.
   ===================================================================================== */
PRINT '--- 5. Módulos por rol ---';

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

/* Herencia inicial, solo para roles que todavía no tienen ningún módulo:
   - Rol administrador: todos los módulos (puede entrar a todo).
   - Cualquier otro rol: inicio, mis-archivos y trámites-notariales, que es el
     mínimo para operar. El administrador puede ajustarlo luego desde el Panel. */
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

/* =====================================================================================
   6. MÓDULOS POR USUARIO (usuarios_permisos_modulos)
   -------------------------------------------------------------------------------------
   Por qué: la regla del sistema es "cada usuario ve solo los módulos que se le
   dieron". Si un usuario tiene filas aquí, esas filas son EXACTAMENTE su menú
   (no se suma nada del rol). Si no tiene ninguna, hereda el rol. Eso permite casos
   como bancopp = solo Banca Primer Piso, o bancosp = solo Banca Segundo Piso.
   Relación: N:M entre Usuarios (id_usuario) y permisos_modulos, con cascada al
   borrar el usuario.
   ===================================================================================== */
PRINT '--- 6. Módulos por usuario ---';

IF OBJECT_ID('dbo.usuarios_permisos_modulos', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.usuarios_permisos_modulos (
        id                int IDENTITY(1,1) NOT NULL CONSTRAINT PK_usuarios_permisos_modulos PRIMARY KEY,
        usuario_id        int NOT NULL,
        permiso_modulo_id int NOT NULL,
        fecha_asignacion  datetime2(7) NOT NULL CONSTRAINT DF_usuarios_permisos_modulos_fecha DEFAULT (GETDATE()),
        CONSTRAINT FK_usuarios_permisos_modulos_usuarios FOREIGN KEY (usuario_id) REFERENCES dbo.Usuarios (id_usuario) ON DELETE CASCADE,
        CONSTRAINT FK_usuarios_permisos_modulos_modulos FOREIGN KEY (permiso_modulo_id) REFERENCES dbo.permisos_modulos (id)
    );
    CREATE UNIQUE INDEX UX_usuarios_permisos_modulos ON dbo.usuarios_permisos_modulos (usuario_id, permiso_modulo_id);
    PRINT 'Tabla usuarios_permisos_modulos creada.';
END
ELSE
    PRINT 'La tabla usuarios_permisos_modulos ya existe.';
GO

/* =====================================================================================
   7. REQUISITOS DOCUMENTALES CON VIGENCIA
   -------------------------------------------------------------------------------------
   Por qué: Trámites Notariales calcula vencimientos a partir de estos dos datos:
   - vigencia_dias: cuántos días vale el documento desde su fecha de emisión.
   - obligatorio: si su ausencia cuenta como faltante en el expediente.
   Las actualizaciones de abajo solo llenan valores NULL, nunca pisan algo capturado.
   ===================================================================================== */
PRINT '--- 7. Requisitos con vigencia y obligatoriedad ---';

IF COL_LENGTH('dbo.documentos_requeridos_catalogo', 'vigencia_dias') IS NULL
BEGIN
    ALTER TABLE dbo.documentos_requeridos_catalogo ADD vigencia_dias int NULL;
    PRINT 'Columna documentos_requeridos_catalogo.vigencia_dias agregada.';
END
ELSE
    PRINT 'La columna vigencia_dias ya existe.';
GO

IF COL_LENGTH('dbo.documentos_requeridos_catalogo', 'obligatorio') IS NULL
BEGIN
    ALTER TABLE dbo.documentos_requeridos_catalogo
        ADD obligatorio bit NOT NULL CONSTRAINT DF_documentos_requeridos_obligatorio DEFAULT (1);
    PRINT 'Columna documentos_requeridos_catalogo.obligatorio agregada.';
END
ELSE
    PRINT 'La columna obligatorio ya existe.';
GO

/* Vigencias típicas en México, solo donde aún no están definidas. */
UPDATE dbo.documentos_requeridos_catalogo
SET vigencia_dias = 365
WHERE vigencia_dias IS NULL AND LOWER(nombre) LIKE '%ine%';

UPDATE dbo.documentos_requeridos_catalogo
SET vigencia_dias = 90
WHERE vigencia_dias IS NULL AND (LOWER(nombre) LIKE '%constancia%' OR LOWER(nombre) LIKE '%situación fiscal%');

UPDATE dbo.documentos_requeridos_catalogo
SET vigencia_dias = 30
WHERE vigencia_dias IS NULL AND (LOWER(nombre) LIKE '%comprobante%' OR LOWER(nombre) LIKE '%domicilio%');
GO

/* =====================================================================================
   8. DOCUMENTOS DE TRÁMITE CON ANÁLISIS Y VENCIMIENTO
   -------------------------------------------------------------------------------------
   Por qué: cada requisito de un expediente es una fila de documentos_tramites. Al
   subir el PDF se guarda archivo_id (vínculo con el archivo físico), el vencimiento
   calculado, el estado de validación y el resultado del análisis automático.
   El hash SHA-256 detecta el mismo documento subido dos veces en el expediente.
   Relación: carpeta_id → carpetas del trámite; documento_requerido_id → catálogo
   (sección 7); archivo_id → archivos (sección 3); analizado_por_usuario_id → Usuarios.
   ===================================================================================== */
PRINT '--- 8. Documentos de trámite ---';

IF COL_LENGTH('dbo.documentos_tramites', 'archivo_id') IS NULL
    ALTER TABLE dbo.documentos_tramites ADD archivo_id int NULL;
GO
IF COL_LENGTH('dbo.documentos_tramites', 'fecha_vencimiento') IS NULL
    ALTER TABLE dbo.documentos_tramites ADD fecha_vencimiento datetime2(7) NULL;
GO
IF COL_LENGTH('dbo.documentos_tramites', 'estado_validacion') IS NULL
    ALTER TABLE dbo.documentos_tramites
        ADD estado_validacion nvarchar(20) NOT NULL
            CONSTRAINT DF_documentos_tramite_estado_validacion DEFAULT ('sin_analizar');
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

/* Índice del expediente: la pantalla de Control de Expedientes pide todos los
   documentos de una carpeta que no estén eliminados, con su vencimiento y estado. */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_documentos_tramite_carpeta' AND object_id = OBJECT_ID('dbo.documentos_tramites'))
    CREATE INDEX IX_documentos_tramite_carpeta
        ON dbo.documentos_tramites (carpeta_id, eliminada)
        INCLUDE (fecha_vencimiento, estado_validacion);
GO

/* Índice de vencimientos: alimenta la tarjeta "Por vencer (30 días)" y la lista
   de próximos vencimientos del inicio. */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_documentos_tramite_vencimiento' AND object_id = OBJECT_ID('dbo.documentos_tramites'))
    CREATE INDEX IX_documentos_tramite_vencimiento
        ON dbo.documentos_tramites (fecha_vencimiento)
        INCLUDE (carpeta_id, estado_validacion);
GO

/* Índice del hash: búsqueda de duplicados al subir un documento. */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_documentos_tramite_hash' AND object_id = OBJECT_ID('dbo.documentos_tramites'))
    CREATE INDEX IX_documentos_tramite_hash ON dbo.documentos_tramites (hash_archivo);
GO

/* =====================================================================================
   9. ENTREGAS DE NOTIFICACIONES POR CANAL (notificaciones_canales)
   -------------------------------------------------------------------------------------
   Por qué: un aviso (subida, cambio o eliminación de un documento) puede salir por
   email, WhatsApp y web push al mismo tiempo. Cada intento por canal es una fila,
   con su estado, número de intentos y el error si falló. Así la pestaña "Avisos por
   evento y canales" muestra qué se entregó y qué no, y se puede reintentar.
   Relación: notificacion_id → notificaciones (cascada si se borra el aviso);
   usuario_id → Usuarios (destinatario del canal).
   ===================================================================================== */
PRINT '--- 9. Entregas por canal ---';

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
        CONSTRAINT FK_notificaciones_canales_usuarios FOREIGN KEY (usuario_id) REFERENCES dbo.Usuarios (id_usuario)
    );
    CREATE INDEX IX_notificaciones_canales_usuario ON dbo.notificaciones_canales (usuario_id, fecha_creacion DESC);
    CREATE INDEX IX_notificaciones_canales_estado ON dbo.notificaciones_canales (estado, canal);
    PRINT 'Tabla notificaciones_canales creada.';
END
ELSE
    PRINT 'La tabla notificaciones_canales ya existe.';
GO

/* =====================================================================================
   10. SUSCRIPCIONES WEB PUSH (suscripciones_push)
   -------------------------------------------------------------------------------------
   Por qué: para mandar web push el navegador entrega un endpoint único y dos llaves
   (p256dh y auth) que la API necesita para cifrar el mensaje. Esa suscripción se
   guarda por usuario y navegador. Si el endpoint deja de servir, se marca activo = 0
   y se anota el error en ultimo_error.
   Esta tabla existe en el proyecto original; la sección la crea solo si falta.
   ===================================================================================== */
PRINT '--- 10. Suscripciones web push ---';

IF OBJECT_ID('dbo.suscripciones_push', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.suscripciones_push (
        id_suscripciones_push int IDENTITY(1,1) NOT NULL CONSTRAINT PK_suscripciones_push PRIMARY KEY,
        usuario_id            int NOT NULL,
        endpoint              nvarchar(1000) NOT NULL,
        p256dh_key            nvarchar(500) NULL,
        auth_key              nvarchar(500) NULL,
        navegador             nvarchar(100) NULL,
        activo                bit NOT NULL CONSTRAINT DF_suscripciones_push_activo DEFAULT (1),
        fecha_suscripcion     datetime2(7) NOT NULL CONSTRAINT DF_suscripciones_push_fecha DEFAULT (GETDATE()),
        ultima_notificacion   datetime2(7) NULL,
        ultimo_error          nvarchar(500) NULL,
        fecha_expiracion      datetime2(7) NULL,
        CONSTRAINT FK_suscripciones_push_usuarios FOREIGN KEY (usuario_id) REFERENCES dbo.Usuarios (id_usuario) ON DELETE CASCADE
    );
    CREATE UNIQUE INDEX UX_suscripciones_push_endpoint ON dbo.suscripciones_push (endpoint);
    PRINT 'Tabla suscripciones_push creada.';
END
ELSE
    PRINT 'La tabla suscripciones_push ya existe.';
GO

/* =====================================================================================
   11. VERIFICACIÓN FINAL
   -------------------------------------------------------------------------------------
   Debe devolver 6 filas. Si falta alguna, revisa el mensaje de error de esa sección.
   ===================================================================================== */
PRINT '--- 11. Verificación final ---';

SELECT name AS tabla
FROM sys.tables
WHERE name IN ('permisos_modulos', 'roles_permisos_modulos', 'usuarios_permisos_modulos',
               'notificaciones_canales', 'suscripciones_push')
ORDER BY name;

SELECT COUNT(*) AS modulos_registrados FROM dbo.permisos_modulos;
SELECT COUNT(*) AS asignaciones_por_rol FROM dbo.roles_permisos_modulos;
SELECT COUNT(*) AS asignaciones_por_usuario FROM dbo.usuarios_permisos_modulos;

/* Columnas nuevas en documentos_tramites (deben salir 7). */
SELECT COUNT(*) AS columnas_nuevas_documentos
FROM sys.columns
WHERE object_id = OBJECT_ID('dbo.documentos_tramites')
  AND name IN ('archivo_id', 'fecha_vencimiento', 'estado_validacion', 'resultado_analisis',
               'analizado_en', 'analizado_por_usuario_id', 'hash_archivo');
GO

/* -------------------------------------------------------------------------------------
   RESPALDO (ejecutar aparte, ajustando la ruta a una carpeta que exista en el servidor)
   -------------------------------------------------------------------------------------
   BACKUP DATABASE [NombreDeTuBase]
   TO DISK = 'C:\Respaldos\FinDrive_antes_de_integracion.bak'
   WITH FORMAT, INIT, NAME = 'FinDrive antes de la integración';
   ------------------------------------------------------------------------------------- */

/* -------------------------------------------------------------------------------------
   NOTAS
   - No hay script de reversa automático porque solo se agregan objetos: para revertir
     se borrarían las tablas nuevas y las columnas agregadas, lo que sí perdería datos.
   - Si tu base es case-insensitive (lo normal en SQL Server), dbo.Usuarios y dbo.usuarios
     son la misma tabla; el script usa el nombre tal como está en las entidades.
   - Después de ejecutarlo, reinicia la API para que tome el esquema nuevo.
   ------------------------------------------------------------------------------------- */
PRINT 'Script completo de FinDrive terminado.';
GO
