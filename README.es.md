[English](README.md) · [Deutsch](README.de.md) · **Español** · [Français](README.fr.md)

# HS-Raumbuch

HS-Raumbuch es un libro de salas gratuito y de código abierto para proyectos de construcción. Todos los datos de las salas están en un solo lugar y todo el equipo trabaja en ellos a la vez en el navegador: desde el primer programa de necesidades hasta la recepción en obra.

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

- **Una sola fuente para todos.** Cada dato se introduce una vez. Las mediciones, los costes y los informes se obtienen de él y siempre coinciden.
- **Trabajo en equipo de verdad.** Los cambios de otros aparecen al instante. Si dos personas cambian lo mismo, usted elige qué vale; nada se sobrescribe sin avisar.
- **Sus datos se quedan en su casa.** El programa funciona en un ordenador Windows propio de la red, sin nube, sin suscripción y sin límite de usuarios.
- **Instalación rápida.** Basta un instalador. No hacen falta servidor de bases de datos, IIS ni .NET; los puestos solo necesitan un navegador.
- **Todo queda registrado.** El historial muestra quién cambió qué y cuándo, con el valor anterior y el nuevo.
- **Cuatro idiomas y accesible.** Alemán, inglés, español y francés; cada persona usa su idioma en el mismo proyecto. Manejo completo con el teclado y apariencia clara, oscura y de contraste.

## Funciones

**Salas y elementos**
- Proyecto → edificio → planta → zona → sala, con búsqueda y árbol de salas
- Arquitectura, paredes, ventanas con protección solar, puertas con control de acceso, composición de suelos y techos con colores
- Calefacción, refrigeración, ventilación, radiadores, aparatos sanitarios, conexiones de instalaciones, desagües
- Luminarias, conexiones eléctricas y de datos, detectores de incendio
- Protección contra incendios, acústica y térmica, accesibilidad, higiene, agua potable
- Muebles, aparatos y equipamiento de laboratorio
- Volúmenes, superficies de pared, rodapiés y caudales de aire siempre calculados
- Duplicar salas, tomar valores de otras salas, adjuntar planos y fotos

**Requisitos y costes**
- Tipos de sala con requisitos, comparación entre previsto y real, creación de las salas que faltan con un clic
- Superficies según la norma alemana DIN 277
- Marco de costes a partir de los requisitos y cálculo a partir de mediciones y precios, estructurados según DIN 276
- Lista de precios central y precios propios de cada proyecto, lista de precios que faltan
- Mediciones por oficio para Excel como base de licitaciones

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
- Exportación: fichas de sala (PDF, Word), mediciones, listas de características, seguridad, Excel, CSV, JSON e IFC 4

**Administración y seguridad**
- Funciones por proyecto: lectura, planificación (por especialidad), dirección de obra y administración; permiso propio para los costes
- Catálogos adaptables en cuatro idiomas
- Conexión cifrada con certificado generado o propio
- Copia de seguridad diaria y antes de cada actualización

## Límites

- Guarde antes los archivos DWG como DXF y los `.xls` antiguos como `.xlsx`
- Sin vista 3D; el archivo IFC contiene salas, puertas y ventanas con características y mediciones, pero sin geometría
- Sin archivos GAEB (formato alemán para licitaciones)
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
