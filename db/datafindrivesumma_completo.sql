/* =====================================================================================
   FinDrive Summa · Base de datos completa para levantar en local
   =====================================================================================
   QUÉ ES ESTE ARCHIVO
   Es el esquema completo de tu base (tal como lo exportaste) más todas las mejoras
   de la integración con el frontend nuevo, más los datos mínimos para poder entrar
   al sistema y ver los expedientes de ejemplo.

   CÓMO USARLO
   1. Ábrelo en SQL Server Management Studio (o Azure Data Studio).
   2. Ejecútalo completo con F5. No hace falta cambiar de base a mano: el script
      crea la base si no existe y se coloca en ella.
   3. Al terminar, configura la cadena de conexión en appsettings.json del backend
      (ConnectionStrings:DefaultConnection) y arranca la API con dotnet run.
   4. Entra al frontend con admin / Admin#2026.

   SE PUEDE EJECUTAR DOS VECES
   - Si la base está vacía, crea las 36 tablas, 6 vistas, relaciones y restricciones.
   - Si la base ya tiene el esquema, omite la creación (no borra nada) y solo aplica
     las mejoras nuevas y los datos que falten.
   - Ninguna sección borra tablas, columnas ni registros.

   ESTRUCTURA
   PARTE 1  Esquema original (tablas, vistas, llaves foráneas, restricciones).
   PARTE 2  Mejoras de la integración: módulos por usuario, vencimientos,
            análisis de documentos, canales de notificación y expiración de
            comparticiones.
   PARTE 3  Datos iniciales: niveles, roles, módulos, usuarios de prueba,
            catálogo de requisitos y dos expedientes de ejemplo.
   PARTE 4  Verificación final.
   ===================================================================================== */

/* -------------------------------------------------------------------------------------
   Creación de la base (solo si no existe) y colocación en ella.
   El nombre debe coincidir con el de tu appsettings.json.
   ------------------------------------------------------------------------------------- */
IF DB_ID(N'findrivesumma') IS NULL
BEGIN
    PRINT 'Creando la base findrivesumma...';
    CREATE DATABASE [findrivesumma];
END
ELSE
    PRINT 'La base findrivesumma ya existe; se reutiliza.';
GO

USE [findrivesumma];
GO

/* -------------------------------------------------------------------------------------
   La PARTE 1 está protegida objeto por objeto: si una tabla, vista, llave foránea o
   restricción ya existe, se omite y se sigue con lo demás. Por eso el archivo sirve
   tanto para una base nueva como para una que ya tiene el esquema, sin borrar nada.
   ------------------------------------------------------------------------------------- */
PRINT 'PARTE 1: esquema base (se omite lo que ya exista).';
GO

/****** Object:  User [NT AUTHORITY\SYSTEM]    Script Date: 03/12/2026 04:14:06 p. m. ******/
IF EXISTS (SELECT 1 FROM sys.server_principals WHERE name = N'NT AUTHORITY\SYSTEM')
   AND NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'NT AUTHORITY\SYSTEM')
BEGIN
    CREATE USER [NT AUTHORITY\SYSTEM] FOR LOGIN [NT AUTHORITY\SYSTEM] WITH DEFAULT_SCHEMA=[dbo];
END
GO
/****** Object:  User [NT Service\SqlServerExtension]    Script Date: 03/12/2026 04:14:06 p. m. ******/
IF EXISTS (SELECT 1 FROM sys.server_principals WHERE name = N'NT Service\SqlServerExtension')
   AND NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'NT Service\SqlServerExtension')
BEGIN
    CREATE USER [NT Service\SqlServerExtension] FOR LOGIN [NT Service\SqlServerExtension] WITH DEFAULT_SCHEMA=[dbo];
