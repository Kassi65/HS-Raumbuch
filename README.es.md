[English](README.md) · [Deutsch](README.de.md) · **Español** · [Français](README.fr.md)

# HS-Raumbuch

HS-Raumbuch es un libro de salas gratuito y de código abierto para proyectos de construcción. Todos los datos de las salas están en un solo lugar y todo el equipo trabaja en ellos a la vez en el navegador: desde el primer programa de necesidades hasta la recepción en obra.

La idea no es nueva: el primer libro de salas de HubeSoft.de se creó en 2003 como programa de Windows en Visual Basic 6. HS-Raumbuch continúa aquella experiencia, pero se desarrolló por completo de nuevo en 2026: como aplicación web para todo el equipo.

<p>
  <img src="docs/screenshot-es-hell.png" alt="Sala con pestañas por especialidad en apariencia clara" width="49%">
  <img src="docs/screenshot-es-dunkel.png" alt="Lista de salas en apariencia oscura" width="49%">
</p>

## Para qué sirve

El programa se centra en el **proyecto básico, el proyecto de ejecución y la obra**. Está pensado para estudios de arquitectura e ingeniería, especialistas, direcciones de obra y promotores que hasta ahora mantienen los datos de las salas en muchas listas de Excel.

- **Proyecto básico:** definir los requisitos, crear salas, controlar superficies y marco de costes
- **Proyecto de ejecución:** describir acabados, puertas, ventanas e instalaciones de cada sala, calcular mediciones y costes
- **Obra:** seguir estado y plazos, registrar defectos, recepcionar oficios

También incluye fechas de mantenimiento. HS-Raumbuch no es un sistema completo de gestión de inmuebles.

## Puntos fuertes

- **Funciona en el navegador.** No se instala nada en los puestos de trabajo. La oficina y la obra usan la misma aplicación web, en PC, tableta o teléfono.
- **Hecho para muchos usuarios a la vez.** Todo el equipo trabaja en el mismo proyecto con cuentas y permisos propios. Los cambios de otros aparecen al instante. Si dos personas cambian lo mismo, usted elige qué vale; nada se sobrescribe sin avisar.
- **Una sola fuente para todos.** Cada dato se introduce una vez. Las mediciones, los costes y los informes se obtienen de él y siempre coinciden.
- **Cada sala en 3D.** Las paredes, ventanas, puertas y radiadores se dibujan directamente a partir de los datos de la sala. Se puede girar, ampliar y desplazar en el navegador, sin programa CAD ni complementos. Con un modelo IFC se ve además el edificio completo con sus salas.
- **Sus datos se quedan en su casa.** El programa funciona en un ordenador Windows propio de la red, sin nube, sin suscripción y sin límite de usuarios.
- **Instalación rápida.** Basta un instalador. No hacen falta servidor de bases de datos, IIS ni .NET; los puestos solo necesitan un navegador.
- **Todo queda registrado.** El historial muestra quién cambió qué y cuándo, con el valor anterior y el nuevo.
- **Cuatro idiomas y accesible.** Alemán, inglés, español y francés; cada persona usa su idioma en el mismo proyecto. Manejo completo con el teclado y apariencia clara, oscura y de contraste.

## Vistas 3D

Ambas vistas funcionan en el navegador y se generan a partir de los datos de las salas y del archivo IFC. Las imágenes muestran el proyecto de ejemplo con un edificio inventado.

<table>
  <tr>
    <td width="50%" valign="top"><a href="src/HSRaumbuch.Web/wwwroot/handbuch/es/raum-3d.png"><img src="src/HSRaumbuch.Web/wwwroot/handbuch/es/raum-3d.png" alt="Sala en 3D con medidas, ventanas, puerta y radiador"></a><br>Una sala, dibujada a partir de sus paredes, ventanas, puertas y radiadores</td>
    <td width="50%" valign="top"><a href="docs/modell-es-deckend.png"><img src="docs/modell-es-deckend.png" alt="Edificio completo en 3D con elementos opacos"></a><br>El edificio completo de un archivo IFC</td>
  </tr>
  <tr>
    <td width="50%" valign="top"><a href="docs/modell-es-durchsichtig.png"><img src="docs/modell-es-durchsichtig.png" alt="Edificio transparente con sus salas y una puerta resaltada"></a><br>Las salas dentro del edificio; la puerta naranja está en el libro de salas, pero falta en el modelo</td>
    <td width="50%" valign="top"><a href="docs/modell-es-geschoss.png"><img src="docs/modell-es-geschoss.png" alt="Planta baja del edificio con una sala seleccionada"></a><br>Una sola planta con una sala seleccionada</td>
  </tr>
</table>

## Funciones

