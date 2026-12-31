HS-Raumbuch 1.11.1
==================
HubeSoft – Licencia MIT – https://hubesoft.de

Datos de salas para planificación y operación: un libro de salas central
para todo el equipo, en el navegador.

El manual completo es Manual.es.pdf, junto a este archivo. En el programa lo
abre el botón «?».

Instalación
-----------
Requisito: Windows 10/11 o Windows Server 2019 o posterior (64 bits) en UN
equipo de la red (el «servidor»). Debe estar encendido mientras se trabaja.
Los puestos de trabajo solo necesitan un navegador actual.

1. Inicie HS-Raumbuch_Setup.exe en el servidor (requiere derechos de
   administrador). Configura el servicio de Windows «HS-Raumbuch» y, si lo
   desea, la regla del firewall para redes privadas y de dominio.
2. En el servidor, abra https://localhost:5443 y cree la cuenta de
   administrador. Por seguridad, este primer paso solo funciona en el propio
   servidor.
3. En «Usuarios», cree las cuentas de los demás. Ellos abren
   https://<nombre del servidor>:5443

Windows SmartScreen: el programa y el instalador no están firmados
digitalmente. Windows puede mostrar «Windows protegió su PC». Elija «Más
información» > «Ejecutar de todas formas».

Advertencia de certificado en el navegador
------------------------------------------
La conexión está cifrada. El propio programa crea el certificado, por eso los
navegadores no lo conocen y avisan. Hay dos opciones. El manual las
describe paso a paso, también para tabletas y redes de empresa.

- Registrar el certificado: copie https.cer de la carpeta de datos a cada
  puesto y ejecute allí como administrador:
    certutil -addstore Root https.cer
  Hágalo solo con el archivo de su propio servidor.
- Usar un certificado propio: indique en settings.json el archivo PFX en
  «Certificate» y su contraseña en «CertificatePassword». La cuenta del
  servicio debe poder leer el archivo.

Si el servidor recibe otro nombre u otra dirección, elimine https.pfx y
reinicie el servicio. Se creará un certificado nuevo. También se renueva
antes de caducar (tras unos dos años); registre entonces de nuevo https.cer.

Datos y ajustes
---------------
Carpeta de datos: C:\ProgramData\HubeSoft\HS-Raumbuch
Solo pueden abrirla los administradores y el servicio.

  raumbuch.db      Base de datos. Debe estar en un disco local, no en un
                   recurso compartido de red.
  backup\          Copias de seguridad diarias
  modelle\         Modelos de edificio para la vista del modelo, no
                   incluidos en la copia
  settings.json    Puerto, certificado, hora y número de copias (BackupHour,
                   BackupKeep), otra carpeta de copias (BackupFolder; la
                   cuenta «NT SERVICE\HS-Raumbuch» necesita allí permiso de
                   escritura)

Los cambios en settings.json se aplican al reiniciar el servicio. Si cambia
el puerto, cambian también la dirección y los accesos directos.
Las copias están en el mismo disco. Cópielas con regularidad a otro
dispositivo.

Línea de comandos
-----------------
En un símbolo del sistema como administrador, en la carpeta del programa:

  HS-Raumbuch.exe /backup            Crear una copia ahora
  HS-Raumbuch.exe /restore:ARCHIVO   Restaurar una copia. Detenga antes el
                                     servicio (net stop HS-Raumbuch) e
                                     inícielo después (net start HS-Raumbuch).
  HS-Raumbuch.exe /reset-admin       Contraseña nueva para el administrador
  HS-Raumbuch.exe /help              Todos los parámetros

Probar sin instalación
----------------------
Descomprima el archivo ZIP e inicie en un símbolo del sistema:
  HS-Raumbuch.exe /data:C:\Carpeta /demo
Se crea un proyecto de ejemplo. La ventana muestra la dirección, el usuario y
la contraseña. Ctrl+C cierra el programa.

Notas
-----
- El idioma y la apariencia (clara, oscura, como el sistema) se eligen arriba
  a la derecha.
- La estructura de la salida se orienta a la VDI 6070. No se ha comprobado ni
  se garantiza la conformidad con la directriz.
- El archivo IFC contiene salas con tipo, objetivos, equipamiento,
  propiedades y cantidades. Solo las salas importadas de un modelo IFC tienen geometría 3D.
- Al desinstalar se conserva la carpeta de datos.