END
GO
/****** Object:  Table [dbo].[carpetas]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.carpetas', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[carpetas](
	[id] [int] IDENTITY(1,1) NOT NULL,
	[nombre] [varchar](255) NOT NULL,
	[usuario_propietario_id] [int] NOT NULL,
	[carpeta_padre_id] [int] NULL,
	[modulo_origen] [varchar](30) NOT NULL,
	[tipo_persona] [varchar](10) NULL,
	[tamano_total] [bigint] NOT NULL,
	[eliminada] [bit] NOT NULL,
	[activo] [bit] NOT NULL,
	[fecha_creacion] [datetime] NOT NULL,
	[fecha_modificacion] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[archivos]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.archivos', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[archivos](
	[id] [int] IDENTITY(1,1) NOT NULL,
	[nombre] [varchar](255) NOT NULL,
	[carpeta_id] [int] NULL,
	[usuario_propietario_id] [int] NOT NULL,
	[tipo_archivo] [varchar](20) NOT NULL,
	[extension] [varchar](20) NULL,
	[tamano] [bigint] NOT NULL,
	[tamano_legible] [varchar](20) NULL,
	[ruta_archivo] [varchar](1000) NULL,
	[nombre_blob_azure] [varchar](500) NULL,
	[contenedor_azure] [varchar](200) NULL,
	[ruta_azure] [varchar](1000) NULL,
	[status] [varchar](20) NOT NULL,
	[requerido] [bit] NOT NULL,
	[modulo_origen] [varchar](30) NOT NULL,
	[eliminada] [bit] NOT NULL,
	[creado_por_usuario_id] [int] NULL,
	[fecha_creacion] [datetime] NOT NULL,
	[fecha_modificacion] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[comparticiones]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.comparticiones', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[comparticiones](
	[id] [int] IDENTITY(1,1) NOT NULL,
	[tipo_recurso] [varchar](10) NOT NULL,
	[recurso_carpeta_id] [int] NULL,
	[recurso_archivo_id] [int] NULL,
	[usuario_origen_id] [int] NOT NULL,
	[usuario_destino_id] [int] NOT NULL,
	[modulo_origen] [varchar](30) NOT NULL,
	[can_ver] [bit] NOT NULL,
	[can_leer] [bit] NOT NULL,
	[can_escribir] [bit] NOT NULL,
	[can_modificar] [bit] NOT NULL,
	[can_eliminar] [bit] NOT NULL,
	[can_imprimir] [bit] NOT NULL,
	[activo] [bit] NOT NULL,
	[fecha_comparticion] [datetime] NOT NULL,
	[fecha_modificacion] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  View [dbo].[v_estadisticas_banca_primer_piso]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE OR ALTER VIEW [dbo].[v_estadisticas_banca_primer_piso]
AS
SELECT
    (SELECT COUNT(*) FROM archivos
        WHERE modulo_origen='banca_primer_piso'
        AND eliminada=0) AS total_archivos,

    (SELECT COUNT(*) FROM carpetas
        WHERE modulo_origen='banca_primer_piso'
        AND eliminada=0) AS total_carpetas,

    (
        SELECT COUNT(DISTINCT c.id)
        FROM comparticiones c
        INNER JOIN carpetas ca
            ON ca.id=c.recurso_carpeta_id
        WHERE ca.modulo_origen='banca_primer_piso'
        AND c.activo=1
    ) total_compartidos,

    (
        SELECT ISNULL(SUM(tamano),0)/1073741824.0
        FROM archivos
        WHERE modulo_origen='banca_primer_piso'
        AND eliminada=0
    ) almacenamiento_gb;

GO
/****** Object:  View [dbo].[v_estadisticas_banca_segundo_piso]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE OR ALTER VIEW [dbo].[v_estadisticas_banca_segundo_piso]
AS
SELECT
    (SELECT COUNT(*) FROM archivos
        WHERE modulo_origen='banca_segundo_piso'
        AND eliminada=0) total_archivos,

    (SELECT COUNT(*) FROM carpetas
        WHERE modulo_origen='banca_segundo_piso'
        AND eliminada=0) total_carpetas,

    (
        SELECT COUNT(DISTINCT c.id)
        FROM comparticiones c
        INNER JOIN carpetas ca
            ON ca.id=c.recurso_carpeta_id
        WHERE ca.modulo_origen='banca_segundo_piso'
        AND c.activo=1
    ) total_compartidos,

    (
        SELECT ISNULL(SUM(tamano),0)/1073741824.0
        FROM archivos
        WHERE modulo_origen='banca_segundo_piso'
        AND eliminada=0
    ) almacenamiento_gb;

GO
/****** Object:  View [dbo].[v_estadisticas_tramites_notariales]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE OR ALTER VIEW [dbo].[v_estadisticas_tramites_notariales]
AS
SELECT
    (SELECT COUNT(*) FROM archivos
        WHERE modulo_origen='tramites_notariales'
        AND eliminada=0) total_archivos,

    (SELECT COUNT(*) FROM carpetas
        WHERE modulo_origen='tramites_notariales'
        AND eliminada=0) total_carpetas,

    (
        SELECT COUNT(DISTINCT c.id)
        FROM comparticiones c
        INNER JOIN carpetas ca
            ON ca.id=c.recurso_carpeta_id
        WHERE ca.modulo_origen='tramites_notariales'
        AND c.activo=1
    ) total_compartidos,

    (
        SELECT ISNULL(SUM(tamano),0)/1073741824.0
        FROM archivos
        WHERE modulo_origen='tramites_notariales'
        AND eliminada=0
    ) almacenamiento_gb;

GO
/****** Object:  View [dbo].[v_estadisticas_mis_archivos]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE OR ALTER VIEW [dbo].[v_estadisticas_mis_archivos]
AS
SELECT

    a.usuario_propietario_id,

    COUNT(*) total_archivos,

    (
        SELECT COUNT(*)
        FROM carpetas c
        WHERE c.usuario_propietario_id=a.usuario_propietario_id
        AND c.modulo_origen='mis_archivos'
        AND c.eliminada=0
    ) total_carpetas,

    (
        SELECT COUNT(DISTINCT co.id)
        FROM comparticiones co
        WHERE co.usuario_origen_id=a.usuario_propietario_id
        AND co.activo=1
    ) total_compartidos,

    ISNULL(SUM(a.tamano),0)/1073741824.0 almacenamiento_gb

FROM archivos a
WHERE a.modulo_origen='mis_archivos'
AND a.eliminada=0
GROUP BY a.usuario_propietario_id;

GO
/****** Object:  Table [dbo].[documentos_tramites]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.documentos_tramites', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[documentos_tramites](
	[id_documentotramites] [int] IDENTITY(1,1) NOT NULL,
	[carpeta_id] [int] NOT NULL,
	[documento_requerido_id] [int] NOT NULL,
	[status] [varchar](20) NOT NULL,
	[valor_texto] [varchar](500) NULL,
	[nombre_archivo_original] [varchar](255) NULL,
	[tamano_archivo] [bigint] NOT NULL,
	[tipo_mime] [varchar](100) NULL,
	[contenedor_azure] [varchar](200) NOT NULL,
	[ruta_blob_azure] [varchar](1000) NULL,
	[ruta_azure] [varchar](1000) NULL,
	[eliminada] [bit] NOT NULL,
	[fecha_subida] [datetime] NULL,
	[subido_por_usuario_id] [int] NULL,
	[fecha_creacion] [datetime] NOT NULL,
	[fecha_modificacion] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id_documentotramites] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  View [dbo].[v_progreso_carpeta]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE OR ALTER VIEW [dbo].[v_progreso_carpeta]
AS
SELECT

    dt.carpeta_id,

    c.nombre nombre_carpeta,

    c.tipo_persona,

    COUNT(*) total_documentos,

    SUM(CASE WHEN dt.status='present' THEN 1 ELSE 0 END) documentos_completos,

    SUM(CASE WHEN dt.status='missing' THEN 1 ELSE 0 END) documentos_pendientes,

    CAST(
        SUM(CASE WHEN dt.status='present' THEN 1.0 ELSE 0 END)
        *100
        /COUNT(*)
        AS DECIMAL(5,2)
    ) porcentaje_progreso

FROM documentos_tramites dt
INNER JOIN carpetas c
ON c.id=dt.carpeta_id

WHERE dt.eliminada=0

GROUP BY
dt.carpeta_id,
c.nombre,
c.tipo_persona;

GO
/****** Object:  Table [dbo].[usuarios]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.usuarios', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[usuarios](
	[id_usuario] [int] IDENTITY(1,1) NOT NULL,
	[nombre_completo] [varchar](200) NOT NULL,
	[correo_electronico] [varchar](200) NOT NULL,
	[nombre_usuario] [varchar](100) NOT NULL,
	[contrasena_hash] [varchar](255) NOT NULL,
	[rol_id] [int] NOT NULL,
	[nivel_acceso_id] [int] NOT NULL,
	[telefono] [varchar](20) NULL,
	[avatar] [varchar](max) NULL,
	[activo] [bit] NOT NULL,
	[bloqueado] [bit] NOT NULL,
	[bloqueado_manual] [bit] NOT NULL CONSTRAINT [DF_usuarios_bloqueado_manual] DEFAULT ((0)),
	[clave_cifrada] [nvarchar](400) NULL,
	[totp_secret] [nvarchar](64) NULL,
	[totp_habilitado] [bit] NOT NULL CONSTRAINT [DF_usuarios_totp_habilitado] DEFAULT ((0)),
	[totp_verificado_en] [datetime] NULL,
[totp_obligatorio] [bit] NOT NULL CONSTRAINT [DF_usuarios_totp_obligatorio] DEFAULT ((0)),
	[ultimo_acceso] [datetime] NULL,
	[fecha_ultimo_cambio_password] [datetime] NULL,
	[fecha_creacion] [datetime] NOT NULL,
	[fecha_modificacion] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id_usuario] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
UNIQUE NONCLUSTERED 
(
	[correo_electronico] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
UNIQUE NONCLUSTERED 
(
	[nombre_usuario] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  View [dbo].[v_comparticiones_global]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE OR ALTER VIEW [dbo].[v_comparticiones_global]
AS

SELECT

co.id,

co.tipo_recurso,

CASE
WHEN co.tipo_recurso='carpeta'
THEN ca.nombre

WHEN co.tipo_recurso='archivo'
THEN ar.nombre
END nombre_recurso,

co.modulo_origen,

uo.nombre_completo compartido_por,

uo.avatar avatar_origen,

ud.nombre_completo compartido_con,

ud.correo_electronico email_destino,

co.can_ver,

co.can_leer,

co.can_escribir,

co.can_modificar,

co.can_eliminar,

co.can_imprimir,

co.fecha_comparticion,

FORMAT(co.fecha_comparticion,'dd/MM/yyyy') fecha_formateada,

FORMAT(co.fecha_comparticion,'hh:mm tt') hora_formateada

FROM comparticiones co

LEFT JOIN carpetas ca
ON ca.id=co.recurso_carpeta_id

LEFT JOIN archivos ar
ON ar.id=co.recurso_archivo_id

INNER JOIN usuarios uo
ON uo.id_usuario=co.usuario_origen_id

INNER JOIN usuarios ud
ON ud.id_usuario=co.usuario_destino_id

WHERE co.activo=1;

GO
/****** Object:  Table [dbo].[actividad_log]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.actividad_log', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[actividad_log](
	[id_log] [int] IDENTITY(1,1) NOT NULL,
	[usuario_id] [int] NOT NULL,
	[usuario_compartido_con_id] [int] NULL,
	[accion] [varchar](20) NOT NULL,
	[tipo_recurso] [varchar](20) NOT NULL,
	[recurso_id] [int] NULL,
	[recurso_nombre] [varchar](255) NULL,
	[modulo] [varchar](30) NOT NULL,
	[detalles] [varchar](max) NULL,
	[ip_address] [varchar](45) NULL,
	[fecha_creacion] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id_log] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[archivos_descargas]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.archivos_descargas', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[archivos_descargas](
	[id] [int] IDENTITY(1,1) NOT NULL,
	[archivo_id] [int] NOT NULL,
	[usuario_id] [int] NOT NULL,
	[ip_address] [varchar](45) NULL,
	[fecha_descarga] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[auditoria_configuraciones]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.auditoria_configuraciones', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[auditoria_configuraciones](
	[id_auditoria_configuraciones] [int] IDENTITY(1,1) NOT NULL,
	[usuario_id] [int] NOT NULL,
	[configuracion_clave] [varchar](100) NOT NULL,
	[valor_anterior] [varchar](500) NULL,
	[valor_nuevo] [varchar](500) NULL,
	[accion] [varchar](100) NULL,
	[fecha_cambio] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id_auditoria_configuraciones] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[bancos_catalogo]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.bancos_catalogo', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[bancos_catalogo](
	[id] [int] IDENTITY(1,1) NOT NULL,
	[nombre_banco] [varchar](200) NOT NULL,
	[codigo_banco] [varchar](10) NOT NULL,
	[descripcion] [varchar](max) NULL,
	[direccion] [varchar](500) NULL,
	[telefono] [varchar](20) NULL,
	[email] [varchar](200) NULL,
	[sitio_web] [varchar](300) NULL,
	[rfc] [varchar](13) NULL,
	[representante_legal] [varchar](200) NULL,
	[icono_url] [varchar](500) NULL,
	[activo] [bit] NOT NULL,
	[fecha_creacion] [datetime] NOT NULL,
	[fecha_modificacion] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
UNIQUE NONCLUSTERED 
(
	[codigo_banco] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[bancos_primer_piso]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.bancos_primer_piso', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[bancos_primer_piso](
	[id] [int] IDENTITY(1,1) NOT NULL,
	[nombre_banco] [varchar](200) NOT NULL,
	[codigo_banco] [varchar](10) NOT NULL,
	[descripcion] [varchar](max) NULL,
	[direccion] [varchar](500) NULL,
	[telefono] [varchar](20) NULL,
	[email] [varchar](200) NULL,
	[sitio_web] [varchar](300) NULL,
	[rfc] [varchar](13) NULL,
	[representante_legal] [varchar](200) NULL,
	[icono_url] [varchar](500) NULL,
	[activo] [bit] NOT NULL,
	[fecha_creacion] [datetime] NOT NULL,
	[fecha_modificacion] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
UNIQUE NONCLUSTERED 
(
	[codigo_banco] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[configuraciones_sistema]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.configuraciones_sistema', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[configuraciones_sistema](
	[id_configuraciones_sistema] [int] IDENTITY(1,1) NOT NULL,
	[clave] [varchar](100) NOT NULL,
	[valor] [varchar](500) NULL,
	[tipo] [varchar](20) NOT NULL,
	[descripcion] [varchar](255) NULL,
	[fecha_modificacion] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id_configuraciones_sistema] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [UQ_configuraciones_clave] UNIQUE NONCLUSTERED 
(
	[clave] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[cuentas_bancarias]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.cuentas_bancarias', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[cuentas_bancarias](
	[id_cuentas_bancarias] [int] IDENTITY(1,1) NOT NULL,
	[banco_id] [int] NOT NULL,
	[numero_cuenta] [varchar](50) NOT NULL,
	[clabe] [varchar](18) NULL,
	[sucursal] [varchar](100) NULL,
	[cliente] [varchar](200) NOT NULL,
	[telefono] [varchar](20) NULL,
	[correo] [varchar](200) NULL,
	[direccion] [varchar](500) NULL,
	[accionistas] [varchar](max) NULL,
	[firmante] [varchar](200) NULL,
	[estado] [varchar](20) NOT NULL,
	[fecha_creacion] [datetime] NOT NULL,
	[fecha_modificacion] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id_cuentas_bancarias] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[cuentas_fintech]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.cuentas_fintech', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[cuentas_fintech](
	[id_cuentas_fintech] [int] IDENTITY(1,1) NOT NULL,
	[plataforma_id] [int] NOT NULL,
	[numero_cuenta] [varchar](50) NOT NULL,
	[clabe] [varchar](18) NULL,
	[sucursal] [varchar](100) NULL,
	[cliente] [varchar](200) NOT NULL,
	[telefono] [varchar](20) NULL,
	[correo] [varchar](200) NULL,
	[domicilio] [varchar](500) NULL,
	[firmante] [varchar](200) NULL,
	[estado] [varchar](20) NOT NULL,
	[fecha_creacion] [datetime] NOT NULL,
	[fecha_modificacion] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id_cuentas_fintech] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[documentos_requeridos_catalogo]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.documentos_requeridos_catalogo', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[documentos_requeridos_catalogo](
	[id_documentosrequeridos] [int] IDENTITY(1,1) NOT NULL,
	[nombre] [varchar](200) NOT NULL,
	[tipo_persona] [varchar](10) NOT NULL,
	[tipo_campo] [varchar](20) NOT NULL,
	[placeholder] [varchar](200) NULL,
	[orden] [int] NOT NULL,
	[activo] [bit] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id_documentosrequeridos] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[dominios]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.dominios', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[dominios](
	[id_dominios] [int] IDENTITY(1,1) NOT NULL,
	[nombre_dominio] [varchar](200) NOT NULL,
	[descripcion] [varchar](max) NULL,
	[activo] [bit] NOT NULL,
	[categoria] [varchar](100) NULL,
	[giro_comercial_id] [int] NULL,
	[trafico] [varchar](10) NOT NULL,
	[registrador] [varchar](200) NULL,
	[hosting] [varchar](200) NULL,
	[servidor_dns] [varchar](500) NULL,
	[ip_address] [varchar](45) NULL,
	[ssl_habilitado] [bit] NOT NULL,
	[certificado_ssl] [varchar](200) NULL,
	[administrador] [varchar](200) NULL,
	[email] [varchar](200) NULL,
	[telefono] [varchar](20) NULL,
	[fecha_vencimiento] [date] NULL,
	[fecha_renovacion] [date] NULL,
	[requiere_renovacion] [bit] NOT NULL,
	[proxima_renovacion] [date] NULL,
	[fecha_creacion] [datetime] NOT NULL,
	[fecha_modificacion] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id_dominios] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [UQ_dominios_nombre] UNIQUE NONCLUSTERED 
(
	[nombre_dominio] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[estado_sistema]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.estado_sistema', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[estado_sistema](
	[id_estado_sistema] [int] IDENTITY(1,1) NOT NULL,
	[nombre_servicio] [varchar](100) NOT NULL,
	[estado] [varchar](20) NOT NULL,
	[descripcion] [varchar](255) NULL,
	[fecha_verificacion] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id_estado_sistema] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[giros_comerciales]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.giros_comerciales', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[giros_comerciales](
	[id] [int] IDENTITY(1,1) NOT NULL,
	[nombre_giro] [varchar](200) NOT NULL,
	[codigo] [varchar](10) NOT NULL,
	[descripcion] [varchar](max) NULL,
	[activo] [bit] NOT NULL,
	[fecha_creacion] [datetime] NOT NULL,
	[fecha_modificacion] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
UNIQUE NONCLUSTERED 
(
	[codigo] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[giros_dominios]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.giros_dominios', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[giros_dominios](
	[id_giros_dominios] [int] IDENTITY(1,1) NOT NULL,
	[giro_comercial_id] [int] NOT NULL,
	[dominio_id] [int] NOT NULL,
	[fecha_asignacion] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id_giros_dominios] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [UQ_giros_dominios] UNIQUE NONCLUSTERED 
(
	[giro_comercial_id] ASC,
	[dominio_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[historial_archivos]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.historial_archivos', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[historial_archivos](
	[id] [int] IDENTITY(1,1) NOT NULL,
	[archivo_id] [int] NOT NULL,
	[usuario_id] [int] NOT NULL,
	[accion] [varchar](20) NOT NULL,
	[nombre_anterior] [varchar](255) NULL,
	[nombre_nuevo] [varchar](255) NULL,
	[carpeta_anterior_id] [int] NULL,
	[carpeta_nueva_id] [int] NULL,
	[ruta_azure_anterior] [varchar](1000) NULL,
	[ruta_azure_nueva] [varchar](1000) NULL,
	[tamano_anterior] [bigint] NULL,
	[tamano_nuevo] [bigint] NULL,
	[detalles] [varchar](max) NULL,
	[fecha_accion] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[historial_cambios_password]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.historial_cambios_password', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[historial_cambios_password](
	[id] [int] IDENTITY(1,1) NOT NULL,
	[usuario_id] [int] NOT NULL,
	[password_hash_anterior] [varchar](255) NOT NULL,
	[password_hash_nueva] [varchar](255) NOT NULL,
	[ip_address] [varchar](45) NULL,
	[fecha_cambio] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[intentos_login]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.intentos_login', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[intentos_login](
	[id] [int] IDENTITY(1,1) NOT NULL,
	[usuario_id] [int] NULL,
	[nombre_usuario_intento] [varchar](100) NOT NULL,
	[ip_address] [varchar](45) NULL,
	[user_agent] [varchar](max) NULL,
	[exitoso] [bit] NOT NULL,
	[motivo] [varchar](200) NULL,
	[fecha_intento] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[niveles_acceso]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.niveles_acceso', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[niveles_acceso](
	[id_nivel] [int] IDENTITY(1,1) NOT NULL,
	[nombre] [varchar](50) NOT NULL,
	[numero_nivel] [int] NOT NULL,
	[descripcion] [varchar](255) NULL,
	[activo] [bit] NULL,
	[fecha_creacion] [datetime] NULL,
	[fecha_modificacion] [datetime] NULL,
PRIMARY KEY CLUSTERED 
(
	[id_nivel] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
UNIQUE NONCLUSTERED 
(
	[numero_nivel] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[notificaciones]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.notificaciones', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[notificaciones](
	[id_notificaciones] [int] IDENTITY(1,1) NOT NULL,
	[tipo] [varchar](20) NOT NULL,
	[canal] [varchar](50) NULL,
	[usuario_remitente_id] [int] NOT NULL,
	[destinatario_tipo] [varchar](30) NOT NULL,
	[destinatario_usuario_id] [int] NULL,
	[destinatario_email] [varchar](200) NULL,
	[destinatario_telefono] [varchar](20) NULL,
	[titulo] [varchar](500) NULL,
	[mensaje] [varchar](max) NOT NULL,
	[estado] [varchar](20) NOT NULL,
	[fecha_envio] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id_notificaciones] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[notificaciones_usuario]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.notificaciones_usuario', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[notificaciones_usuario](
	[id_notificaciones_usuario] [int] IDENTITY(1,1) NOT NULL,
	[notificacion_id] [int] NOT NULL,
	[usuario_id] [int] NOT NULL,
	[leida] [bit] NOT NULL,
	[fecha_lectura] [datetime] NULL,
	[fecha_creacion] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id_notificaciones_usuario] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [UQ_notificacion_usuario] UNIQUE NONCLUSTERED 
(
	[notificacion_id] ASC,
	[usuario_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[permisos_modulos]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.permisos_modulos', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[permisos_modulos](
	[id] [int] IDENTITY(1,1) NOT NULL,
	[nombre] [varchar](100) NOT NULL,
	[clave] [varchar](50) NOT NULL,
	[descripcion] [varchar](255) NULL,
	[orden] [int] NOT NULL,
	[activo] [bit] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
UNIQUE NONCLUSTERED 
(
	[clave] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[permisos_usuario_catalogo]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.permisos_usuario_catalogo', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[permisos_usuario_catalogo](
	[id] [int] IDENTITY(1,1) NOT NULL,
	[nombre] [varchar](100) NOT NULL,
	[clave] [varchar](50) NOT NULL,
	[categoria] [varchar](20) NOT NULL,
	[descripcion] [varchar](255) NULL,
	[activo] [bit] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
UNIQUE NONCLUSTERED 
(
	[clave] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[plataformas_fintech]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.plataformas_fintech', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[plataformas_fintech](
	[id] [int] IDENTITY(1,1) NOT NULL,
	[nombre_plataforma] [varchar](200) NOT NULL,
	[codigo] [varchar](10) NOT NULL,
	[descripcion] [varchar](max) NULL,
	[direccion] [varchar](500) NULL,
	[telefono] [varchar](20) NULL,
	[email] [varchar](200) NULL,
	[sitio_web] [varchar](300) NULL,
	[rfc] [varchar](13) NULL,
	[representante_legal] [varchar](200) NULL,
	[icono_url] [varchar](500) NULL,
	[activo] [bit] NOT NULL,
	[disponibilidad] [decimal](5, 2) NOT NULL,
	[fecha_creacion] [datetime] NOT NULL,
	[fecha_modificacion] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
UNIQUE NONCLUSTERED 
(
	[codigo] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[preferencias_usuario]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.preferencias_usuario', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[preferencias_usuario](
	[id] [int] IDENTITY(1,1) NOT NULL,
	[usuario_id] [int] NOT NULL,
	[idioma] [varchar](10) NOT NULL,
	[notificaciones_email] [bit] NOT NULL,
	[notificaciones_app] [bit] NOT NULL,
	[notificaciones_whatsapp] [bit] NOT NULL,
	[notificaciones_push] [bit] NOT NULL,
	[notificaciones_sistema] [bit] NOT NULL,
	[fecha_creacion] [datetime] NOT NULL,
	[fecha_modificacion] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [UQ_preferencias_usuario] UNIQUE NONCLUSTERED 
(
	[usuario_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[recursos_sistema]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.recursos_sistema', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[recursos_sistema](
	[id_recursos_sistema] [int] IDENTITY(1,1) NOT NULL,
	[porcentaje_cpu] [decimal](5, 2) NULL,
	[porcentaje_memoria] [decimal](5, 2) NULL,
	[porcentaje_almacenamiento] [decimal](5, 2) NULL,
	[almacenamiento_total_gb] [decimal](10, 2) NULL,
	[almacenamiento_usado_gb] [decimal](10, 2) NULL,
	[almacenamiento_disponible_gb] [decimal](10, 2) NULL,
	[fecha_registro] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id_recursos_sistema] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[respaldos]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.respaldos', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[respaldos](
	[id_respaldos] [int] IDENTITY(1,1) NOT NULL,
	[nombre_respaldo] [varchar](255) NOT NULL,
	[tipo] [varchar](20) NOT NULL,
	[tamano] [bigint] NULL,
	[tamano_legible] [varchar](20) NULL,
	[estado] [varchar](20) NOT NULL,
	[ruta_almacenamiento] [varchar](1000) NULL,
	[fecha_ultimo_respaldo] [datetime] NULL,
	[fecha_proximo_respaldo] [datetime] NULL,
	[fecha_creacion] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id_respaldos] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[roles]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.roles', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[roles](
	[id] [int] IDENTITY(1,1) NOT NULL,
	[nombre] [varchar](100) NOT NULL,
	[nivel_acceso_id] [int] NOT NULL,
	[descripcion] [varchar](max) NULL,
	[activo] [bit] NOT NULL,
	[fecha_creacion] [datetime] NOT NULL,
	[fecha_modificacion] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[roles_permisos_modulos]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.roles_permisos_modulos', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[roles_permisos_modulos](
	[id] [int] IDENTITY(1,1) NOT NULL,
	[rol_id] [int] NOT NULL,
	[permiso_modulo_id] [int] NOT NULL,
	[fecha_asignacion] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [UQ_roles_permisos_modulos] UNIQUE NONCLUSTERED 
(
	[rol_id] ASC,
	[permiso_modulo_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[sesiones_activas]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.sesiones_activas', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[sesiones_activas](
	[id] [int] IDENTITY(1,1) NOT NULL,
	[usuario_id] [int] NOT NULL,
	[token_id] [int] NOT NULL,
	[ip_address] [varchar](45) NULL,
	[user_agent] [varchar](max) NULL,
	[fecha_inicio] [datetime] NOT NULL,
	[fecha_expiracion] [datetime] NULL,
	[activa] [bit] NOT NULL,
	[ultima_actividad] [datetime] NULL,
	[fecha_cierre] [datetime] NULL,
	[motivo_cierre] [varchar](50) NULL,
	[ubicacion] [varchar](150) NULL,
	[dispositivo] [varchar](50) NULL,
	[navegador] [varchar](80) NULL,
	[sistema_operativo] [varchar](80) NULL,
PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO

-- Columnas del monitoreo de sesiones (08/12/2026): se agregan también cuando la
-- tabla ya existía antes de esta versión.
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
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_sesiones_activas_monitoreo' AND object_id = OBJECT_ID('dbo.sesiones_activas'))
    CREATE INDEX [IX_sesiones_activas_monitoreo] ON [dbo].[sesiones_activas] ([activa], [fecha_inicio] DESC);
GO
/****** Object:  Table [dbo].[suscripciones_push]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.suscripciones_push', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[suscripciones_push](
	[id_suscripciones_push] [int] IDENTITY(1,1) NOT NULL,
	[usuario_id] [int] NOT NULL,
	[endpoint] [varchar](1000) NOT NULL,
	[p256dh_key] [varchar](500) NULL,
	[auth_key] [varchar](500) NULL,
	[navegador] [varchar](100) NULL,
	[activo] [bit] NOT NULL,
	[fecha_suscripcion] [datetime] NOT NULL,
	[ultima_notificacion] [datetime] NULL,
	[ultimo_error] [varchar](500) NULL,
	[fecha_expiracion] [datetime] NULL,
PRIMARY KEY CLUSTERED 
(
	[id_suscripciones_push] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tokens]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.tokens', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[tokens](
	[id] [int] IDENTITY(1,1) NOT NULL,
	[usuario_id] [int] NOT NULL,
	[jwt_token] [varchar](max) NOT NULL,
	[refresh_token] [varchar](500) NOT NULL,
	[fecha_emision] [datetime] NOT NULL,
	[fecha_expiracion] [datetime] NOT NULL,
	[activo] [bit] NOT NULL,
	[ip_address] [varchar](45) NULL,
	[user_agent] [varchar](max) NULL,
PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[usuarios_permisos]    Script Date: 03/12/2026 04:14:06 p. m. ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF OBJECT_ID('dbo.usuarios_permisos', 'U') IS NULL
BEGIN
CREATE TABLE [dbo].[usuarios_permisos](
	[id] [int] IDENTITY(1,1) NOT NULL,
	[usuario_id] [int] NOT NULL,
	[permiso_usuario_id] [int] NOT NULL,
	[fecha_asignacion] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
 CONSTRAINT [UQ_usuarios_permisos] UNIQUE NONCLUSTERED 
(
	[usuario_id] ASC,
	[permiso_usuario_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.actividad_log') AND c.name = 'fecha_creacion')
BEGIN
ALTER TABLE [dbo].[actividad_log] ADD  CONSTRAINT [DF_actividad_log_fecha]  DEFAULT (getdate()) FOR [fecha_creacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.archivos') AND c.name = 'tipo_archivo')
BEGIN
ALTER TABLE [dbo].[archivos] ADD  CONSTRAINT [DF_archivos_tipo_archivo]  DEFAULT ('other') FOR [tipo_archivo]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.archivos') AND c.name = 'tamano')
BEGIN
ALTER TABLE [dbo].[archivos] ADD  CONSTRAINT [DF_archivos_tamano]  DEFAULT ((0)) FOR [tamano]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.archivos') AND c.name = 'status')
BEGIN
ALTER TABLE [dbo].[archivos] ADD  CONSTRAINT [DF_archivos_status]  DEFAULT ('missing') FOR [status]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.archivos') AND c.name = 'requerido')
BEGIN
ALTER TABLE [dbo].[archivos] ADD  CONSTRAINT [DF_archivos_requerido]  DEFAULT ((0)) FOR [requerido]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.archivos') AND c.name = 'modulo_origen')
BEGIN
ALTER TABLE [dbo].[archivos] ADD  CONSTRAINT [DF_archivos_modulo]  DEFAULT ('mis_archivos') FOR [modulo_origen]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.archivos') AND c.name = 'eliminada')
BEGIN
ALTER TABLE [dbo].[archivos] ADD  CONSTRAINT [DF_archivos_eliminada]  DEFAULT ((0)) FOR [eliminada]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.archivos') AND c.name = 'fecha_creacion')
BEGIN
ALTER TABLE [dbo].[archivos] ADD  CONSTRAINT [DF_archivos_fecha_creacion]  DEFAULT (getdate()) FOR [fecha_creacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.archivos') AND c.name = 'fecha_modificacion')
BEGIN
ALTER TABLE [dbo].[archivos] ADD  CONSTRAINT [DF_archivos_fecha_modificacion]  DEFAULT (getdate()) FOR [fecha_modificacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.archivos_descargas') AND c.name = 'fecha_descarga')
BEGIN
ALTER TABLE [dbo].[archivos_descargas] ADD  CONSTRAINT [DF_archivos_descargas_fecha]  DEFAULT (getdate()) FOR [fecha_descarga]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.auditoria_configuraciones') AND c.name = 'fecha_cambio')
BEGIN
ALTER TABLE [dbo].[auditoria_configuraciones] ADD  CONSTRAINT [DF_auditoria_configuracion]  DEFAULT (getdate()) FOR [fecha_cambio]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.bancos_catalogo') AND c.name = 'activo')
BEGIN
ALTER TABLE [dbo].[bancos_catalogo] ADD  CONSTRAINT [DF_bancos_activo]  DEFAULT ((1)) FOR [activo]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.bancos_catalogo') AND c.name = 'fecha_creacion')
BEGIN
ALTER TABLE [dbo].[bancos_catalogo] ADD  CONSTRAINT [DF_bancos_fecha_creacion]  DEFAULT (getdate()) FOR [fecha_creacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.bancos_catalogo') AND c.name = 'fecha_modificacion')
BEGIN
ALTER TABLE [dbo].[bancos_catalogo] ADD  CONSTRAINT [DF_bancos_fecha_modificacion]  DEFAULT (getdate()) FOR [fecha_modificacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.bancos_primer_piso') AND c.name = 'activo')
BEGIN
ALTER TABLE [dbo].[bancos_primer_piso] ADD  DEFAULT ((1)) FOR [activo]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.bancos_primer_piso') AND c.name = 'fecha_creacion')
BEGIN
ALTER TABLE [dbo].[bancos_primer_piso] ADD  DEFAULT (getdate()) FOR [fecha_creacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.bancos_primer_piso') AND c.name = 'fecha_modificacion')
BEGIN
ALTER TABLE [dbo].[bancos_primer_piso] ADD  DEFAULT (getdate()) FOR [fecha_modificacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.carpetas') AND c.name = 'tamano_total')
BEGIN
ALTER TABLE [dbo].[carpetas] ADD  DEFAULT ((0)) FOR [tamano_total]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.carpetas') AND c.name = 'eliminada')
BEGIN
ALTER TABLE [dbo].[carpetas] ADD  DEFAULT ((0)) FOR [eliminada]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.carpetas') AND c.name = 'activo')
BEGIN
ALTER TABLE [dbo].[carpetas] ADD  DEFAULT ((1)) FOR [activo]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.carpetas') AND c.name = 'fecha_creacion')
BEGIN
ALTER TABLE [dbo].[carpetas] ADD  DEFAULT (getdate()) FOR [fecha_creacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.carpetas') AND c.name = 'fecha_modificacion')
BEGIN
ALTER TABLE [dbo].[carpetas] ADD  DEFAULT (getdate()) FOR [fecha_modificacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.comparticiones') AND c.name = 'can_ver')
BEGIN
ALTER TABLE [dbo].[comparticiones] ADD  CONSTRAINT [DF_comparticiones_can_ver]  DEFAULT ((1)) FOR [can_ver]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.comparticiones') AND c.name = 'can_leer')
BEGIN
ALTER TABLE [dbo].[comparticiones] ADD  CONSTRAINT [DF_comparticiones_can_leer]  DEFAULT ((1)) FOR [can_leer]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.comparticiones') AND c.name = 'can_escribir')
BEGIN
ALTER TABLE [dbo].[comparticiones] ADD  CONSTRAINT [DF_comparticiones_can_escribir]  DEFAULT ((0)) FOR [can_escribir]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.comparticiones') AND c.name = 'can_modificar')
BEGIN
ALTER TABLE [dbo].[comparticiones] ADD  CONSTRAINT [DF_comparticiones_can_modificar]  DEFAULT ((0)) FOR [can_modificar]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.comparticiones') AND c.name = 'can_eliminar')
BEGIN
ALTER TABLE [dbo].[comparticiones] ADD  CONSTRAINT [DF_comparticiones_can_eliminar]  DEFAULT ((0)) FOR [can_eliminar]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.comparticiones') AND c.name = 'can_imprimir')
BEGIN
ALTER TABLE [dbo].[comparticiones] ADD  CONSTRAINT [DF_comparticiones_can_imprimir]  DEFAULT ((0)) FOR [can_imprimir]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.comparticiones') AND c.name = 'activo')
BEGIN
ALTER TABLE [dbo].[comparticiones] ADD  CONSTRAINT [DF_comparticiones_activo]  DEFAULT ((1)) FOR [activo]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.comparticiones') AND c.name = 'fecha_comparticion')
BEGIN
ALTER TABLE [dbo].[comparticiones] ADD  CONSTRAINT [DF_comparticiones_fecha]  DEFAULT (getdate()) FOR [fecha_comparticion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.comparticiones') AND c.name = 'fecha_modificacion')
BEGIN
ALTER TABLE [dbo].[comparticiones] ADD  CONSTRAINT [DF_comparticiones_fecha_mod]  DEFAULT (getdate()) FOR [fecha_modificacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.configuraciones_sistema') AND c.name = 'tipo')
BEGIN
ALTER TABLE [dbo].[configuraciones_sistema] ADD  CONSTRAINT [DF_configuraciones_tipo]  DEFAULT ('string') FOR [tipo]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.configuraciones_sistema') AND c.name = 'fecha_modificacion')
BEGIN
ALTER TABLE [dbo].[configuraciones_sistema] ADD  CONSTRAINT [DF_configuraciones_fecha]  DEFAULT (getdate()) FOR [fecha_modificacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.cuentas_bancarias') AND c.name = 'estado')
BEGIN
ALTER TABLE [dbo].[cuentas_bancarias] ADD  CONSTRAINT [DF_cuentas_bancarias_estado]  DEFAULT ('activa') FOR [estado]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.cuentas_bancarias') AND c.name = 'fecha_creacion')
BEGIN
ALTER TABLE [dbo].[cuentas_bancarias] ADD  CONSTRAINT [DF_cuentas_bancarias_fecha_creacion]  DEFAULT (getdate()) FOR [fecha_creacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.cuentas_bancarias') AND c.name = 'fecha_modificacion')
BEGIN
ALTER TABLE [dbo].[cuentas_bancarias] ADD  CONSTRAINT [DF_cuentas_bancarias_fecha_modificacion]  DEFAULT (getdate()) FOR [fecha_modificacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.cuentas_fintech') AND c.name = 'estado')
BEGIN
ALTER TABLE [dbo].[cuentas_fintech] ADD  CONSTRAINT [DF_cuentas_fintech_estado]  DEFAULT ('activa') FOR [estado]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.cuentas_fintech') AND c.name = 'fecha_creacion')
BEGIN
ALTER TABLE [dbo].[cuentas_fintech] ADD  CONSTRAINT [DF_cuentas_fintech_fecha_creacion]  DEFAULT (getdate()) FOR [fecha_creacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.cuentas_fintech') AND c.name = 'fecha_modificacion')
BEGIN
ALTER TABLE [dbo].[cuentas_fintech] ADD  CONSTRAINT [DF_cuentas_fintech_fecha_modificacion]  DEFAULT (getdate()) FOR [fecha_modificacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.documentos_requeridos_catalogo') AND c.name = 'tipo_campo')
BEGIN
ALTER TABLE [dbo].[documentos_requeridos_catalogo] ADD  CONSTRAINT [DF_documentos_tipo_campo]  DEFAULT ('archivo') FOR [tipo_campo]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.documentos_requeridos_catalogo') AND c.name = 'orden')
BEGIN
ALTER TABLE [dbo].[documentos_requeridos_catalogo] ADD  CONSTRAINT [DF_documentos_orden]  DEFAULT ((0)) FOR [orden]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.documentos_requeridos_catalogo') AND c.name = 'activo')
BEGIN
ALTER TABLE [dbo].[documentos_requeridos_catalogo] ADD  CONSTRAINT [DF_documentos_activo]  DEFAULT ((1)) FOR [activo]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.documentos_tramites') AND c.name = 'status')
BEGIN
ALTER TABLE [dbo].[documentos_tramites] ADD  CONSTRAINT [DF_documentos_tramites_status]  DEFAULT ('missing') FOR [status]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.documentos_tramites') AND c.name = 'tamano_archivo')
BEGIN
ALTER TABLE [dbo].[documentos_tramites] ADD  CONSTRAINT [DF_documentos_tramites_tamano]  DEFAULT ((0)) FOR [tamano_archivo]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.documentos_tramites') AND c.name = 'contenedor_azure')
BEGIN
ALTER TABLE [dbo].[documentos_tramites] ADD  CONSTRAINT [DF_documentos_tramites_contenedor]  DEFAULT ('findrive-documentos') FOR [contenedor_azure]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.documentos_tramites') AND c.name = 'eliminada')
BEGIN
ALTER TABLE [dbo].[documentos_tramites] ADD  CONSTRAINT [DF_documentos_tramites_eliminada]  DEFAULT ((0)) FOR [eliminada]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.documentos_tramites') AND c.name = 'fecha_creacion')
BEGIN
ALTER TABLE [dbo].[documentos_tramites] ADD  CONSTRAINT [DF_documentos_tramites_fecha_creacion]  DEFAULT (getdate()) FOR [fecha_creacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.documentos_tramites') AND c.name = 'fecha_modificacion')
BEGIN
ALTER TABLE [dbo].[documentos_tramites] ADD  CONSTRAINT [DF_documentos_tramites_fecha_modificacion]  DEFAULT (getdate()) FOR [fecha_modificacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.dominios') AND c.name = 'activo')
BEGIN
ALTER TABLE [dbo].[dominios] ADD  CONSTRAINT [DF_dominios_activo]  DEFAULT ((1)) FOR [activo]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.dominios') AND c.name = 'trafico')
BEGIN
ALTER TABLE [dbo].[dominios] ADD  CONSTRAINT [DF_dominios_trafico]  DEFAULT ('medio') FOR [trafico]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.dominios') AND c.name = 'ssl_habilitado')
BEGIN
ALTER TABLE [dbo].[dominios] ADD  CONSTRAINT [DF_dominios_ssl]  DEFAULT ((0)) FOR [ssl_habilitado]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.dominios') AND c.name = 'requiere_renovacion')
BEGIN
ALTER TABLE [dbo].[dominios] ADD  CONSTRAINT [DF_dominios_renovacion]  DEFAULT ((0)) FOR [requiere_renovacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.dominios') AND c.name = 'fecha_creacion')
BEGIN
ALTER TABLE [dbo].[dominios] ADD  CONSTRAINT [DF_dominios_fecha_creacion]  DEFAULT (getdate()) FOR [fecha_creacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.dominios') AND c.name = 'fecha_modificacion')
BEGIN
ALTER TABLE [dbo].[dominios] ADD  CONSTRAINT [DF_dominios_fecha_modificacion]  DEFAULT (getdate()) FOR [fecha_modificacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.estado_sistema') AND c.name = 'estado')
BEGIN
ALTER TABLE [dbo].[estado_sistema] ADD  CONSTRAINT [DF_estado_servicio]  DEFAULT ('operativo') FOR [estado]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.estado_sistema') AND c.name = 'fecha_verificacion')
BEGIN
ALTER TABLE [dbo].[estado_sistema] ADD  CONSTRAINT [DF_estado_fecha]  DEFAULT (getdate()) FOR [fecha_verificacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.giros_comerciales') AND c.name = 'activo')
BEGIN
ALTER TABLE [dbo].[giros_comerciales] ADD  CONSTRAINT [DF_giros_activo]  DEFAULT ((1)) FOR [activo]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.giros_comerciales') AND c.name = 'fecha_creacion')
BEGIN
ALTER TABLE [dbo].[giros_comerciales] ADD  CONSTRAINT [DF_giros_fecha_creacion]  DEFAULT (getdate()) FOR [fecha_creacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.giros_comerciales') AND c.name = 'fecha_modificacion')
BEGIN
ALTER TABLE [dbo].[giros_comerciales] ADD  CONSTRAINT [DF_giros_fecha_modificacion]  DEFAULT (getdate()) FOR [fecha_modificacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.giros_dominios') AND c.name = 'fecha_asignacion')
BEGIN
ALTER TABLE [dbo].[giros_dominios] ADD  CONSTRAINT [DF_giros_dominios_fecha_asignacion]  DEFAULT (getdate()) FOR [fecha_asignacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.historial_archivos') AND c.name = 'fecha_accion')
BEGIN
ALTER TABLE [dbo].[historial_archivos] ADD  CONSTRAINT [DF_historial_archivos_fecha]  DEFAULT (getdate()) FOR [fecha_accion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.historial_cambios_password') AND c.name = 'fecha_cambio')
BEGIN
ALTER TABLE [dbo].[historial_cambios_password] ADD  DEFAULT (getdate()) FOR [fecha_cambio]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.intentos_login') AND c.name = 'exitoso')
BEGIN
ALTER TABLE [dbo].[intentos_login] ADD  DEFAULT ((0)) FOR [exitoso]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.intentos_login') AND c.name = 'fecha_intento')
BEGIN
ALTER TABLE [dbo].[intentos_login] ADD  DEFAULT (getdate()) FOR [fecha_intento]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.niveles_acceso') AND c.name = 'activo')
BEGIN
ALTER TABLE [dbo].[niveles_acceso] ADD  DEFAULT ((1)) FOR [activo]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.niveles_acceso') AND c.name = 'fecha_creacion')
BEGIN
ALTER TABLE [dbo].[niveles_acceso] ADD  DEFAULT (getdate()) FOR [fecha_creacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.niveles_acceso') AND c.name = 'fecha_modificacion')
BEGIN
ALTER TABLE [dbo].[niveles_acceso] ADD  DEFAULT (getdate()) FOR [fecha_modificacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.notificaciones') AND c.name = 'estado')
BEGIN
ALTER TABLE [dbo].[notificaciones] ADD  CONSTRAINT [DF_notificaciones_estado]  DEFAULT ('pendiente') FOR [estado]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.notificaciones') AND c.name = 'fecha_envio')
BEGIN
ALTER TABLE [dbo].[notificaciones] ADD  CONSTRAINT [DF_notificaciones_fecha_envio]  DEFAULT (getdate()) FOR [fecha_envio]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.notificaciones_usuario') AND c.name = 'leida')
BEGIN
ALTER TABLE [dbo].[notificaciones_usuario] ADD  CONSTRAINT [DF_notificaciones_usuario_leida]  DEFAULT ((0)) FOR [leida]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.notificaciones_usuario') AND c.name = 'fecha_creacion')
BEGIN
ALTER TABLE [dbo].[notificaciones_usuario] ADD  CONSTRAINT [DF_notificaciones_usuario_fecha_creacion]  DEFAULT (getdate()) FOR [fecha_creacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.permisos_modulos') AND c.name = 'orden')
BEGIN
ALTER TABLE [dbo].[permisos_modulos] ADD  DEFAULT ((0)) FOR [orden]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.permisos_modulos') AND c.name = 'activo')
BEGIN
ALTER TABLE [dbo].[permisos_modulos] ADD  DEFAULT ((1)) FOR [activo]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.permisos_usuario_catalogo') AND c.name = 'activo')
BEGIN
ALTER TABLE [dbo].[permisos_usuario_catalogo] ADD  DEFAULT ((1)) FOR [activo]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.plataformas_fintech') AND c.name = 'activo')
BEGIN
ALTER TABLE [dbo].[plataformas_fintech] ADD  CONSTRAINT [DF_plataformas_fintech_activo]  DEFAULT ((1)) FOR [activo]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.plataformas_fintech') AND c.name = 'disponibilidad')
BEGIN
ALTER TABLE [dbo].[plataformas_fintech] ADD  CONSTRAINT [DF_plataformas_fintech_disponibilidad]  DEFAULT ((99.90)) FOR [disponibilidad]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.plataformas_fintech') AND c.name = 'fecha_creacion')
BEGIN
ALTER TABLE [dbo].[plataformas_fintech] ADD  CONSTRAINT [DF_plataformas_fintech_fecha_creacion]  DEFAULT (getdate()) FOR [fecha_creacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.plataformas_fintech') AND c.name = 'fecha_modificacion')
BEGIN
ALTER TABLE [dbo].[plataformas_fintech] ADD  CONSTRAINT [DF_plataformas_fintech_fecha_modificacion]  DEFAULT (getdate()) FOR [fecha_modificacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.preferencias_usuario') AND c.name = 'idioma')
BEGIN
ALTER TABLE [dbo].[preferencias_usuario] ADD  DEFAULT ('es') FOR [idioma]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.preferencias_usuario') AND c.name = 'notificaciones_email')
BEGIN
ALTER TABLE [dbo].[preferencias_usuario] ADD  DEFAULT ((1)) FOR [notificaciones_email]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.preferencias_usuario') AND c.name = 'notificaciones_app')
BEGIN
ALTER TABLE [dbo].[preferencias_usuario] ADD  DEFAULT ((1)) FOR [notificaciones_app]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.preferencias_usuario') AND c.name = 'notificaciones_whatsapp')
BEGIN
ALTER TABLE [dbo].[preferencias_usuario] ADD  DEFAULT ((1)) FOR [notificaciones_whatsapp]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.preferencias_usuario') AND c.name = 'notificaciones_push')
BEGIN
ALTER TABLE [dbo].[preferencias_usuario] ADD  DEFAULT ((1)) FOR [notificaciones_push]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.preferencias_usuario') AND c.name = 'notificaciones_sistema')
BEGIN
ALTER TABLE [dbo].[preferencias_usuario] ADD  DEFAULT ((1)) FOR [notificaciones_sistema]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.preferencias_usuario') AND c.name = 'fecha_creacion')
BEGIN
ALTER TABLE [dbo].[preferencias_usuario] ADD  DEFAULT (getdate()) FOR [fecha_creacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.preferencias_usuario') AND c.name = 'fecha_modificacion')
BEGIN
ALTER TABLE [dbo].[preferencias_usuario] ADD  DEFAULT (getdate()) FOR [fecha_modificacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.recursos_sistema') AND c.name = 'porcentaje_cpu')
BEGIN
ALTER TABLE [dbo].[recursos_sistema] ADD  CONSTRAINT [DF_cpu]  DEFAULT ((0)) FOR [porcentaje_cpu]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.recursos_sistema') AND c.name = 'porcentaje_memoria')
BEGIN
ALTER TABLE [dbo].[recursos_sistema] ADD  CONSTRAINT [DF_memoria]  DEFAULT ((0)) FOR [porcentaje_memoria]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.recursos_sistema') AND c.name = 'porcentaje_almacenamiento')
BEGIN
ALTER TABLE [dbo].[recursos_sistema] ADD  CONSTRAINT [DF_almacenamiento]  DEFAULT ((0)) FOR [porcentaje_almacenamiento]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.recursos_sistema') AND c.name = 'almacenamiento_total_gb')
BEGIN
ALTER TABLE [dbo].[recursos_sistema] ADD  CONSTRAINT [DF_total]  DEFAULT ((0)) FOR [almacenamiento_total_gb]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.recursos_sistema') AND c.name = 'almacenamiento_usado_gb')
BEGIN
ALTER TABLE [dbo].[recursos_sistema] ADD  CONSTRAINT [DF_usado]  DEFAULT ((0)) FOR [almacenamiento_usado_gb]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.recursos_sistema') AND c.name = 'almacenamiento_disponible_gb')
BEGIN
ALTER TABLE [dbo].[recursos_sistema] ADD  CONSTRAINT [DF_disponible]  DEFAULT ((0)) FOR [almacenamiento_disponible_gb]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.recursos_sistema') AND c.name = 'fecha_registro')
BEGIN
ALTER TABLE [dbo].[recursos_sistema] ADD  CONSTRAINT [DF_recursos_fecha]  DEFAULT (getdate()) FOR [fecha_registro]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.respaldos') AND c.name = 'tipo')
BEGIN
ALTER TABLE [dbo].[respaldos] ADD  CONSTRAINT [DF_respaldo_tipo]  DEFAULT ('completo') FOR [tipo]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.respaldos') AND c.name = 'estado')
BEGIN
ALTER TABLE [dbo].[respaldos] ADD  CONSTRAINT [DF_respaldo_estado]  DEFAULT ('programado') FOR [estado]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.respaldos') AND c.name = 'fecha_creacion')
BEGIN
ALTER TABLE [dbo].[respaldos] ADD  CONSTRAINT [DF_respaldo_fecha]  DEFAULT (getdate()) FOR [fecha_creacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.roles') AND c.name = 'activo')
BEGIN
ALTER TABLE [dbo].[roles] ADD  DEFAULT ((1)) FOR [activo]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.roles') AND c.name = 'fecha_creacion')
BEGIN
ALTER TABLE [dbo].[roles] ADD  DEFAULT (getdate()) FOR [fecha_creacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.roles') AND c.name = 'fecha_modificacion')
BEGIN
ALTER TABLE [dbo].[roles] ADD  DEFAULT (getdate()) FOR [fecha_modificacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.roles_permisos_modulos') AND c.name = 'fecha_asignacion')
BEGIN
ALTER TABLE [dbo].[roles_permisos_modulos] ADD  DEFAULT (getdate()) FOR [fecha_asignacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.sesiones_activas') AND c.name = 'fecha_inicio')
BEGIN
ALTER TABLE [dbo].[sesiones_activas] ADD  DEFAULT (getdate()) FOR [fecha_inicio]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.sesiones_activas') AND c.name = 'activa')
BEGIN
ALTER TABLE [dbo].[sesiones_activas] ADD  DEFAULT ((1)) FOR [activa]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.suscripciones_push') AND c.name = 'activo')
BEGIN
ALTER TABLE [dbo].[suscripciones_push] ADD  CONSTRAINT [DF_suscripciones_push_activo]  DEFAULT ((1)) FOR [activo]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.suscripciones_push') AND c.name = 'fecha_suscripcion')
BEGIN
ALTER TABLE [dbo].[suscripciones_push] ADD  CONSTRAINT [DF_suscripciones_push_fecha]  DEFAULT (getdate()) FOR [fecha_suscripcion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.tokens') AND c.name = 'fecha_emision')
BEGIN
ALTER TABLE [dbo].[tokens] ADD  DEFAULT (getdate()) FOR [fecha_emision]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.tokens') AND c.name = 'activo')
BEGIN
ALTER TABLE [dbo].[tokens] ADD  DEFAULT ((1)) FOR [activo]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.usuarios') AND c.name = 'activo')
BEGIN
ALTER TABLE [dbo].[usuarios] ADD  DEFAULT ((1)) FOR [activo]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.usuarios') AND c.name = 'bloqueado')
BEGIN
ALTER TABLE [dbo].[usuarios] ADD  DEFAULT ((0)) FOR [bloqueado]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.usuarios') AND c.name = 'fecha_creacion')
BEGIN
ALTER TABLE [dbo].[usuarios] ADD  DEFAULT (getdate()) FOR [fecha_creacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.usuarios') AND c.name = 'fecha_modificacion')
BEGIN
ALTER TABLE [dbo].[usuarios] ADD  DEFAULT (getdate()) FOR [fecha_modificacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
               JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID('dbo.usuarios_permisos') AND c.name = 'fecha_asignacion')
BEGIN
ALTER TABLE [dbo].[usuarios_permisos] ADD  DEFAULT (getdate()) FOR [fecha_asignacion]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_actividad_log_usuario')
BEGIN
ALTER TABLE [dbo].[actividad_log] WITH CHECK ADD CONSTRAINT [FK_actividad_log_usuario] FOREIGN KEY([usuario_id])
REFERENCES [dbo].[usuarios] ([id_usuario])
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_actividad_log_usuario')
    ALTER TABLE [dbo].[actividad_log] CHECK CONSTRAINT [FK_actividad_log_usuario]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_actividad_log_usuario_compartido')
BEGIN
ALTER TABLE [dbo].[actividad_log] WITH CHECK ADD CONSTRAINT [FK_actividad_log_usuario_compartido] FOREIGN KEY([usuario_compartido_con_id])
REFERENCES [dbo].[usuarios] ([id_usuario])
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_actividad_log_usuario_compartido')
    ALTER TABLE [dbo].[actividad_log] CHECK CONSTRAINT [FK_actividad_log_usuario_compartido]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_archivos_carpetas')
BEGIN
ALTER TABLE [dbo].[archivos] WITH CHECK ADD CONSTRAINT [FK_archivos_carpetas] FOREIGN KEY([carpeta_id])
REFERENCES [dbo].[carpetas] ([id])
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_archivos_carpetas')
    ALTER TABLE [dbo].[archivos] CHECK CONSTRAINT [FK_archivos_carpetas]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_archivos_usuario_creador')
BEGIN
ALTER TABLE [dbo].[archivos] WITH CHECK ADD CONSTRAINT [FK_archivos_usuario_creador] FOREIGN KEY([creado_por_usuario_id])
REFERENCES [dbo].[usuarios] ([id_usuario])
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_archivos_usuario_creador')
    ALTER TABLE [dbo].[archivos] CHECK CONSTRAINT [FK_archivos_usuario_creador]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_archivos_usuario_propietario')
BEGIN
ALTER TABLE [dbo].[archivos] WITH CHECK ADD CONSTRAINT [FK_archivos_usuario_propietario] FOREIGN KEY([usuario_propietario_id])
REFERENCES [dbo].[usuarios] ([id_usuario])
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_archivos_usuario_propietario')
    ALTER TABLE [dbo].[archivos] CHECK CONSTRAINT [FK_archivos_usuario_propietario]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_archivos_descargas_archivo')
BEGIN
ALTER TABLE [dbo].[archivos_descargas] WITH CHECK ADD CONSTRAINT [FK_archivos_descargas_archivo] FOREIGN KEY([archivo_id])
REFERENCES [dbo].[archivos] ([id])
ON DELETE CASCADE
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_archivos_descargas_archivo')
    ALTER TABLE [dbo].[archivos_descargas] CHECK CONSTRAINT [FK_archivos_descargas_archivo]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_archivos_descargas_usuario')
BEGIN
ALTER TABLE [dbo].[archivos_descargas] WITH CHECK ADD CONSTRAINT [FK_archivos_descargas_usuario] FOREIGN KEY([usuario_id])
REFERENCES [dbo].[usuarios] ([id_usuario])
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_archivos_descargas_usuario')
    ALTER TABLE [dbo].[archivos_descargas] CHECK CONSTRAINT [FK_archivos_descargas_usuario]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_auditoria_configuracion_usuario')
BEGIN
ALTER TABLE [dbo].[auditoria_configuraciones] WITH CHECK ADD CONSTRAINT [FK_auditoria_configuracion_usuario] FOREIGN KEY([usuario_id])
REFERENCES [dbo].[usuarios] ([id_usuario])
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_auditoria_configuracion_usuario')
    ALTER TABLE [dbo].[auditoria_configuraciones] CHECK CONSTRAINT [FK_auditoria_configuracion_usuario]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_carpetas_padre')
BEGIN
ALTER TABLE [dbo].[carpetas] WITH CHECK ADD CONSTRAINT [FK_carpetas_padre] FOREIGN KEY([carpeta_padre_id])
REFERENCES [dbo].[carpetas] ([id])
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_carpetas_padre')
    ALTER TABLE [dbo].[carpetas] CHECK CONSTRAINT [FK_carpetas_padre]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_carpetas_usuario')
BEGIN
ALTER TABLE [dbo].[carpetas] WITH CHECK ADD CONSTRAINT [FK_carpetas_usuario] FOREIGN KEY([usuario_propietario_id])
REFERENCES [dbo].[usuarios] ([id_usuario])
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_carpetas_usuario')
    ALTER TABLE [dbo].[carpetas] CHECK CONSTRAINT [FK_carpetas_usuario]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_comparticiones_archivo')
BEGIN
ALTER TABLE [dbo].[comparticiones] WITH CHECK ADD CONSTRAINT [FK_comparticiones_archivo] FOREIGN KEY([recurso_archivo_id])
REFERENCES [dbo].[archivos] ([id])
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_comparticiones_archivo')
    ALTER TABLE [dbo].[comparticiones] CHECK CONSTRAINT [FK_comparticiones_archivo]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_comparticiones_carpeta')
BEGIN
ALTER TABLE [dbo].[comparticiones] WITH CHECK ADD CONSTRAINT [FK_comparticiones_carpeta] FOREIGN KEY([recurso_carpeta_id])
REFERENCES [dbo].[carpetas] ([id])
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_comparticiones_carpeta')
    ALTER TABLE [dbo].[comparticiones] CHECK CONSTRAINT [FK_comparticiones_carpeta]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_comparticiones_usuario_destino')
BEGIN
ALTER TABLE [dbo].[comparticiones] WITH CHECK ADD CONSTRAINT [FK_comparticiones_usuario_destino] FOREIGN KEY([usuario_destino_id])
REFERENCES [dbo].[usuarios] ([id_usuario])
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_comparticiones_usuario_destino')
    ALTER TABLE [dbo].[comparticiones] CHECK CONSTRAINT [FK_comparticiones_usuario_destino]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_comparticiones_usuario_origen')
BEGIN
ALTER TABLE [dbo].[comparticiones] WITH CHECK ADD CONSTRAINT [FK_comparticiones_usuario_origen] FOREIGN KEY([usuario_origen_id])
REFERENCES [dbo].[usuarios] ([id_usuario])
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_comparticiones_usuario_origen')
    ALTER TABLE [dbo].[comparticiones] CHECK CONSTRAINT [FK_comparticiones_usuario_origen]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_cuentas_bancarias_banco')
BEGIN
ALTER TABLE [dbo].[cuentas_bancarias] WITH CHECK ADD CONSTRAINT [FK_cuentas_bancarias_banco] FOREIGN KEY([banco_id])
REFERENCES [dbo].[bancos_primer_piso] ([id])
ON DELETE CASCADE
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_cuentas_bancarias_banco')
    ALTER TABLE [dbo].[cuentas_bancarias] CHECK CONSTRAINT [FK_cuentas_bancarias_banco]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_cuentas_fintech_plataforma')
BEGIN
ALTER TABLE [dbo].[cuentas_fintech] WITH CHECK ADD CONSTRAINT [FK_cuentas_fintech_plataforma] FOREIGN KEY([plataforma_id])
REFERENCES [dbo].[plataformas_fintech] ([id])
ON DELETE CASCADE
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_cuentas_fintech_plataforma')
    ALTER TABLE [dbo].[cuentas_fintech] CHECK CONSTRAINT [FK_cuentas_fintech_plataforma]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_documentos_tramites_carpeta')
BEGIN
ALTER TABLE [dbo].[documentos_tramites] WITH CHECK ADD CONSTRAINT [FK_documentos_tramites_carpeta] FOREIGN KEY([carpeta_id])
REFERENCES [dbo].[carpetas] ([id])
ON DELETE CASCADE
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_documentos_tramites_carpeta')
    ALTER TABLE [dbo].[documentos_tramites] CHECK CONSTRAINT [FK_documentos_tramites_carpeta]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_documentos_tramites_catalogo')
BEGIN
ALTER TABLE [dbo].[documentos_tramites] WITH CHECK ADD CONSTRAINT [FK_documentos_tramites_catalogo] FOREIGN KEY([documento_requerido_id])
REFERENCES [dbo].[documentos_requeridos_catalogo] ([id_documentosrequeridos])
ON DELETE CASCADE
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_documentos_tramites_catalogo')
    ALTER TABLE [dbo].[documentos_tramites] CHECK CONSTRAINT [FK_documentos_tramites_catalogo]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_documentos_tramites_usuario')
BEGIN
ALTER TABLE [dbo].[documentos_tramites] WITH CHECK ADD CONSTRAINT [FK_documentos_tramites_usuario] FOREIGN KEY([subido_por_usuario_id])
REFERENCES [dbo].[usuarios] ([id_usuario])
ON DELETE SET NULL
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_documentos_tramites_usuario')
    ALTER TABLE [dbo].[documentos_tramites] CHECK CONSTRAINT [FK_documentos_tramites_usuario]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_dominios_giro')
BEGIN
ALTER TABLE [dbo].[dominios] WITH CHECK ADD CONSTRAINT [FK_dominios_giro] FOREIGN KEY([giro_comercial_id])
REFERENCES [dbo].[giros_comerciales] ([id])
ON DELETE SET NULL
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_dominios_giro')
    ALTER TABLE [dbo].[dominios] CHECK CONSTRAINT [FK_dominios_giro]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_giros_dominios_dominio')
BEGIN
ALTER TABLE [dbo].[giros_dominios] WITH CHECK ADD CONSTRAINT [FK_giros_dominios_dominio] FOREIGN KEY([dominio_id])
REFERENCES [dbo].[dominios] ([id_dominios])
ON DELETE CASCADE
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_giros_dominios_dominio')
    ALTER TABLE [dbo].[giros_dominios] CHECK CONSTRAINT [FK_giros_dominios_dominio]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_giros_dominios_giro')
BEGIN
ALTER TABLE [dbo].[giros_dominios] WITH CHECK ADD CONSTRAINT [FK_giros_dominios_giro] FOREIGN KEY([giro_comercial_id])
REFERENCES [dbo].[giros_comerciales] ([id])
ON DELETE CASCADE
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_giros_dominios_giro')
    ALTER TABLE [dbo].[giros_dominios] CHECK CONSTRAINT [FK_giros_dominios_giro]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_historial_archivos_archivo')
BEGIN
ALTER TABLE [dbo].[historial_archivos] WITH CHECK ADD CONSTRAINT [FK_historial_archivos_archivo] FOREIGN KEY([archivo_id])
REFERENCES [dbo].[archivos] ([id])
ON DELETE CASCADE
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_historial_archivos_archivo')
    ALTER TABLE [dbo].[historial_archivos] CHECK CONSTRAINT [FK_historial_archivos_archivo]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_historial_archivos_carpeta_anterior')
BEGIN
ALTER TABLE [dbo].[historial_archivos] WITH CHECK ADD CONSTRAINT [FK_historial_archivos_carpeta_anterior] FOREIGN KEY([carpeta_anterior_id])
REFERENCES [dbo].[carpetas] ([id])
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_historial_archivos_carpeta_anterior')
    ALTER TABLE [dbo].[historial_archivos] CHECK CONSTRAINT [FK_historial_archivos_carpeta_anterior]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_historial_archivos_carpeta_nueva')
BEGIN
ALTER TABLE [dbo].[historial_archivos] WITH CHECK ADD CONSTRAINT [FK_historial_archivos_carpeta_nueva] FOREIGN KEY([carpeta_nueva_id])
REFERENCES [dbo].[carpetas] ([id])
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_historial_archivos_carpeta_nueva')
    ALTER TABLE [dbo].[historial_archivos] CHECK CONSTRAINT [FK_historial_archivos_carpeta_nueva]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_historial_archivos_usuario')
BEGIN
ALTER TABLE [dbo].[historial_archivos] WITH CHECK ADD CONSTRAINT [FK_historial_archivos_usuario] FOREIGN KEY([usuario_id])
REFERENCES [dbo].[usuarios] ([id_usuario])
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_historial_archivos_usuario')
    ALTER TABLE [dbo].[historial_archivos] CHECK CONSTRAINT [FK_historial_archivos_usuario]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_historial_password_usuarios')
BEGIN
ALTER TABLE [dbo].[historial_cambios_password] WITH CHECK ADD CONSTRAINT [FK_historial_password_usuarios] FOREIGN KEY([usuario_id])
REFERENCES [dbo].[usuarios] ([id_usuario])
ON DELETE CASCADE
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_historial_password_usuarios')
    ALTER TABLE [dbo].[historial_cambios_password] CHECK CONSTRAINT [FK_historial_password_usuarios]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_intentos_login_usuarios')
BEGIN
ALTER TABLE [dbo].[intentos_login] WITH CHECK ADD CONSTRAINT [FK_intentos_login_usuarios] FOREIGN KEY([usuario_id])
REFERENCES [dbo].[usuarios] ([id_usuario])
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_intentos_login_usuarios')
    ALTER TABLE [dbo].[intentos_login] CHECK CONSTRAINT [FK_intentos_login_usuarios]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_notificaciones_usuario_destinatario')
BEGIN
ALTER TABLE [dbo].[notificaciones] WITH CHECK ADD CONSTRAINT [FK_notificaciones_usuario_destinatario] FOREIGN KEY([destinatario_usuario_id])
REFERENCES [dbo].[usuarios] ([id_usuario])
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_notificaciones_usuario_destinatario')
    ALTER TABLE [dbo].[notificaciones] CHECK CONSTRAINT [FK_notificaciones_usuario_destinatario]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_notificaciones_usuario_remitente')
BEGIN
ALTER TABLE [dbo].[notificaciones] WITH CHECK ADD CONSTRAINT [FK_notificaciones_usuario_remitente] FOREIGN KEY([usuario_remitente_id])
REFERENCES [dbo].[usuarios] ([id_usuario])
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_notificaciones_usuario_remitente')
    ALTER TABLE [dbo].[notificaciones] CHECK CONSTRAINT [FK_notificaciones_usuario_remitente]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_notificaciones_usuario_notificacion')
BEGIN
ALTER TABLE [dbo].[notificaciones_usuario] WITH CHECK ADD CONSTRAINT [FK_notificaciones_usuario_notificacion] FOREIGN KEY([notificacion_id])
REFERENCES [dbo].[notificaciones] ([id_notificaciones])
ON DELETE CASCADE
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_notificaciones_usuario_notificacion')
    ALTER TABLE [dbo].[notificaciones_usuario] CHECK CONSTRAINT [FK_notificaciones_usuario_notificacion]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_notificaciones_usuario_usuario')
BEGIN
ALTER TABLE [dbo].[notificaciones_usuario] WITH CHECK ADD CONSTRAINT [FK_notificaciones_usuario_usuario] FOREIGN KEY([usuario_id])
REFERENCES [dbo].[usuarios] ([id_usuario])
ON DELETE CASCADE
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_notificaciones_usuario_usuario')
    ALTER TABLE [dbo].[notificaciones_usuario] CHECK CONSTRAINT [FK_notificaciones_usuario_usuario]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_preferencias_usuario')
BEGIN
ALTER TABLE [dbo].[preferencias_usuario] WITH CHECK ADD CONSTRAINT [FK_preferencias_usuario] FOREIGN KEY([usuario_id])
REFERENCES [dbo].[usuarios] ([id_usuario])
ON DELETE CASCADE
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_preferencias_usuario')
    ALTER TABLE [dbo].[preferencias_usuario] CHECK CONSTRAINT [FK_preferencias_usuario]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_roles_niveles_acceso')
BEGIN
ALTER TABLE [dbo].[roles] WITH CHECK ADD CONSTRAINT [FK_roles_niveles_acceso] FOREIGN KEY([nivel_acceso_id])
REFERENCES [dbo].[niveles_acceso] ([id_nivel])
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_roles_niveles_acceso')
    ALTER TABLE [dbo].[roles] CHECK CONSTRAINT [FK_roles_niveles_acceso]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_roles_permisos_modulos_permisos')
BEGIN
ALTER TABLE [dbo].[roles_permisos_modulos] WITH CHECK ADD CONSTRAINT [FK_roles_permisos_modulos_permisos] FOREIGN KEY([permiso_modulo_id])
REFERENCES [dbo].[permisos_modulos] ([id])
ON DELETE CASCADE
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_roles_permisos_modulos_permisos')
    ALTER TABLE [dbo].[roles_permisos_modulos] CHECK CONSTRAINT [FK_roles_permisos_modulos_permisos]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_roles_permisos_modulos_roles')
BEGIN
ALTER TABLE [dbo].[roles_permisos_modulos] WITH CHECK ADD CONSTRAINT [FK_roles_permisos_modulos_roles] FOREIGN KEY([rol_id])
REFERENCES [dbo].[roles] ([id])
ON DELETE CASCADE
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_roles_permisos_modulos_roles')
    ALTER TABLE [dbo].[roles_permisos_modulos] CHECK CONSTRAINT [FK_roles_permisos_modulos_roles]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_sesiones_tokens')
BEGIN
ALTER TABLE [dbo].[sesiones_activas] WITH CHECK ADD CONSTRAINT [FK_sesiones_tokens] FOREIGN KEY([token_id])
REFERENCES [dbo].[tokens] ([id])
ON DELETE CASCADE
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_sesiones_tokens')
    ALTER TABLE [dbo].[sesiones_activas] CHECK CONSTRAINT [FK_sesiones_tokens]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_sesiones_usuarios')
BEGIN
ALTER TABLE [dbo].[sesiones_activas] WITH CHECK ADD CONSTRAINT [FK_sesiones_usuarios] FOREIGN KEY([usuario_id])
REFERENCES [dbo].[usuarios] ([id_usuario])
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_sesiones_usuarios')
    ALTER TABLE [dbo].[sesiones_activas] CHECK CONSTRAINT [FK_sesiones_usuarios]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_suscripciones_push_usuario')
BEGIN
ALTER TABLE [dbo].[suscripciones_push] WITH CHECK ADD CONSTRAINT [FK_suscripciones_push_usuario] FOREIGN KEY([usuario_id])
REFERENCES [dbo].[usuarios] ([id_usuario])
ON DELETE CASCADE
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_suscripciones_push_usuario')
    ALTER TABLE [dbo].[suscripciones_push] CHECK CONSTRAINT [FK_suscripciones_push_usuario]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_tokens_usuarios')
BEGIN
ALTER TABLE [dbo].[tokens] WITH CHECK ADD CONSTRAINT [FK_tokens_usuarios] FOREIGN KEY([usuario_id])
REFERENCES [dbo].[usuarios] ([id_usuario])
ON DELETE CASCADE
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_tokens_usuarios')
    ALTER TABLE [dbo].[tokens] CHECK CONSTRAINT [FK_tokens_usuarios]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_usuarios_niveles')
BEGIN
ALTER TABLE [dbo].[usuarios] WITH CHECK ADD CONSTRAINT [FK_usuarios_niveles] FOREIGN KEY([nivel_acceso_id])
REFERENCES [dbo].[niveles_acceso] ([id_nivel])
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_usuarios_niveles')
    ALTER TABLE [dbo].[usuarios] CHECK CONSTRAINT [FK_usuarios_niveles]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_usuarios_roles')
BEGIN
ALTER TABLE [dbo].[usuarios] WITH CHECK ADD CONSTRAINT [FK_usuarios_roles] FOREIGN KEY([rol_id])
REFERENCES [dbo].[roles] ([id])
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_usuarios_roles')
    ALTER TABLE [dbo].[usuarios] CHECK CONSTRAINT [FK_usuarios_roles]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_usuarios_permisos_permiso')
BEGIN
ALTER TABLE [dbo].[usuarios_permisos] WITH CHECK ADD CONSTRAINT [FK_usuarios_permisos_permiso] FOREIGN KEY([permiso_usuario_id])
REFERENCES [dbo].[permisos_usuario_catalogo] ([id])
ON DELETE CASCADE
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_usuarios_permisos_permiso')
    ALTER TABLE [dbo].[usuarios_permisos] CHECK CONSTRAINT [FK_usuarios_permisos_permiso]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_usuarios_permisos_usuario')
BEGIN
ALTER TABLE [dbo].[usuarios_permisos] WITH CHECK ADD CONSTRAINT [FK_usuarios_permisos_usuario] FOREIGN KEY([usuario_id])
REFERENCES [dbo].[usuarios] ([id_usuario])
ON DELETE CASCADE
END
GO
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_usuarios_permisos_usuario')
    ALTER TABLE [dbo].[usuarios_permisos] CHECK CONSTRAINT [FK_usuarios_permisos_usuario]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_actividad_log_accion')
BEGIN
ALTER TABLE [dbo].[actividad_log] WITH CHECK ADD CONSTRAINT [CK_actividad_log_accion] CHECK (([accion]='configuro' OR [accion]='restauro' OR [accion]='bloqueo' OR [accion]='logout' OR [accion]='login' OR [accion]='accedio' OR [accion]='imprimio' OR [accion]='subio' OR [accion]='descargo' OR [accion]='compartio' OR [accion]='elimino' OR [accion]='modifico' OR [accion]='creo'))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_actividad_log_accion')
    ALTER TABLE [dbo].[actividad_log] CHECK CONSTRAINT [CK_actividad_log_accion]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_actividad_log_modulo')
BEGIN
ALTER TABLE [dbo].[actividad_log] WITH CHECK ADD CONSTRAINT [CK_actividad_log_modulo] CHECK (([modulo]='sistema' OR [modulo]='configuraciones' OR [modulo]='notificaciones' OR [modulo]='dominios' OR [modulo]='giros_comerciales' OR [modulo]='banco' OR [modulo]='panel_control' OR [modulo]='tramites_notariales' OR [modulo]='banca_segundo_piso' OR [modulo]='banca_primer_piso' OR [modulo]='recientes' OR [modulo]='compartidos' OR [modulo]='mis_archivos' OR [modulo]='inicio'))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_actividad_log_modulo')
    ALTER TABLE [dbo].[actividad_log] CHECK CONSTRAINT [CK_actividad_log_modulo]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_actividad_log_tipo_recurso')
BEGIN
ALTER TABLE [dbo].[actividad_log] WITH CHECK ADD CONSTRAINT [CK_actividad_log_tipo_recurso] CHECK (([tipo_recurso]='sistema' OR [tipo_recurso]='configuracion' OR [tipo_recurso]='notificacion' OR [tipo_recurso]='giro' OR [tipo_recurso]='dominio' OR [tipo_recurso]='cuenta' OR [tipo_recurso]='plataforma' OR [tipo_recurso]='banco' OR [tipo_recurso]='rol' OR [tipo_recurso]='usuario' OR [tipo_recurso]='carpeta' OR [tipo_recurso]='archivo'))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_actividad_log_tipo_recurso')
    ALTER TABLE [dbo].[actividad_log] CHECK CONSTRAINT [CK_actividad_log_tipo_recurso]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_archivos_modulo_origen')
BEGIN
ALTER TABLE [dbo].[archivos] WITH CHECK ADD CONSTRAINT [CK_archivos_modulo_origen] CHECK (([modulo_origen]='tramites_notariales' OR [modulo_origen]='banca_segundo_piso' OR [modulo_origen]='banca_primer_piso' OR [modulo_origen]='mis_archivos'))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_archivos_modulo_origen')
    ALTER TABLE [dbo].[archivos] CHECK CONSTRAINT [CK_archivos_modulo_origen]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_archivos_status')
BEGIN
ALTER TABLE [dbo].[archivos] WITH CHECK ADD CONSTRAINT [CK_archivos_status] CHECK (([status]='missing' OR [status]='present'))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_archivos_status')
    ALTER TABLE [dbo].[archivos] CHECK CONSTRAINT [CK_archivos_status]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_archivos_tipo_archivo')
BEGIN
ALTER TABLE [dbo].[archivos] WITH CHECK ADD CONSTRAINT [CK_archivos_tipo_archivo] CHECK (([tipo_archivo]='other' OR [tipo_archivo]='presentation' OR [tipo_archivo]='spreadsheet' OR [tipo_archivo]='image' OR [tipo_archivo]='document' OR [tipo_archivo]='pdf'))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_archivos_tipo_archivo')
    ALTER TABLE [dbo].[archivos] CHECK CONSTRAINT [CK_archivos_tipo_archivo]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_bancos_codigo')
BEGIN
ALTER TABLE [dbo].[bancos_catalogo] WITH CHECK ADD CONSTRAINT [CK_bancos_codigo] CHECK ((len(ltrim(rtrim([codigo_banco])))>(0)))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_bancos_codigo')
    ALTER TABLE [dbo].[bancos_catalogo] CHECK CONSTRAINT [CK_bancos_codigo]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_bancos_email')
BEGIN
ALTER TABLE [dbo].[bancos_catalogo] WITH CHECK ADD CONSTRAINT [CK_bancos_email] CHECK (([email] IS NULL OR [email] like '%@%.%'))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_bancos_email')
    ALTER TABLE [dbo].[bancos_catalogo] CHECK CONSTRAINT [CK_bancos_email]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_bancos_nombre')
BEGIN
ALTER TABLE [dbo].[bancos_catalogo] WITH CHECK ADD CONSTRAINT [CK_bancos_nombre] CHECK ((len(ltrim(rtrim([nombre_banco])))>(0)))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_bancos_nombre')
    ALTER TABLE [dbo].[bancos_catalogo] CHECK CONSTRAINT [CK_bancos_nombre]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_bancos_rfc')
BEGIN
ALTER TABLE [dbo].[bancos_catalogo] WITH CHECK ADD CONSTRAINT [CK_bancos_rfc] CHECK (([rfc] IS NULL OR len([rfc])=(13)))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_bancos_rfc')
    ALTER TABLE [dbo].[bancos_catalogo] CHECK CONSTRAINT [CK_bancos_rfc]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_carpetas_modulo_origen')
BEGIN
ALTER TABLE [dbo].[carpetas] WITH CHECK ADD CONSTRAINT [CK_carpetas_modulo_origen] CHECK (([modulo_origen]='tramites_notariales' OR [modulo_origen]='banca_segundo_piso' OR [modulo_origen]='banca_primer_piso' OR [modulo_origen]='mis_archivos'))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_carpetas_modulo_origen')
    ALTER TABLE [dbo].[carpetas] CHECK CONSTRAINT [CK_carpetas_modulo_origen]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_carpetas_tipo_persona')
BEGIN
ALTER TABLE [dbo].[carpetas] WITH CHECK ADD CONSTRAINT [CK_carpetas_tipo_persona] CHECK (([tipo_persona]='fisica' OR [tipo_persona]='moral'))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_carpetas_tipo_persona')
    ALTER TABLE [dbo].[carpetas] CHECK CONSTRAINT [CK_carpetas_tipo_persona]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_comparticiones_modulo')
BEGIN
ALTER TABLE [dbo].[comparticiones] WITH CHECK ADD CONSTRAINT [CK_comparticiones_modulo] CHECK (([modulo_origen]='tramites_notariales' OR [modulo_origen]='banca_segundo_piso' OR [modulo_origen]='banca_primer_piso' OR [modulo_origen]='mis_archivos'))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_comparticiones_modulo')
    ALTER TABLE [dbo].[comparticiones] CHECK CONSTRAINT [CK_comparticiones_modulo]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_comparticiones_recurso')
BEGIN
ALTER TABLE [dbo].[comparticiones] WITH CHECK ADD CONSTRAINT [CK_comparticiones_recurso] CHECK (([recurso_carpeta_id] IS NOT NULL AND [recurso_archivo_id] IS NULL OR [recurso_carpeta_id] IS NULL AND [recurso_archivo_id] IS NOT NULL))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_comparticiones_recurso')
    ALTER TABLE [dbo].[comparticiones] CHECK CONSTRAINT [CK_comparticiones_recurso]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_comparticiones_tipo_recurso')
BEGIN
ALTER TABLE [dbo].[comparticiones] WITH CHECK ADD CONSTRAINT [CK_comparticiones_tipo_recurso] CHECK (([tipo_recurso]='archivo' OR [tipo_recurso]='carpeta'))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_comparticiones_tipo_recurso')
    ALTER TABLE [dbo].[comparticiones] CHECK CONSTRAINT [CK_comparticiones_tipo_recurso]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_configuraciones_tipo')
BEGIN
ALTER TABLE [dbo].[configuraciones_sistema] WITH CHECK ADD CONSTRAINT [CK_configuraciones_tipo] CHECK (([tipo]='number' OR [tipo]='string' OR [tipo]='boolean'))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_configuraciones_tipo')
    ALTER TABLE [dbo].[configuraciones_sistema] CHECK CONSTRAINT [CK_configuraciones_tipo]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_cuentas_bancarias_estado')
BEGIN
ALTER TABLE [dbo].[cuentas_bancarias] WITH CHECK ADD CONSTRAINT [CK_cuentas_bancarias_estado] CHECK (([estado]='inactiva' OR [estado]='suspendida' OR [estado]='activa'))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_cuentas_bancarias_estado')
    ALTER TABLE [dbo].[cuentas_bancarias] CHECK CONSTRAINT [CK_cuentas_bancarias_estado]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_cuentas_fintech_estado')
BEGIN
ALTER TABLE [dbo].[cuentas_fintech] WITH CHECK ADD CONSTRAINT [CK_cuentas_fintech_estado] CHECK (([estado]='inactiva' OR [estado]='suspendida' OR [estado]='activa'))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_cuentas_fintech_estado')
    ALTER TABLE [dbo].[cuentas_fintech] CHECK CONSTRAINT [CK_cuentas_fintech_estado]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_documentos_tipo_campo')
BEGIN
ALTER TABLE [dbo].[documentos_requeridos_catalogo] WITH CHECK ADD CONSTRAINT [CK_documentos_tipo_campo] CHECK (([tipo_campo]='texto' OR [tipo_campo]='archivo'))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_documentos_tipo_campo')
    ALTER TABLE [dbo].[documentos_requeridos_catalogo] CHECK CONSTRAINT [CK_documentos_tipo_campo]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_documentos_tipo_persona')
BEGIN
ALTER TABLE [dbo].[documentos_requeridos_catalogo] WITH CHECK ADD CONSTRAINT [CK_documentos_tipo_persona] CHECK (([tipo_persona]='fisica' OR [tipo_persona]='moral'))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_documentos_tipo_persona')
    ALTER TABLE [dbo].[documentos_requeridos_catalogo] CHECK CONSTRAINT [CK_documentos_tipo_persona]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_documentos_tramites_status')
BEGIN
ALTER TABLE [dbo].[documentos_tramites] WITH CHECK ADD CONSTRAINT [CK_documentos_tramites_status] CHECK (([status]='missing' OR [status]='present'))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_documentos_tramites_status')
    ALTER TABLE [dbo].[documentos_tramites] CHECK CONSTRAINT [CK_documentos_tramites_status]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_dominios_email')
BEGIN
ALTER TABLE [dbo].[dominios] WITH CHECK ADD CONSTRAINT [CK_dominios_email] CHECK (([email] IS NULL OR [email] like '%@%.%'))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_dominios_email')
    ALTER TABLE [dbo].[dominios] CHECK CONSTRAINT [CK_dominios_email]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_dominios_nombre')
BEGIN
ALTER TABLE [dbo].[dominios] WITH CHECK ADD CONSTRAINT [CK_dominios_nombre] CHECK ((len(ltrim(rtrim([nombre_dominio])))>(0)))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_dominios_nombre')
    ALTER TABLE [dbo].[dominios] CHECK CONSTRAINT [CK_dominios_nombre]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_dominios_trafico')
BEGIN
ALTER TABLE [dbo].[dominios] WITH CHECK ADD CONSTRAINT [CK_dominios_trafico] CHECK (([trafico]='bajo' OR [trafico]='medio' OR [trafico]='alto'))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_dominios_trafico')
    ALTER TABLE [dbo].[dominios] CHECK CONSTRAINT [CK_dominios_trafico]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_estado_servicio')
BEGIN
ALTER TABLE [dbo].[estado_sistema] WITH CHECK ADD CONSTRAINT [CK_estado_servicio] CHECK (([estado]='mantenimiento' OR [estado]='error' OR [estado]='pendiente' OR [estado]='operativo'))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_estado_servicio')
    ALTER TABLE [dbo].[estado_sistema] CHECK CONSTRAINT [CK_estado_servicio]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_giros_codigo')
BEGIN
ALTER TABLE [dbo].[giros_comerciales] WITH CHECK ADD CONSTRAINT [CK_giros_codigo] CHECK ((len(ltrim(rtrim([codigo])))>(0)))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_giros_codigo')
    ALTER TABLE [dbo].[giros_comerciales] CHECK CONSTRAINT [CK_giros_codigo]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_giros_nombre')
BEGIN
ALTER TABLE [dbo].[giros_comerciales] WITH CHECK ADD CONSTRAINT [CK_giros_nombre] CHECK ((len(ltrim(rtrim([nombre_giro])))>(0)))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_giros_nombre')
    ALTER TABLE [dbo].[giros_comerciales] CHECK CONSTRAINT [CK_giros_nombre]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_historial_archivos_accion')
BEGIN
ALTER TABLE [dbo].[historial_archivos] WITH CHECK ADD CONSTRAINT [CK_historial_archivos_accion] CHECK (([accion]='restaurado' OR [accion]='movido' OR [accion]='renombrado' OR [accion]='modificado' OR [accion]='creado'))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_historial_archivos_accion')
    ALTER TABLE [dbo].[historial_archivos] CHECK CONSTRAINT [CK_historial_archivos_accion]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_notificaciones_destinatario')
BEGIN
ALTER TABLE [dbo].[notificaciones] WITH CHECK ADD CONSTRAINT [CK_notificaciones_destinatario] CHECK (([destinatario_tipo]='suscritos_push' OR [destinatario_tipo]='grupo_whatsapp' OR [destinatario_tipo]='especifico' OR [destinatario_tipo]='todos'))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_notificaciones_destinatario')
    ALTER TABLE [dbo].[notificaciones] CHECK CONSTRAINT [CK_notificaciones_destinatario]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_notificaciones_estado')
BEGIN
ALTER TABLE [dbo].[notificaciones] WITH CHECK ADD CONSTRAINT [CK_notificaciones_estado] CHECK (([estado]='pendiente' OR [estado]='fallida' OR [estado]='enviada'))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_notificaciones_estado')
    ALTER TABLE [dbo].[notificaciones] CHECK CONSTRAINT [CK_notificaciones_estado]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_notificaciones_tipo')
BEGIN
ALTER TABLE [dbo].[notificaciones] WITH CHECK ADD CONSTRAINT [CK_notificaciones_tipo] CHECK (([tipo]='webpush' OR [tipo]='whatsapp' OR [tipo]='email' OR [tipo]='app'))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_notificaciones_tipo')
    ALTER TABLE [dbo].[notificaciones] CHECK CONSTRAINT [CK_notificaciones_tipo]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_permisos_usuario_catalogo_categoria')
BEGIN
ALTER TABLE [dbo].[permisos_usuario_catalogo] WITH CHECK ADD CONSTRAINT [CK_permisos_usuario_catalogo_categoria]
    CHECK (([categoria]='compartir' OR [categoria]='carpetas' OR [categoria]='documentos'))
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_respaldo_estado')
BEGIN
ALTER TABLE [dbo].[respaldos] WITH CHECK ADD CONSTRAINT [CK_respaldo_estado] CHECK (([estado]='programado' OR [estado]='fallido' OR [estado]='en_progreso' OR [estado]='completado'))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_respaldo_estado')
    ALTER TABLE [dbo].[respaldos] CHECK CONSTRAINT [CK_respaldo_estado]
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_respaldo_tipo')
BEGIN
ALTER TABLE [dbo].[respaldos] WITH CHECK ADD CONSTRAINT [CK_respaldo_tipo] CHECK (([tipo]='diferencial' OR [tipo]='incremental' OR [tipo]='completo'))
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_respaldo_tipo')
    ALTER TABLE [dbo].[respaldos] CHECK CONSTRAINT [CK_respaldo_tipo]
GO

/* =====================================================================================
   PARTE 2 · MEJORAS DE LA INTEGRACIÓN
   ===================================================================================== */