**Salas y elementos**
- Proyecto → edificio → planta → zona → sala, con búsqueda y árbol de salas
- Arquitectura, paredes, ventanas con protección solar, puertas con control de acceso, composición de suelos y techos con colores
- Calefacción, refrigeración, ventilación, radiadores, aparatos sanitarios, conexiones de instalaciones, desagües
- Luminarias, conexiones eléctricas y de datos, detectores de incendio
- Protección contra incendios, acústica y térmica, accesibilidad, higiene, agua potable
- Muebles, aparatos y equipamiento de laboratorio
- Volúmenes, superficies de pared, rodapiés y caudales de aire siempre calculados
- Vista 3D de cada sala para girar y ampliar, según el contorno importado o calculada a partir de las paredes
- Vista del edificio completo a partir de un archivo IFC: mostrar plantas por separado, hacer clic en una sala y abrir sus datos
- Ver diferencias: las puertas y ventanas que están en el libro de salas pero faltan en el modelo IFC se resaltan y aparecen en una lista
- Datos de salas de vuelta al modelo: copia del archivo IFC cuyas salas llevan los datos del libro de salas como propiedades; el resto no cambia
- Escaleras, patinillos y atrios que abarcan varias plantas: requisitos, evacuación de humos y equipamiento común una vez para toda la unidad, superficies y elementos por planta
- Identificador de referencia y código de clasificación para edificios, salas y elementos, también con Excel y en IFC
- Características propias de salas, por ejemplo según exija el cliente: texto, número, sí/no o selección, con objetivo en el tipo de sala, en listados, Excel e IFC
- Duplicar salas, tomar valores de otras salas, adjuntar planos y fotos

**Requisitos y costes**
- Tipos de sala con requisitos, objetivos propios por sala, comparación entre previsto y real (cumplido, desviación, pendiente), creación de las salas que faltan con un clic
- Superficies según la norma alemana DIN 277
- Marco de costes a partir de los requisitos y cálculo a partir de mediciones y precios, estructurados según DIN 276
- Lista de precios central y precios propios de cada proyecto, lista de precios que faltan
- Mediciones por oficio para Excel como base de licitaciones
- Licitación con GAEB DA XML 3.3 y 3.4 (formato de intercambio alemán): exportar la descripción de prestaciones (X81), la estimación de costes (X82) y la solicitud de ofertas (X83), importar ofertas (X84) y adoptar precios

**Evolución del proyecto**
- Guardar y comparar estados del proyecto, con gráfico y diferencias de mediciones y costes
- Todos los cambios de cualquier periodo, filtrados por persona y clase

**Obra**
- Estado por sala y oficio, plazos en diagrama de barras, aviso de retrasos
- Listas de control, defectos con fotos, plazos y empresas, también en tableta
- Recepción con acta y espacio para firmas, lista de control también para imprimir

**Mantenimiento**
- Fechas de mantenimiento y purga por vencimiento, varias marcadas como realizadas a la vez

**Listados, importación y exportación**
- Listados de todas las salas con filtros, orden, vistas guardadas y cambio conjunto
- Importación con vista previa: plantilla de Excel, listas propias (Excel, CSV), planos CAD (DXF), modelos de edificio (IFC), datos de radiadores según VDI 3805 parte 6
- Exportación: fichas de sala (PDF, Word), mediciones, listas de características, seguridad, Excel, CSV, JSON, GAEB e IFC 4

**Administración y seguridad**
- Funciones por proyecto: lectura, planificación (por especialidad), dirección de obra y administración; permiso propio para los costes
- Catálogos adaptables en cuatro idiomas
- Conexión cifrada con certificado generado o propio
- Copia de seguridad diaria y antes de cada actualización

## Comparación con la directriz VDI 6070

