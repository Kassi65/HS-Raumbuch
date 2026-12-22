[English](README.md) · [Deutsch](README.de.md) · **Español** · [Français](README.fr.md)

# HS-Raumbuch

Datos de salas para planificación y operación: un libro de salas central para todo el equipo, en el navegador.

<p>
  <img src="docs/screenshot-es-hell.png" alt="Sala con pestañas por especialidad en apariencia clara" width="49%">
  <img src="docs/screenshot-es-dunkel.png" alt="Lista de salas en apariencia oscura" width="49%">
</p>

## Funciones

- Proyecto → edificio → planta → zona → sala, con paredes, ventanas, puertas, climatización y sanitarios, electricidad/TI, protección e higiene y equipamiento
- Varias personas trabajan a la vez. Si dos modifican el mismo registro, un diálogo muestra ambas versiones; nada se sobrescribe sin avisar
- Cuentas con roles por proyecto: lectura, planificación (por especialidad), dirección de obra y administración. Los costes tienen un permiso propio. El historial registra cada cambio
- Volúmenes, superficies de pared, rodapiés y renovaciones de aire se calculan siempre, nunca se guardan por duplicado
- Programa de necesidades: tipos de sala con requisitos, comparación entre lo previsto y lo real, creación de las salas que faltan con un clic
- Costes estructurados según DIN 276: marco de costes a partir de los requisitos, cálculo a partir de mediciones y precios, lista de mediciones para Excel
- Guardar y comparar estados del proyecto, cambios de cualquier periodo
- Obra: estado y plazos por sala y oficio, listas de control, defectos con fotos, acta de recepción
- Fechas de mantenimiento y purga por vencimiento
- Listas especializadas con filtros, ordenación, vistas guardadas y cambios en bloque
- Salida a Excel, Word, PDF, CSV, JSON e IFC 4 (salas con propiedades y cantidades, sin geometría 3D)
- Importación con vista previa: plantilla de Excel, listas de salas propias (Excel, CSV), salas de planos CAD (DXF) y de modelos de edificio (IFC), y datos de radiadores según VDI 3805 parte 6
- Interfaz e instalador en alemán, inglés, español y francés; apariencia clara, oscura y de contraste; manejo completo con el teclado
- Los datos permanecen en su propio servidor en una base de datos SQLite, con copia de seguridad diaria

La estructura de la salida se *orienta* a la VDI 6070. No se ha comprobado ni se garantiza la conformidad con la directriz.

## Manual

El manual está integrado: el botón **?** abre el capítulo de la página actual. Explica la instalación, el certificado y todas las pantallas. También está como archivo en [docs/Manual.es.html](docs/Manual.es.html) (descárguelo y ábralo en el navegador) y en la carpeta del programa.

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