PRINT '--- 2.1 Comparticiones con fecha de expiración ---';

/* Por qué: el frontend permite compartir "por 7 días", "30 días" o sin límite.
   La API revisa esta fecha al listar los compartidos y rechaza el acceso vencido.
   La restricción evita fechas anteriores a 2020 por errores de captura. */
IF COL_LENGTH('dbo.comparticiones', 'fecha_expiracion') IS NULL
BEGIN
    ALTER TABLE dbo.comparticiones ADD fecha_expiracion datetime NULL;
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

/* Índice del "compartido conmigo": consulta por destinatario y solo activos. */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_comparticiones_destino_activo' AND object_id = OBJECT_ID('dbo.comparticiones'))
BEGIN
    CREATE INDEX IX_comparticiones_destino_activo
        ON dbo.comparticiones (usuario_destino_id, activo)
        INCLUDE (fecha_expiracion, tipo_recurso, recurso_archivo_id, recurso_carpeta_id);
    PRINT 'Índice IX_comparticiones_destino_activo creado.';
END
GO

/* Índice del "lo que yo compartí". */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_comparticiones_origen' AND object_id = OBJECT_ID('dbo.comparticiones'))
BEGIN
    CREATE INDEX IX_comparticiones_origen
        ON dbo.comparticiones (usuario_origen_id, activo, fecha_comparticion DESC);
    PRINT 'Índice IX_comparticiones_origen creado.';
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