Existe una directriz alemana propia para los libros de salas: [VDI 6070 parte 1 «Raumbuch – Allgemeine Anforderungen und Grundlagen» (requisitos generales y fundamentos)](https://www.vdi.de/en/home/vdi-standards/details/vdi-6070-blatt-1-raumbuch-allgemeine-anforderungen-und-grundlagen), edición de junio de 2024. Describe los fundamentos, una estructura y los contenidos para las fases de concepción, planificación, construcción y operación y uso. Las partes 2 a 5, sobre cada fase, aún estaban en preparación cuando se publicó.

| Tema de la directriz | HS-Raumbuch | Estado |
|---|---|---|
| Forma: hoja impresa, tabla, base de datos con interfaces abiertas o parte de un modelo BIM | Base de datos con interfaz web; intercambio por IFC, Excel, CSV y JSON; fichas de sala en PDF y Word. Los datos se pueden escribir en una copia del modelo IFC, pero no directamente en un programa CAD | sí |
| Datos de las salas de todos los oficios | Arquitectura, climatización, electricidad/TI, protección, higiene y equipamiento de cada sala | sí |
| Concepción | Requisitos, tipos de sala, comparación entre previsto y real, marco de costes | sí |
| Planificación | Elementos e instalaciones de cada sala, mediciones, costes, comparación de estados del proyecto | sí |
| Construcción | Estado, plazos, listas de control, defectos y recepción por sala y oficio | sí |
| Operación y uso | Fechas de mantenimiento y purga, sin gestión completa del inmueble | en parte |
| Datos legibles por máquina, relación con IFC (DIN EN ISO 16739-1) | IFC 4 con salas, tipos de sala, objetivos, equipamiento, puertas, ventanas, características y mediciones; geometría 3D solo en salas procedentes de un modelo IFC | en parte |
| Plantillas para hojas impresas | Fichas de sala propias, no las plantillas de la directriz | en parte |
| Estructura y atributos estructurales | Estructura fija del proyecto a la sala; lista de características orientada a ella, no comparada en detalle | en parte |
| Identificadores de referencia | Un identificador por edificio, planta, zona, sala y elemento, único en el proyecto. El proyecto define su estructura; las reglas de la directriz no están incorporadas | en parte |
| Clasificación (DIN EN ISO 12006) | Código de un sistema a elegir por edificio, planta, zona, unidad de salas, sala, tipo de sala y elemento, en IFC como referencia de clasificación. No se incluye ningún sistema y los códigos no se comprueban | en parte |

La base es la [parte de la directriz accesible al público](https://www.vdi.de/fileadmin/pages/vdi_de/redakteure/richtlinien/inhaltsverzeichnisse/3542162.pdf), con índice, introducción y ámbito de aplicación. No se ha evaluado el texto completo. La comparación es una valoración propia, no una comprobación ni una garantía de conformidad.

Otras reglas en las que se orienta HS-Raumbuch: DIN 276 (estructura de costes), DIN 277 (tipos de superficie) y VDI 3805 parte 6 (lectura de datos de radiadores).

## Límites

- Guarde antes los archivos DWG como DXF y los `.xls` antiguos como `.xlsx`
- La vista del modelo es solo de consulta: los elementos no se pueden editar y los modelos guardados no se incluyen en la copia de seguridad
- El archivo IFC contiene salas con tipo, objetivos y equipamiento, puertas y ventanas con características y mediciones. Solo las salas importadas de un modelo IFC tienen geometría 3D
- Las características propias solo existen para salas, no para puertas, ventanas ni equipamiento
- GAEB solo para la licitación: sin pedidos, modificaciones, facturación, cuadros comparativos ni formatos antiguos (GAEB 90, GAEB 2000). Los archivos se comprueban con los esquemas de GAEB, pero la interfaz no está certificada
- Se necesita conexión con el servidor para trabajar
- La estructura se *orienta* a VDI 6070, DIN 276 y DIN 277. No se ha comprobado ni se garantiza la conformidad.

## Manual

El manual explica la instalación, el certificado y todas las pantallas: **[Manual.es.pdf](docs/Manual.es.pdf)**. También está integrado en el programa: el botón **?** abre el capítulo de la página actual.

## Instalación

Requisito: Windows 10/11 o Windows Server 2019 o posterior (64 bits) en **un** equipo de la red. Los demás puestos solo necesitan un navegador actual.

| Archivo | Descripción |
|---|---|
| `HS-Raumbuch_Setup.exe` | Instalador (recomendado). Configura un servicio de Windows y, si lo desea, la regla del firewall. Requiere derechos de administrador. |
| `HS-Raumbuch.zip` | Versión portátil para probar: descomprima e inicie `HS-Raumbuch.exe /data:C:\Carpeta /demo`. Se crea un proyecto de ejemplo; la contraseña aparece en la ventana. |

Tras la instalación, abra <https://localhost:5443> en el servidor y cree la cuenta de administrador. Los demás usan después `https://<nombre del servidor>:5443`.

> **Advertencia de certificado:** El programa crea su propio certificado, que los navegadores no conocen. El manual describe cuatro formas de eliminar el aviso, desde instalarlo en los dispositivos hasta un certificado comprado. El [ReadMe](ReadMe.es.txt) contiene una versión breve.
>
> **Nota sobre SmartScreen:** El programa y el instalador no están firmados digitalmente. Windows puede mostrar «Windows protegió su PC». Elija *Más información › Ejecutar de todas formas*.

## Compilar

Se necesita [.NET SDK 10](https://dotnet.microsoft.com/download) y, para el instalador, [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`winget install JRSoftware.InnoSetup --scope user`). Las pruebas usan Microsoft Edge.

```powershell
.\build.ps1        # Pruebas, programa, ZIP e instalador → dist\
```

## Licencia

HS-Raumbuch se publica bajo la [licencia MIT](LICENSE.txt) – © 2026 [HubeSoft](https://hubesoft.de). Licencias de los componentes incluidos: [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).
