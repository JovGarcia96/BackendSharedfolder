/* =====================================================================================
   FinDrive · Summa — Catálogo de documentos del expediente (07/12/2026)
   -------------------------------------------------------------------------------------
   Qué hace:
     · Renombra los requisitos existentes que cambiaron de nombre (sin perder los
       documentos ya registrados, porque conserva el mismo id).
     · Inserta los requisitos nuevos de persona moral y física.
     · Ajusta el orden y la vigencia de cada requisito:
         - Comprobante de domicilio (fiscal) .... 90 días (3 meses)
         - Constancia de socios .................. 90 días (3 meses)
         - INE / Identificación oficial .......... 365 días (el OCR puede ajustarlo)
         - Certificado fiel ...................... 1095 días (3 años)
     · Marca como inactivos los requisitos que ya no se usan.

   Es idempotente: se puede ejecutar varias veces.
   Base: SQL Server. Ejecutar sobre la base de FinDrive Summa.
   ===================================================================================== */
SET NOCOUNT ON;
GO

PRINT '--- Renombrando requisitos existentes ---';

IF EXISTS (SELECT 1 FROM dbo.documentos_requeridos_catalogo WHERE nombre = 'Identificación oficial del representante')
   AND NOT EXISTS (SELECT 1 FROM dbo.documentos_requeridos_catalogo WHERE nombre = 'INE del representante legal')
BEGIN
    UPDATE dbo.documentos_requeridos_catalogo
    SET nombre = 'INE del representante legal', vigencia_dias = 365, orden = 5
    WHERE nombre = 'Identificación oficial del representante';
    PRINT '  Identificación oficial del representante → INE del representante legal';
END
GO

IF EXISTS (SELECT 1 FROM dbo.documentos_requeridos_catalogo WHERE nombre = 'Constancia de situación fiscal')
   AND NOT EXISTS (SELECT 1 FROM dbo.documentos_requeridos_catalogo WHERE nombre = 'Constancia de situación fiscal de la empresa')
BEGIN
    UPDATE dbo.documentos_requeridos_catalogo
    SET nombre = 'Constancia de situación fiscal de la empresa', orden = 2
    WHERE nombre = 'Constancia de situación fiscal';
    PRINT '  Constancia de situación fiscal → Constancia de situación fiscal de la empresa';
END
GO

PRINT '--- Insertando requisitos nuevos ---';

DECLARE @requisitos TABLE (nombre varchar(200), tipo varchar(10), campo varchar(20), ph varchar(200), orden int, vig int);
INSERT INTO @requisitos (nombre, tipo, campo, ph, orden, vig) VALUES
    ('Acta constitutiva',                           'moral',  'archivo', NULL,                1, NULL),
    ('Constancia de situación fiscal de la empresa','moral',  'archivo', NULL,                2, NULL),
    ('Poder notarial del representante',            'moral',  'archivo', NULL,                3, NULL),
    ('Comprobante de domicilio fiscal',             'moral',  'archivo', NULL,                4, 90),
    ('INE del representante legal',                 'moral',  'archivo', NULL,                5, 365),
    ('INE del socio',                               'moral',  'archivo', NULL,                6, 365),
    ('Certificado fiel',                            'moral',  'archivo', NULL,                7, 1095),
    ('Constancia de socios',                        'moral',  'archivo', NULL,                8, 90),
    ('Teléfono de la empresa',                      'moral',  'texto',   '10 dígitos',        9, NULL),
    ('Identificación oficial (INE)',                'fisica', 'archivo', NULL,                1, 365),
    ('Comprobante de domicilio',                    'fisica', 'archivo', NULL,                2, 90),
    ('Certificado fiel',                            'fisica', 'archivo', NULL,                3, 1095),
    ('Teléfono de contacto',                        'fisica', 'texto',   '10 dígitos',        4, NULL),
    ('Correo electrónico de contacto',              'fisica', 'texto',   'nombre@correo.com', 5, NULL);

INSERT INTO dbo.documentos_requeridos_catalogo (nombre, tipo_persona, tipo_campo, placeholder, orden, activo, vigencia_dias, obligatorio)
SELECT r.nombre, r.tipo, r.campo, r.ph, r.orden, 1, r.vig, 1
FROM @requisitos r
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.documentos_requeridos_catalogo d
    WHERE d.nombre = r.nombre AND d.tipo_persona = r.tipo);

PRINT '--- Ajustando orden, vigencia y tipo de campo ---';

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

PRINT 'Catálogo de documentos actualizado.';
GO

/* =====================================================================================
   Reglas que aplica la API con este catálogo:
     · Teléfono: exactamente 10 dígitos (solo números).
     · Correo: formato válido (texto@dominio.ext).
     · Comprobante de domicilio: vence a los 3 meses de la fecha de emisión (OCR).
     · INE / identificación: el vencimiento se toma de la fecha impresa (OCR).
     · Certificado fiel: 3 años.
     · Si el documento queda vencido, la API responde `vencido = true` y la
       interfaz muestra el modal "Documento vencido".
   ===================================================================================== */