PRINT '--- 2.2 Catálogo de módulos del menú ---';

/* Por qué: cada pantalla es un módulo con una clave estable. El menú, las rutas
   protegidas y el atributo RequiereModulo del backend comparan contra la clave,
   no contra el nombre visible. Las tablas permisos_modulos y roles_permisos_modulos
   ya existen en tu esquema; aquí solo se llenan. */
DECLARE @modulos TABLE (nombre varchar(100), clave varchar(50), descripcion varchar(255), orden int);
INSERT INTO @modulos (nombre, clave, descripcion, orden) VALUES
    ('Inicio',                'inicio',                'Panel de inicio y actividad reciente', 1),
    ('Trámites notariales',   'tramites-notariales',   'Expedientes, requisitos y vencimientos', 2),
    ('Catálogo de bancos',    'banco',                 'Bancos y banca primer piso', 3),
    ('Giros comerciales',     'giros-comerciales',     'Giros y su relación con dominios', 4),
    ('Banca primer piso',     'banca-primer-piso',     'Operación de banca primer piso', 5),
    ('Banca segundo piso',    'banca-segundo-piso',    'Cuentas fintech y plataformas', 6),
    ('Dominios',              'dominios',              'Dominios, vencimientos y renovaciones', 7),
    ('Panel de control',      'panel-control',         'Usuarios, roles, permisos y niveles', 8),
    ('Enviar notificaciones', 'enviar-notificaciones', 'Avisos manuales a usuarios', 9),
    ('Mis archivos',          'mis-archivos',          'Carpetas y documentos del usuario', 10),
    ('Compartidos',           'compartidos',           'Archivos compartidos con el usuario', 11),
    ('Recientes',             'recientes',             'Actividad reciente', 12),
    ('Configuraciones',       'configuraciones',       'Configuración y estado del sistema', 13);