Licencia
--------
HS-Raumbuch: licencia MIT, Copyright (c) 2026 HubeSoft (véase LICENSE.txt).
Componentes incluidos: véase THIRD-PARTY-NOTICES.txt.

Versiones
---------
1.11.1 Mejorado: las imágenes adjuntas se reconocen por su contenido y no por
       el tipo que indica el navegador. Los archivos que solo aparentan ser
       imágenes ya no se muestran, solo se ofrecen para descargar.
1.11.0 Novedades: las unidades de salas agrupan salas de varias plantas, como
       escaleras, patinillos y atrios. Los requisitos, la evacuación de humos
       y el equipamiento común se indican una vez en la unidad; superficies y
       elementos siguen en la sala. También en listados, Excel, JSON e IFC.
       Protección contra incendios como requisito en la comparación entre
       previsto y real.
1.10.0 Novedades: la vista del modelo muestra las puertas y ventanas que están
       en el libro de salas pero faltan en el modelo IFC: resaltadas,
       opcionales y en una lista con enlace a la sala.
       Corregido: en salas con contorno importado, las paredes opuestas
       (N y S, E y O) podían aparecer intercambiadas en la vista 3D.
1.9.0  Novedades: características propias de salas (texto, número, sí/no,
       selección), definidas por proyecto. Con objetivo en el tipo de sala,
       especialidad y nombre libre en archivos IFC; también en listados,
       Excel y JSON.
       Corregido: al escribir justo después de abrir una página podía
       perderse la primera entrada.
1.8.0  Novedades: descargar el modelo con datos de salas. Escribe los datos
       del libro de salas en las salas de una copia del modelo IFC (IFC 2x3,
       4, 4x3); los elementos y la geometría no cambian. El listado de salas
       y JSON contienen el GlobalId de las salas.
1.7.0  Novedades: identificador de referencia y código de clasificación
       para edificios, plantas, zonas, salas y elementos. El identificador
       es único en el proyecto. Los códigos figuran en los archivos IFC
       como referencias de clasificación.
1.6.0  Novedades: los valores previstos y reales están separados. Los
       requisitos se cumplen, se desvían o están pendientes; las salas pueden
       tener objetivos propios y los tipos de sala incluyen humedad,
       refrigeración, nivel sonoro y reverberación. Las salas creadas ya no
       contienen valores previstos como reales. Las creadas antes no cambian;
       revíselas.
       Los archivos IFC contienen tipo de sala, objetivos, instalaciones y
       equipamiento.
       Cambio: los campos de sí o no admiten «sin indicar». Al actualizar,
       cada «No» pasa a «sin indicar». «Requiere refrigeración» y «Nivel
       sonoro máx.» figuran ahora en los objetivos de la sala. Descargue de
       nuevo las plantillas de Excel.
       Corregido: el resumen de la sala vuelve a tener en cuenta paredes,
       radiadores, luminarias y conexiones.
1.5.2  Cambio: solo los administradores pueden modificar el IVA, el ajuste
       de precios y los imprevistos de un proyecto.
1.5.1  Novedades: el IVA, el ajuste de precios y los imprevistos se cambian
       para cada proyecto directamente en la página de costes.
       Corregido: tras eliminar el proyecto de ejemplo, /demo vuelve a crearlo.
       La lista de precios central existente no se modifica.
1.5.0  Novedades: vista del modelo. Muestra en el navegador el edificio
       completo de un archivo IFC; un clic en una sala lleva a sus datos.
1.4.0  Novedades: las salas de un modelo IFC se reconocen por su identificador,
       también tras cambiar de número, y se exportan con geometría 3D en su
       posición del modelo. La importación IFC lee más tipos de geometría e
       indica lo que no se ha importado.
1.3.0  Novedades: licitación con GAEB DA XML 3.3 y 3.4. Exportar archivos
       X81, X82 y X83, importar ofertas (X84) y adoptar precios.
1.2.0  Novedades: vista 3D de cada sala para girar y ampliar. La importación
       de DXF e IFC conserva ahora el contorno; ventanas, puertas y
       radiadores tienen un campo para su posición en la pared.
1.1.0  Novedades: programa de necesidades, costes, comparación de estados del
       proyecto, obra con plazos, listas de control, defectos y recepción,
       mantenimiento, función de dirección de obra, salida a Word, lista de
       mediciones, importación de listas propias, planos DXF y modelos IFC,
       manual. Los certificados nuevos proceden de un emisor propio; el que
       ya exista se sigue usando.
1.0.0  Primera versión en alemán, inglés, español y francés.