INSERT INTO dbo.permisos_modulos (nombre, clave, descripcion, orden, activo)
SELECT m.nombre, m.clave, m.descripcion, m.orden, 1
FROM @modulos m
WHERE NOT EXISTS (SELECT 1 FROM dbo.permisos_modulos p WHERE p.clave = m.clave);

PRINT 'Módulos verificados (13).';
GO

/* Módulos por rol: el administrador recibe todos; cualquier otro rol recibe el
   mínimo (inicio, mis-archivos, trámites) solo si aún no tiene ninguno asignado. */
IF NOT EXISTS (SELECT 1 FROM dbo.roles_permisos_modulos)
BEGIN
    INSERT INTO dbo.roles_permisos_modulos (rol_id, permiso_modulo_id, fecha_asignacion)
    SELECT r.id, p.id, GETDATE()
    FROM dbo.roles r CROSS JOIN dbo.permisos_modulos p
    WHERE LOWER(r.nombre) LIKE '%admin%';

    INSERT INTO dbo.roles_permisos_modulos (rol_id, permiso_modulo_id, fecha_asignacion)
    SELECT r.id, p.id, GETDATE()
    FROM dbo.roles r
    JOIN dbo.permisos_modulos p ON p.clave IN ('inicio', 'mis-archivos', 'tramites-notariales')
    WHERE LOWER(r.nombre) NOT LIKE '%admin%';

    PRINT 'Módulos heredados por rol inicializados.';
END
ELSE
    PRINT 'Los roles ya tienen módulos asignados.';
GO

PRINT '--- 2.3 Módulos propios por usuario ---';

/* Por qué: la regla es "cada usuario ve solo los módulos que se le dieron".
   Si el usuario tiene filas aquí, son EXACTAMENTE su menú (no se suma el rol).
   Si no tiene ninguna, hereda el rol. Esto permite bancopp = solo Primer Piso,
   bancosp = solo Segundo Piso, sin crear un rol por cada caso. */
IF OBJECT_ID('dbo.usuarios_permisos_modulos', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.usuarios_permisos_modulos (
        id                int IDENTITY(1,1) NOT NULL CONSTRAINT PK_usuarios_permisos_modulos PRIMARY KEY,
        usuario_id        int NOT NULL,
        permiso_modulo_id int NOT NULL,
        fecha_asignacion  datetime NOT NULL CONSTRAINT DF_usuarios_permisos_modulos_fecha DEFAULT (GETDATE()),
        CONSTRAINT FK_usuarios_permisos_modulos_usuarios FOREIGN KEY (usuario_id)
            REFERENCES dbo.usuarios (id_usuario) ON DELETE CASCADE,
        CONSTRAINT FK_usuarios_permisos_modulos_modulos FOREIGN KEY (permiso_modulo_id)
            REFERENCES dbo.permisos_modulos (id),
        CONSTRAINT UQ_usuarios_permisos_modulos UNIQUE (usuario_id, permiso_modulo_id)
    );
    PRINT 'Tabla usuarios_permisos_modulos creada.';
END
ELSE
    PRINT 'La tabla usuarios_permisos_modulos ya existe.';
GO

PRINT '--- 2.4 Requisitos documentales con vigencia ---';

/* Por qué: Trámites calcula vencimientos con estos dos datos.
   vigencia_dias: días que vale el documento desde su emisión.
   obligatorio: si su ausencia cuenta como faltante del expediente. */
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

/* Vigencias típicas, solo donde aún no están definidas. */
UPDATE dbo.documentos_requeridos_catalogo SET vigencia_dias = 365
WHERE vigencia_dias IS NULL AND LOWER(nombre) LIKE '%ine%';

UPDATE dbo.documentos_requeridos_catalogo SET vigencia_dias = 90
WHERE vigencia_dias IS NULL AND (LOWER(nombre) LIKE '%constancia%' OR LOWER(nombre) LIKE '%situación fiscal%');

UPDATE dbo.documentos_requeridos_catalogo SET vigencia_dias = 90
WHERE vigencia_dias IS NULL AND (LOWER(nombre) LIKE '%comprobante%' OR LOWER(nombre) LIKE '%domicilio%');

UPDATE dbo.documentos_requeridos_catalogo SET vigencia_dias = 1095
WHERE vigencia_dias IS NULL AND LOWER(nombre) LIKE '%certificado fiel%';
GO

PRINT '--- 2.5 Documentos de trámite con análisis y vencimiento ---';

/* Por qué: cada requisito de un expediente es una fila de documentos_tramites.
   archivo_id vincula el PDF subido, fecha_vencimiento permite avisar antes de que
   expire, estado_validacion y resultado_analisis guardan la revisión automática y
   hash_archivo (SHA-256) detecta el mismo documento subido dos veces. */
IF COL_LENGTH('dbo.documentos_tramites', 'archivo_id') IS NULL
BEGIN
    ALTER TABLE dbo.documentos_tramites ADD archivo_id int NULL;
    PRINT 'Columna documentos_tramites.archivo_id agregada.';
END
GO
IF COL_LENGTH('dbo.documentos_tramites', 'fecha_vencimiento') IS NULL
BEGIN
    ALTER TABLE dbo.documentos_tramites ADD fecha_vencimiento datetime NULL;
    PRINT 'Columna documentos_tramites.fecha_vencimiento agregada.';
END
GO
IF COL_LENGTH('dbo.documentos_tramites', 'estado_validacion') IS NULL
BEGIN
    ALTER TABLE dbo.documentos_tramites
        ADD estado_validacion varchar(20) NOT NULL
            CONSTRAINT DF_documentos_tramite_estado_validacion DEFAULT ('sin_analizar');
    PRINT 'Columna documentos_tramites.estado_validacion agregada.';
END
GO
IF COL_LENGTH('dbo.documentos_tramites', 'resultado_analisis') IS NULL
BEGIN
    ALTER TABLE dbo.documentos_tramites ADD resultado_analisis varchar(max) NULL;
    PRINT 'Columna documentos_tramites.resultado_analisis agregada.';
END
GO
IF COL_LENGTH('dbo.documentos_tramites', 'analizado_en') IS NULL
BEGIN
    ALTER TABLE dbo.documentos_tramites ADD analizado_en datetime NULL;
    PRINT 'Columna documentos_tramites.analizado_en agregada.';
END
GO
IF COL_LENGTH('dbo.documentos_tramites', 'analizado_por_usuario_id') IS NULL
BEGIN
    ALTER TABLE dbo.documentos_tramites ADD analizado_por_usuario_id int NULL;
    PRINT 'Columna documentos_tramites.analizado_por_usuario_id agregada.';
END
GO
IF COL_LENGTH('dbo.documentos_tramites', 'hash_archivo') IS NULL
BEGIN
    ALTER TABLE dbo.documentos_tramites ADD hash_archivo varchar(64) NULL;
    PRINT 'Columna documentos_tramites.hash_archivo agregada.';
END
GO

/* Índice del expediente: todos los documentos vivos de una carpeta. */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_documentos_tramite_carpeta' AND object_id = OBJECT_ID('dbo.documentos_tramites'))
BEGIN
    CREATE INDEX IX_documentos_tramite_carpeta
        ON dbo.documentos_tramites (carpeta_id, eliminada)
        INCLUDE (fecha_vencimiento, estado_validacion);
    PRINT 'Índice IX_documentos_tramite_carpeta creado.';
END
GO

/* Índice de vencimientos: tarjeta "Por vencer (30 días)" y próximos vencimientos. */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_documentos_tramite_vencimiento' AND object_id = OBJECT_ID('dbo.documentos_tramites'))
BEGIN
    CREATE INDEX IX_documentos_tramite_vencimiento
        ON dbo.documentos_tramites (fecha_vencimiento)
        INCLUDE (carpeta_id, estado_validacion);
    PRINT 'Índice IX_documentos_tramite_vencimiento creado.';
END
GO

/* Índice del hash: búsqueda de duplicados al subir. */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_documentos_tramite_hash' AND object_id = OBJECT_ID('dbo.documentos_tramites'))
BEGIN
    CREATE INDEX IX_documentos_tramite_hash ON dbo.documentos_tramites (hash_archivo);
    PRINT 'Índice IX_documentos_tramite_hash creado.';
END
GO

PRINT '--- 2.6 Entregas de notificaciones por canal ---';

/* Por qué: un aviso (subida, cambio o eliminación) puede salir por email, WhatsApp
   y web push a la vez. Cada intento por canal es una fila con su estado, intentos
   y error, para saber qué se entregó y poder reintentar.
   Relación: notificacion_id → notificaciones (cascada) y usuario_id → usuarios. */
IF OBJECT_ID('dbo.notificaciones_canales', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.notificaciones_canales (
        id_notificacion_canal int IDENTITY(1,1) NOT NULL CONSTRAINT PK_notificaciones_canales PRIMARY KEY,
        notificacion_id       int NOT NULL,
        usuario_id            int NOT NULL,
        canal                 varchar(20)  NOT NULL,
        destinatario          varchar(200) NULL,
        estado                varchar(20)  NOT NULL CONSTRAINT DF_notificaciones_canales_estado DEFAULT ('pendiente'),
        intentos              int          NOT NULL CONSTRAINT DF_notificaciones_canales_intentos DEFAULT (0),
        error                 varchar(500) NULL,
        fecha_creacion        datetime     NOT NULL CONSTRAINT DF_notificaciones_canales_fecha DEFAULT (GETDATE()),
        fecha_envio           datetime     NULL,
        CONSTRAINT FK_notificaciones_canales_notificaciones FOREIGN KEY (notificacion_id)
            REFERENCES dbo.notificaciones (id_notificaciones) ON DELETE CASCADE,
        CONSTRAINT FK_notificaciones_canales_usuarios FOREIGN KEY (usuario_id)
            REFERENCES dbo.usuarios (id_usuario)
    );
    CREATE INDEX IX_notificaciones_canales_usuario ON dbo.notificaciones_canales (usuario_id, fecha_creacion DESC);
    CREATE INDEX IX_notificaciones_canales_estado ON dbo.notificaciones_canales (estado, canal);
    PRINT 'Tabla notificaciones_canales creada.';
END
ELSE
    PRINT 'La tabla notificaciones_canales ya existe.';
GO

/* =====================================================================================
   PARTE 3 · DATOS INICIALES PARA PODER ENTRAR
   =====================================================================================
   Todo es condicional: si el registro ya existe no se duplica.
   Las contraseñas se guardan en el formato PBKDF2 del backend (100 000 iteraciones,
   sal aleatoria), no en texto plano.
   ===================================================================================== */

PRINT '--- 3.1 Niveles de acceso ---';

IF NOT EXISTS (SELECT 1 FROM dbo.niveles_acceso WHERE numero_nivel = 1)
    INSERT INTO dbo.niveles_acceso (nombre, numero_nivel, descripcion, activo, fecha_creacion, fecha_modificacion)
    VALUES ('Administrador', 1, 'Acceso total al sistema', 1, GETDATE(), GETDATE());

IF NOT EXISTS (SELECT 1 FROM dbo.niveles_acceso WHERE numero_nivel = 2)
    INSERT INTO dbo.niveles_acceso (nombre, numero_nivel, descripcion, activo, fecha_creacion, fecha_modificacion)
    VALUES ('Usuario', 2, 'Acceso operativo', 1, GETDATE(), GETDATE());

PRINT 'Niveles de acceso listos.';
GO

PRINT '--- 3.2 Roles ---';

IF NOT EXISTS (SELECT 1 FROM dbo.roles WHERE nombre = 'Administrador')
    INSERT INTO dbo.roles (nombre, nivel_acceso_id, descripcion, activo, fecha_creacion, fecha_modificacion)
    SELECT 'Administrador', id_nivel, 'Acceso total al sistema', 1, GETDATE(), GETDATE()
    FROM dbo.niveles_acceso WHERE numero_nivel = 1;

IF NOT EXISTS (SELECT 1 FROM dbo.roles WHERE nombre = 'Usuario')
    INSERT INTO dbo.roles (nombre, nivel_acceso_id, descripcion, activo, fecha_creacion, fecha_modificacion)
    SELECT 'Usuario', id_nivel, 'Acceso operativo', 1, GETDATE(), GETDATE()
    FROM dbo.niveles_acceso WHERE numero_nivel = 2;

PRINT 'Roles listos.';
GO

/* Módulos del rol: se asignan después de crear los roles y solo si el rol no tiene
   ninguno todavía. El administrador recibe todos; el usuario, el mínimo operativo. */
IF NOT EXISTS (SELECT 1 FROM dbo.roles_permisos_modulos)
BEGIN
    INSERT INTO dbo.roles_permisos_modulos (rol_id, permiso_modulo_id, fecha_asignacion)
    SELECT r.id, p.id, GETDATE()
    FROM dbo.roles r CROSS JOIN dbo.permisos_modulos p
    WHERE LOWER(r.nombre) LIKE '%admin%';

    INSERT INTO dbo.roles_permisos_modulos (rol_id, permiso_modulo_id, fecha_asignacion)
    SELECT r.id, p.id, GETDATE()
    FROM dbo.roles r
    JOIN dbo.permisos_modulos p ON p.clave IN ('inicio', 'mis-archivos', 'tramites-notariales')
    WHERE LOWER(r.nombre) NOT LIKE '%admin%';

    PRINT 'Módulos por rol asignados.';
END
GO

PRINT '--- 3.3 Usuarios de prueba ---';

/* Contraseñas (el sistema pedirá cambiarla a temporal porque su fecha es NULL):
   admin / Admin#2026        usuario / Usuario#2026      temporal / Temporal#2026
   notario / Notario#2026    bancopp / BancoPP#2026      bancosp / BancoSP#2026 */

DECLARE @rolAdmin int = (SELECT id FROM dbo.roles WHERE nombre = 'Administrador');
DECLARE @rolUsuario int = (SELECT id FROM dbo.roles WHERE nombre = 'Usuario');
DECLARE @nivelAdmin int = (SELECT id_nivel FROM dbo.niveles_acceso WHERE numero_nivel = 1);
DECLARE @nivelUsuario int = (SELECT id_nivel FROM dbo.niveles_acceso WHERE numero_nivel = 2);

/* Hashes PBKDF2-SHA256 (100 000 iteraciones) de las contraseñas de prueba. */
DECLARE @hashAdmin varchar(255) = 'PBKDF2$100000$joxvYAey/4mqI/u0oYLTGA==$zU45VNxpdeZ8nrF4+M9W+v5rJw0B04SJCxtIkvZtDaU=';
DECLARE @hashUsuario varchar(255) = 'PBKDF2$100000$bfZ+rYFuS063thamxhVKFw==$qQxXEprOssHZQhm2QWiGhRmL60uXL/3MfX4w2SVfYI0=';
DECLARE @hashTemporal varchar(255) = 'PBKDF2$100000$yzJKGHaIwmXYX4+qvn40Hg==$94MrCEThzPkBtRo25SpViFFL29CTqCXqdOOKd8U2ScU=';
DECLARE @hashNotario varchar(255) = 'PBKDF2$100000$dPxrs6rdxr7//zmDZBh4lA==$/TuBbWnuqeG3GNMzfaBDIhosk1mhnb3mgyr9YoQuZtI=';
DECLARE @hashBancoPP varchar(255) = 'PBKDF2$100000$SW/fbvWio0Hsp8SG+shd6A==$DW3fuP8ihhhhzaeZY4uQ/56kNjIBdcVk58OsZQOKAvQ=';
DECLARE @hashBancoSP varchar(255) = 'PBKDF2$100000$vtrxanaKI71PNhOQEkeHmQ==$AGS0ZYhW0UgjHSi+Sgcgt4FrNo0U0lTLc8L2UUravKQ=';

IF NOT EXISTS (SELECT 1 FROM dbo.usuarios WHERE nombre_usuario = 'admin')
    INSERT INTO dbo.usuarios (nombre_completo, correo_electronico, nombre_usuario, contrasena_hash, rol_id, nivel_acceso_id, telefono, avatar, activo, bloqueado, ultimo_acceso, fecha_ultimo_cambio_password, fecha_creacion, fecha_modificacion)
    VALUES ('Administrador FinDrive', 'admin@findrive.local', 'admin', @hashAdmin, @rolAdmin, @nivelAdmin, NULL, NULL, 1, 0, NULL, DATEADD(day, -10, GETDATE()), GETDATE(), GETDATE());

IF NOT EXISTS (SELECT 1 FROM dbo.usuarios WHERE nombre_usuario = 'usuario')
    INSERT INTO dbo.usuarios (nombre_completo, correo_electronico, nombre_usuario, contrasena_hash, rol_id, nivel_acceso_id, telefono, avatar, activo, bloqueado, ultimo_acceso, fecha_ultimo_cambio_password, fecha_creacion, fecha_modificacion)
    VALUES ('Usuario de Pruebas', 'usuario@findrive.local', 'usuario', @hashUsuario, @rolUsuario, @nivelUsuario, NULL, NULL, 1, 0, NULL, DATEADD(day, -10, GETDATE()), GETDATE(), GETDATE());

/* temporal: sin fecha de cambio de contraseña, el login la marca como vencida y
   obliga a cambiarla antes de entrar. */
IF NOT EXISTS (SELECT 1 FROM dbo.usuarios WHERE nombre_usuario = 'temporal')
    INSERT INTO dbo.usuarios (nombre_completo, correo_electronico, nombre_usuario, contrasena_hash, rol_id, nivel_acceso_id, telefono, avatar, activo, bloqueado, ultimo_acceso, fecha_ultimo_cambio_password, fecha_creacion, fecha_modificacion)
    VALUES ('Usuario Temporal', 'temporal@findrive.local', 'temporal', @hashTemporal, @rolUsuario, @nivelUsuario, NULL, NULL, 1, 0, NULL, NULL, GETDATE(), GETDATE());

IF NOT EXISTS (SELECT 1 FROM dbo.usuarios WHERE nombre_usuario = 'notario')
    INSERT INTO dbo.usuarios (nombre_completo, correo_electronico, nombre_usuario, contrasena_hash, rol_id, nivel_acceso_id, telefono, avatar, activo, bloqueado, ultimo_acceso, fecha_ultimo_cambio_password, fecha_creacion, fecha_modificacion)
    VALUES ('Notario Público', 'notario@findrive.local', 'notario', @hashNotario, @rolUsuario, @nivelUsuario, NULL, NULL, 1, 0, NULL, DATEADD(day, -10, GETDATE()), GETDATE(), GETDATE());

IF NOT EXISTS (SELECT 1 FROM dbo.usuarios WHERE nombre_usuario = 'bancopp')
    INSERT INTO dbo.usuarios (nombre_completo, correo_electronico, nombre_usuario, contrasena_hash, rol_id, nivel_acceso_id, telefono, avatar, activo, bloqueado, ultimo_acceso, fecha_ultimo_cambio_password, fecha_creacion, fecha_modificacion)
    VALUES ('Operador Banca Primer Piso', 'bancopp@findrive.local', 'bancopp', @hashBancoPP, @rolUsuario, @nivelUsuario, NULL, NULL, 1, 0, NULL, DATEADD(day, -10, GETDATE()), GETDATE(), GETDATE());

IF NOT EXISTS (SELECT 1 FROM dbo.usuarios WHERE nombre_usuario = 'bancosp')
    INSERT INTO dbo.usuarios (nombre_completo, correo_electronico, nombre_usuario, contrasena_hash, rol_id, nivel_acceso_id, telefono, avatar, activo, bloqueado, ultimo_acceso, fecha_ultimo_cambio_password, fecha_creacion, fecha_modificacion)
    VALUES ('Operador Banca Segundo Piso', 'bancosp@findrive.local', 'bancosp', @hashBancoSP, @rolUsuario, @nivelUsuario, NULL, NULL, 1, 0, NULL, DATEADD(day, -10, GETDATE()), GETDATE(), GETDATE());

PRINT 'Usuarios de prueba listos.';
GO

PRINT '--- 3.4 Módulos propios de los usuarios de ejemplo ---';

/* notario, bancopp y bancosp tienen módulos propios: eso define exactamente su menú. */
DECLARE @uNotario int = (SELECT id_usuario FROM dbo.usuarios WHERE nombre_usuario = 'notario');
DECLARE @uBancoPP int = (SELECT id_usuario FROM dbo.usuarios WHERE nombre_usuario = 'bancopp');
DECLARE @uBancoSP int = (SELECT id_usuario FROM dbo.usuarios WHERE nombre_usuario = 'bancosp');

INSERT INTO dbo.usuarios_permisos_modulos (usuario_id, permiso_modulo_id, fecha_asignacion)
SELECT @uNotario, p.id, GETDATE() FROM dbo.permisos_modulos p
WHERE p.clave IN ('inicio', 'tramites-notariales', 'mis-archivos', 'enviar-notificaciones')
  AND NOT EXISTS (SELECT 1 FROM dbo.usuarios_permisos_modulos x WHERE x.usuario_id = @uNotario AND x.permiso_modulo_id = p.id);

INSERT INTO dbo.usuarios_permisos_modulos (usuario_id, permiso_modulo_id, fecha_asignacion)
SELECT @uBancoPP, p.id, GETDATE() FROM dbo.permisos_modulos p
WHERE p.clave IN ('inicio', 'banco', 'banca-primer-piso')
  AND NOT EXISTS (SELECT 1 FROM dbo.usuarios_permisos_modulos x WHERE x.usuario_id = @uBancoPP AND x.permiso_modulo_id = p.id);

INSERT INTO dbo.usuarios_permisos_modulos (usuario_id, permiso_modulo_id, fecha_asignacion)
SELECT @uBancoSP, p.id, GETDATE() FROM dbo.permisos_modulos p
WHERE p.clave IN ('inicio', 'banca-segundo-piso')
  AND NOT EXISTS (SELECT 1 FROM dbo.usuarios_permisos_modulos x WHERE x.usuario_id = @uBancoSP AND x.permiso_modulo_id = p.id);

PRINT 'Módulos por usuario asignados.';
GO

PRINT '--- 3.5 Catálogo de requisitos documentales ---';

/* Checklist que usa Trámites: qué pide cada tipo de persona y cada cuánto vence. */
DECLARE @requisitos TABLE (nombre varchar(200), tipo varchar(10), campo varchar(20), ph varchar(200), orden int, vig int);
INSERT INTO @requisitos (nombre, tipo, campo, ph, orden, vig) VALUES
    ('Acta constitutiva',                          'moral',  'archivo', NULL,                1, NULL),
    ('Constancia de situación fiscal de la empresa','moral',  'archivo', NULL,                2, NULL),
    ('Poder notarial del representante',           'moral',  'archivo', NULL,                3, NULL),
    ('Comprobante de domicilio fiscal',            'moral',  'archivo', NULL,                4, 90),
    ('INE del representante legal',                'moral',  'archivo', NULL,                5, 365),
    ('INE del socio',                              'moral',  'archivo', NULL,                6, 365),
    ('Certificado fiel',                           'moral',  'archivo', NULL,                7, 1095),
    ('Constancia de socios',                       'moral',  'archivo', NULL,                8, 90),
    ('Teléfono de la empresa',                     'moral',  'texto',   '10 dígitos',        9, NULL),
    ('Identificación oficial (INE)',               'fisica', 'archivo', NULL,                1, 365),
    ('Comprobante de domicilio',                   'fisica', 'archivo', NULL,                2, 90),
    ('Certificado fiel',                           'fisica', 'archivo', NULL,                3, 1095),
    ('Teléfono de contacto',                       'fisica', 'texto',   '10 dígitos',        4, NULL),
    ('Correo electrónico de contacto',             'fisica', 'texto',   'nombre@correo.com', 5, NULL);

INSERT INTO dbo.documentos_requeridos_catalogo (nombre, tipo_persona, tipo_campo, placeholder, orden, activo, vigencia_dias, obligatorio)
SELECT r.nombre, r.tipo, r.campo, r.ph, r.orden, 1, r.vig, 1
FROM @requisitos r
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.documentos_requeridos_catalogo d
    WHERE d.nombre = r.nombre AND d.tipo_persona = r.tipo);

/* Si el requisito ya existía con otra vigencia u orden, se alinea con el checklist. */
UPDATE d
SET d.orden = r.orden,
    d.vigencia_dias = r.vig,
    d.tipo_campo = r.campo,
    d.placeholder = r.ph,
    d.activo = 1
FROM dbo.documentos_requeridos_catalogo d
JOIN @requisitos r ON r.nombre = d.nombre AND r.tipo = d.tipo_persona;

/* Requisitos que ya no forman parte del checklist. */
UPDATE dbo.documentos_requeridos_catalogo
SET activo = 0
WHERE nombre NOT IN (SELECT nombre FROM @requisitos)
  AND tipo_persona IN ('moral', 'fisica');

PRINT 'Catálogo de requisitos listo.';
GO

PRINT '--- 3.6 Expedientes de ejemplo ---';

/* Dos expedientes para que Control de Expedientes tenga qué mostrar:
   - Moral: 3 de 9 requisitos, un documento vencido y uno por vencer.
   - Física: 2 de 5 requisitos (correo y teléfono).
   Los documentos "present" no traen archivo físico: se muestran como entregados y
   se pueden reemplazar subiendo el PDF real desde la pantalla del expediente. */
DECLARE @propietario int = (SELECT id_usuario FROM dbo.usuarios WHERE nombre_usuario = 'admin');
DECLARE @carpetaMoral int, @carpetaFisica int;

IF NOT EXISTS (SELECT 1 FROM dbo.carpetas WHERE nombre = 'Expediente Persona Moral — FinDrive Summa')
BEGIN
    INSERT INTO dbo.carpetas (nombre, usuario_propietario_id, carpeta_padre_id, modulo_origen, tipo_persona, tamano_total, eliminada, activo, fecha_creacion, fecha_modificacion)
    VALUES ('Expediente Persona Moral — FinDrive Summa', @propietario, NULL, 'tramites_notariales', 'moral', 0, 0, 1, DATEADD(day, -20, GETDATE()), DATEADD(day, -1, GETDATE()));
    SET @carpetaMoral = SCOPE_IDENTITY();

    INSERT INTO dbo.documentos_tramites
        (carpeta_id, documento_requerido_id, status, valor_texto, nombre_archivo_original, tamano_archivo, tipo_mime,
         contenedor_azure, ruta_blob_azure, ruta_azure, eliminada, fecha_subida, subido_por_usuario_id,
         fecha_creacion, fecha_modificacion, estado_validacion, fecha_vencimiento)
    SELECT @carpetaMoral, d.id_documentosrequeridos, v.status, v.valor, v.archivo, v.tamano, v.mime,
           '' , NULL, NULL, 0, GETDATE(), @propietario,
           GETDATE(), GETDATE(), v.estado, v.vence
    FROM (VALUES
        ('Acta constitutiva',                           'present', CAST(NULL AS varchar(500)), 'Acta constitutiva.pdf',                         200, 'application/pdf', 'valido',       CAST(NULL AS datetime)),
        ('INE del representante legal',                 'present', NULL,                       'INE del representante legal.pdf',               200, 'application/pdf', 'valido',       DATEADD(day, 20, CAST(GETDATE() AS date))),
        ('Constancia de situación fiscal de la empresa','present', NULL,                       'Escritura 2024.pdf',                            200, 'application/pdf', 'observado',    DATEADD(day, -10, CAST(GETDATE() AS date)))
    ) v(nombre, status, valor, archivo, tamano, mime, estado, vence)
    JOIN dbo.documentos_requeridos_catalogo d ON d.nombre = v.nombre AND d.tipo_persona = 'moral';

    PRINT 'Expediente Persona Moral creado.';
END
ELSE
    PRINT 'El Expediente Persona Moral ya existe.';

IF NOT EXISTS (SELECT 1 FROM dbo.carpetas WHERE nombre = 'Expediente Persona Física — Jovani Castro')
BEGIN
    INSERT INTO dbo.carpetas (nombre, usuario_propietario_id, carpeta_padre_id, modulo_origen, tipo_persona, tamano_total, eliminada, activo, fecha_creacion, fecha_modificacion)
    VALUES ('Expediente Persona Física — Jovani Castro', @propietario, NULL, 'tramites_notariales', 'fisica', 0, 0, 1, DATEADD(day, -15, GETDATE()), DATEADD(day, -1, GETDATE()));
    SET @carpetaFisica = SCOPE_IDENTITY();

    INSERT INTO dbo.documentos_tramites
        (carpeta_id, documento_requerido_id, status, valor_texto, nombre_archivo_original, tamano_archivo, tipo_mime,
         contenedor_azure, ruta_blob_azure, ruta_azure, eliminada, fecha_subida, subido_por_usuario_id,
         fecha_creacion, fecha_modificacion, estado_validacion, fecha_vencimiento)
    SELECT @carpetaFisica, d.id_documentosrequeridos, v.status, v.valor, v.archivo, v.tamano, v.mime,
           '' , NULL, NULL, 0, GETDATE(), @propietario,
           GETDATE(), GETDATE(), v.estado, v.vence
    FROM (VALUES
        ('Identificación oficial (INE)',   'present', CAST(NULL AS varchar(500)), 'Identificación oficial (INE).pdf', 200, 'application/pdf', 'valido',       DATEADD(day, 300, CAST(GETDATE() AS date))),
        ('Comprobante de domicilio',       'missing', NULL,                     NULL,                                0, NULL,              'sin_analizar', NULL),
        ('Certificado fiel',               'missing', NULL,                     NULL,                                0, NULL,              'sin_analizar', NULL),
        ('Teléfono de contacto',           'present', '5512345678',             NULL,                                0, NULL,              'valido',       NULL),
        ('Correo electrónico de contacto', 'present', 'jovani@findrive.mx',     NULL,                                0, NULL,              'valido',       NULL)
    ) v(nombre, status, valor, archivo, tamano, mime, estado, vence)
    JOIN dbo.documentos_requeridos_catalogo d ON d.nombre = v.nombre AND d.tipo_persona = 'fisica';

    PRINT 'Expediente Persona Física creado.';
END
ELSE
    PRINT 'El Expediente Persona Física ya existe.';
GO

/* =====================================================================================
   PARTE 4 · VERIFICACIÓN FINAL
   =====================================================================================
   Lo esperado:
   - tablas_mejoras: 2 (usuarios_permisos_modulos y notificaciones_canales)
   - modulos: 13
   - columnas_nuevas_documentos: 7
   - usuarios_sembrados: 6
   - expedientes: 2
   ===================================================================================== */
PRINT '--- 4. Verificación ---';

SELECT COUNT(*) AS tablas_mejoras
FROM sys.tables
WHERE name IN ('usuarios_permisos_modulos', 'notificaciones_canales');

SELECT COUNT(*) AS modulos FROM dbo.permisos_modulos;

SELECT COUNT(*) AS columnas_nuevas_documentos
FROM sys.columns
WHERE object_id = OBJECT_ID('dbo.documentos_tramites')
  AND name IN ('archivo_id', 'fecha_vencimiento', 'estado_validacion', 'resultado_analisis',
               'analizado_en', 'analizado_por_usuario_id', 'hash_archivo');

SELECT COUNT(*) AS usuarios_sembrados
FROM dbo.usuarios
WHERE nombre_usuario IN ('admin', 'usuario', 'temporal', 'notario', 'bancopp', 'bancosp');

SELECT COUNT(*) AS expedientes
FROM dbo.carpetas
WHERE modulo_origen = 'tramites_notariales'
  AND nombre LIKE 'Expediente Persona %';

SELECT c.nombre AS expediente, v.total_documentos, v.documentos_completos,
       v.documentos_pendientes, v.porcentaje_progreso
FROM dbo.v_progreso_carpeta v
JOIN dbo.carpetas c ON c.id = v.carpeta_id;

PRINT 'Base FinDrive lista. Usuarios: admin/Admin#2026, usuario/Usuario#2026, temporal/Temporal#2026, notario/Notario#2026, bancopp/BancoPP#2026, bancosp/BancoSP#2026.';
GO

/* -------------------------------------------------------------------------------------
   DESPUÉS DE EJECUTAR
   1. En appsettings.json del backend:
        "ConnectionStrings": { "DefaultConnection": "Server=localhost;Database=findrivesumma;Trusted_Connection=True;TrustServerCertificate=True;" }
      y en "Database": { "Proveedor": "SqlServer" }
   2. dotnet run en la carpeta del backend.
   3. npm start en el frontend con REACT_APP_API_URL apuntando a la API.
   4. Entrar con admin / Admin#2026.

   NOTA: el script no crea archivos PDF físicos. Los documentos marcados como
   entregados en los expedientes de ejemplo existen como registro, y al abrirlos
   pedirán el archivo real; puedes subirlo desde la pantalla del expediente.
   ------------------------------------------------------------------------------------- */


/* =====================================================================================
   22. PERMISOS GRANULARES DE ARCHIVOS Y CARPETAS (2026-12-07)
   Se agregan al final para que funcionen sobre bases ya existentes y sobre esta
   instalación nueva. Permiso efectivo = compartición ∩ rol ∩ nivel de acceso.
   ===================================================================================== */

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


/* =====================================================================================
   23. DOBLE FACTOR TOTP (2026-12-14)
   Google Authenticator / Microsoft Authenticator. Compatible con bases existentes.
   ===================================================================================== */

IF COL_LENGTH('dbo.usuarios', 'totp_secret') IS NULL
    ALTER TABLE [dbo].[usuarios] ADD [totp_secret] [nvarchar](64) NULL;
GO
IF COL_LENGTH('dbo.usuarios', 'totp_habilitado') IS NULL
    ALTER TABLE [dbo].[usuarios] ADD [totp_habilitado] [bit] NOT NULL
        CONSTRAINT [DF_usuarios_totp_habilitado] DEFAULT ((0));
GO
IF COL_LENGTH('dbo.usuarios', 'totp_verificado_en') IS NULL
    ALTER TABLE [dbo].[usuarios] ADD [totp_verificado_en] [datetime] NULL;

IF COL_LENGTH('dbo.usuarios', 'totp_obligatorio') IS NULL
    ALTER TABLE [dbo].[usuarios] ADD [totp_obligatorio] [bit] NOT NULL
        CONSTRAINT [DF_usuarios_totp_obligatorio] DEFAULT ((0));

UPDATE [dbo].[usuarios] SET [totp_obligatorio] = 1
WHERE [ultimo_acceso] IS NULL AND [totp_habilitado] = 0;
GO

SELECT COUNT(*) AS columnas_totp
FROM sys.columns
WHERE object_id = OBJECT_ID('dbo.usuarios')
  AND name IN ('totp_secret', 'totp_habilitado', 'totp_verificado_en', 'totp_obligatorio');
GO
