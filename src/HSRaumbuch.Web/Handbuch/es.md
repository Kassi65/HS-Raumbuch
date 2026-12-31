# HS-Raumbuch – Manual de uso

HS-Raumbuch reúne en un solo lugar todos los datos de las salas de un proyecto de construcción: desde el programa de necesidades, pasando por el proyecto básico y de ejecución, hasta la recepción en obra. Todos los participantes trabajan a la vez en el navegador con los mismos datos.

El manual tiene tres partes: **puesta en marcha** (para quien se ocupa del servidor), **uso** (para todos) y **administración** (para los administradores). El botón **?** de la parte superior del programa abre el capítulo de la página que está viendo.

## Instalación {#installation}

### Requisitos {#voraussetzungen}

- **Un ordenador como servidor** con Windows 10, Windows 11 o Windows Server 2019 o posterior (64 bits). Debe estar encendido mientras se trabaja. No se necesitan otros programas como .NET o una base de datos.
- **Los puestos de trabajo y las tabletas** solo necesitan un navegador actual (Edge, Chrome, Firefox o Safari) y conexión con el servidor.
- Para la instalación necesita **derechos de administrador** en el servidor.

> HS-Raumbuch está pensado para la red propia. No abra el puerto a internet. Para el acceso desde fuera, por ejemplo desde la obra, utilice una VPN.

### Ejecutar el instalador {#setup}

1. Inicie `HS-Raumbuch_Setup.exe` en el servidor. El programa no está firmado digitalmente. Si Windows muestra «Windows protegió su PC», elija **Más información** y después **Ejecutar de todas formas**.
2. Elija el idioma y confirme la licencia y la carpeta del programa.
3. Deje marcada la tarea **Permitir el acceso desde otros equipos de la red**. Crea una regla en el Firewall de Windows para redes privadas y de dominio. En una red que Windows considere «pública», el acceso sigue bloqueado.
4. Al final se abre la página `https://localhost:5443`. La primera vez es normal que aparezca un aviso de certificado, véase [Certificado](#zertifikat).

El instalador crea el servicio de Windows «HS-Raumbuch». Se inicia con el ordenador, aunque nadie inicie sesión.

Para instalar sin preguntas:

```
HS-Raumbuch_Setup.exe /VERYSILENT /LANG=es /TASKS="firewall"
```

### Primer inicio {#ersteinrichtung}

1. Abra `https://localhost:5443` en el servidor. Por seguridad, esta **{{U_Einrichtung}}** solo funciona directamente en el servidor.
2. Indique nombre para mostrar, nombre de usuario y contraseña de la primera cuenta de administrador. La contraseña necesita al menos 10 caracteres.
3. Cree cuentas para los demás en **{{U_Benutzer}}**, véase [Usuarios](#benutzer).
4. Comunique la dirección: `https://<nombre del servidor>:5443`. Windows muestra el nombre del servidor en **Configuración › Sistema › Acerca de**.

### Probar sin instalar {#ausprobieren}

Descomprima `HS-Raumbuch.zip` y ejecute en un símbolo del sistema:

```
HS-Raumbuch.exe /data:C:\RaumbuchTest /demo
```

Se crea un proyecto de ejemplo con datos inventados. La ventana muestra la dirección, el nombre de usuario y la contraseña. **Ctrl+C** cierra el programa.

### Carpeta de datos y ajustes {#datenordner}

Todos los datos están en `C:\ProgramData\HubeSoft\HS-Raumbuch`. Solo los administradores y el servicio pueden abrir la carpeta.

| Archivo | Contenido |
|---|---|
| `raumbuch.db` | Base de datos. Debe estar en un disco local, no en una carpeta de red. |
| `backup\` | copias de seguridad diarias |
| `modelle\` | modelos de edificio para la [vista del modelo](#modell) |
| `settings.json` | ajustes, véase más abajo |
| `https.pfx`, `https.cer` | certificado generado por el programa, véase [Certificado](#zertifikat) |

`settings.json` contiene:

| Nombre | Significado | Valor inicial |
|---|---|---|
| `Port` | Puerto del sitio web. Con 443 la dirección no necesita número. Compruebe antes que no lo use otro programa. | 5443 |
| `Certificate` | certificado propio (archivo PFX) | vacío |
| `CertificatePassword` | contraseña de ese archivo | vacío |
| `BackupHour` | hora de la copia diaria | 2 |
| `BackupKeep` | número de copias que se conservan | 14 |
| `BackupFolder` | otra carpeta para las copias. La cuenta `NT SERVICE\HS-Raumbuch` necesita permiso de escritura en ella. | vacío |

Edite el archivo con un editor iniciado **como administrador**. En las rutas, las barras invertidas se escriben dobles: `"D:\\Copias"`. Los cambios se aplican al reiniciar el servicio:

```
net stop HS-Raumbuch
net start HS-Raumbuch
```

Si cambia el puerto, ajuste también los accesos directos del menú Inicio y del escritorio.

### Copias de seguridad y restauración {#sicherung}

El programa hace una copia de la base de datos cada noche y antes de cada actualización. Para hacer una copia de inmediato, vaya a **{{U_Benutzer}}** y elija **{{U_JetztSichern}}**.

> Al principio, las copias están en el mismo disco que los datos. Cópielas con regularidad a otro dispositivo o indique un segundo disco en `BackupFolder`.

Los modelos de edificio de la carpeta `modelle\` no se incluyen en la copia. Conserve los archivos IFC para poder guardarlos de nuevo en cualquier momento. Los datos de las salas no se ven afectados.

Para restaurar una copia, abra un símbolo del sistema como administrador:

```
cd "C:\Program Files\HubeSoft\HS-Raumbuch"
net stop HS-Raumbuch
HS-Raumbuch.exe /restore:"C:\ProgramData\HubeSoft\HS-Raumbuch\backup\ARCHIVO.db"
net start HS-Raumbuch
```

Antes se guarda una copia del estado actual.

### Actualizar y desinstalar {#aktualisieren}

**Actualizar:** Inicie el nuevo instalador en el servidor. Detiene el servicio, sustituye el programa y lo vuelve a iniciar. Los datos y ajustes se conservan. Elija un momento en que nadie trabaje.

**Desde una versión anterior a la 1.6.0:** antes, un «No» no se distinguía de «sin indicar». Por eso, al actualizar cada «No» pasa a «sin indicar» y cada «Sí» se conserva. «Requiere refrigeración» y «Nivel sonoro máx.» figuran después en los objetivos propios de la sala (pestaña Arquitectura). Descargue de nuevo las plantillas de Excel que tuviera descargadas. Las salas que una versión anterior creó a partir de los requisitos siguen conteniendo valores previstos como valores reales. El programa no puede distinguirlos de los planificados; revíselos usted mismo.

**Desinstalar:** en **Configuración › Aplicaciones**. La carpeta de datos permanece hasta que usted la elimine.

### Línea de comandos {#befehlszeile}

| Parámetro | Efecto |
|---|---|
| `/port:5443` | puerto para HTTPS |
| `/data:CARPETA` | otra carpeta de datos |
| `/lang:es` | idioma predeterminado: `de`, `en`, `es` o `fr` |
| `/demo` | crear el proyecto de ejemplo si aún no hay ninguno |
| `/backup` o `/backup:CARPETA` | copiar la base de datos y terminar |
| `/restore:ARCHIVO` | restaurar una copia, detener antes el servicio |
| `/reset-admin` o `/reset-admin:NOMBRE` | nueva contraseña para una cuenta de administrador |
| `/version`, `/help` | mostrar la versión o la ayuda |

## Certificado para el sitio web {#zertifikat}

### De qué se trata {#zertifikat-grundlagen}

El navegador solo se comunica con el servidor de forma cifrada (HTTPS). El certificado demuestra que quien responde es realmente su servidor. El navegador avisa mientras no conozca al emisor del certificado. La conexión también está cifrada en ese caso, pero el aviso molesta y nadie puede distinguirlo de un peligro real. Por eso conviene configurar el certificado desde el principio.

| Vía | Adecuada para | Trabajo |
|---|---|---|
| **A** – instalar el certificado generado | oficinas pequeñas, pocos dispositivos | una vez por dispositivo y de nuevo pasados algo más de dos años |
| **B** – certificado autofirmado con nombre propio | como A, si el servidor debe tener otro nombre | como A y, además, PowerShell una vez |
| **C** – entidad de certificación de la empresa | empresas con dominio de Windows | solo en el servidor, los puestos ya confían en ella |
| **D** – certificado de una entidad pública | empresas con dominio propio en internet | solo en el servidor, renovar cada año o con más frecuencia |

### Vía A: instalar el certificado generado {#zertifikat-selbst}

En el primer inicio, HS-Raumbuch genera un certificado. Vale para el nombre del ordenador, para `localhost` y para las direcciones IP que el servidor tenga en ese momento. Solo falta que los dispositivos confíen en él.

**1. Obtener el archivo.** Lo más seguro es copiar `https.cer` de la carpeta de datos del servidor, por ejemplo con una memoria USB. Más sencillo es descargarlo de `https://<nombre del servidor>:5443/zertifikat`. En ese caso, antes de instalarlo, compare la huella digital (SHA-256) con la que ven los administradores en **{{U_Benutzer}}**, apartado **{{U_Zertifikat}}**. En Windows la muestra este comando:

```
certutil -hashfile HS-Raumbuch.cer SHA256
```

**2. Instalarlo en el dispositivo.**

| Dispositivo | Cómo se hace |
|---|---|
| Windows, un solo ordenador | Símbolo del sistema como administrador: `certutil -addstore Root HS-Raumbuch.cer`. Después, cierre el navegador por completo y ábralo de nuevo. |
| Windows, muchos ordenadores en un dominio | Directiva de grupo: **Configuración del equipo › Directivas › Configuración de Windows › Configuración de seguridad › Directivas de clave pública › Entidades de certificación raíz de confianza › Importar** |
| Firefox | Las versiones actuales usan las entradas de Windows y macOS. Si no es así, abra `about:config` y ponga `security.enterprise_roots.enabled` en `true`. |
| macOS | Haga doble clic en el archivo y guárdelo en el llavero **Sistema**. Abra después la entrada y, en **Confiar**, elija **Confiar siempre**. |
| iPhone, iPad | Descargue el archivo en Safari e instale el perfil en **Ajustes › General › VPN y gestión de dispositivos**. Actívelo después en **Ajustes › General › Información › Ajustes de confianza de los certificados**. Sin este segundo paso, el aviso permanece. |
| Android | Busque «certificado de CA» en los ajustes e instale el archivo. La ruta varía según el fabricante. Android indica después que la red podría estar supervisada. Es habitual con los certificados instalados por uno mismo. |

**3. Comprobar.** Abra `https://<nombre del servidor>:5443`. El aviso ha desaparecido. Use el nombre del ordenador y no otro que no figure en el certificado.

> Instale solo el archivo de su propio servidor. Quien consiga que instale un certificado ajeno podría leer sus conexiones. La clave secreta con la que se emitió este certificado se descarta de inmediato. Nadie puede emitir otros certificados con ella.

**¿Necesita un certificado nuevo?** Si el servidor tiene otro nombre u otra dirección, detenga el servicio, elimine `https.pfx` y vuelva a iniciarlo. Unos 30 días antes de caducar (pasados algo más de dos años), se genera uno nuevo al iniciar el servicio. En ambos casos, instale de nuevo `https.cer` en los dispositivos.

### Vía B: certificado autofirmado con nombre propio {#zertifikat-powershell}

Si el servidor debe estar accesible, por ejemplo, como `raumbuch.empresa.local`, ese nombre debe figurar en el certificado. Cree primero una entrada en el DNS de su red que apunte al servidor. Abra después Windows PowerShell en el servidor y adapte las tres primeras líneas:

```powershell
$nombres = 'raumbuch.empresa.local', 'SERVER01'
$emisor = 'Empresa Raumbuch CA'
$carpeta = "$env:USERPROFILE\Desktop"

$ca = New-SelfSignedCertificate -Type Custom -Subject "CN=$emisor" -KeyUsage CertSign, CRLSign -KeyLength 3072 -HashAlgorithm SHA256 -NotAfter (Get-Date).AddYears(5) -TextExtension '2.5.29.19={critical}{text}ca=true&pathlength=0' -CertStoreLocation Cert:\CurrentUser\My
$web = New-SelfSignedCertificate -Subject "CN=$($nombres[0])" -DnsName $nombres -Signer $ca -KeyLength 3072 -HashAlgorithm SHA256 -NotAfter (Get-Date).AddDays(820) -CertStoreLocation Cert:\CurrentUser\My
$clave = Read-Host 'Contraseña del archivo PFX' -AsSecureString
Export-PfxCertificate -Cert $web -FilePath "$carpeta\raumbuch.pfx" -Password $clave -ChainOption EndEntityCertOnly
Export-Certificate -Cert $ca -FilePath "$carpeta\raumbuch-ca.cer"
```

- `raumbuch.pfx` se configura en el servidor, véase [Usar el certificado](#zertifikat-einbinden).
- `raumbuch-ca.cer` se instala en los dispositivos como en la vía A.

Cuando caduque el certificado, emita uno nuevo con el emisor que ya tiene. Para ello, sustituya la línea que empieza por `$ca =` por `$ca = Get-ChildItem Cert:\CurrentUser\My | Where-Object Subject -eq "CN=$emisor"`. Los dispositivos no necesitan entonces ningún cambio. El emisor con su clave está en el servidor, en `certmgr.msc`, en **Personal**. Proteja bien esa cuenta de Windows: quien tenga la clave puede emitir certificados en los que confían sus dispositivos.

### Vía C: entidad de certificación de la empresa {#zertifikat-firma}

Si su empresa utiliza Servicios de certificados de Active Directory, solicite allí un certificado de servidor web. Necesita el propósito «Autenticación del servidor», todos los nombres del servidor como «nombres alternativos del titular» (DNS) y una clave exportable. Expórtelo como archivo PFX con la opción **Incluir todos los certificados en la ruta de certificación (si es posible)**. Después configúrelo como se describe más abajo. Los ordenadores del dominio ya confían en la entidad; las tabletas privadas normalmente no.

### Vía D: certificado de una entidad pública {#zertifikat-gekauft}

Las entidades públicas solo emiten certificados para nombres que le pertenecen en internet, como `raumbuch.miempresa.es`. No los hay para `SERVER01`, `raumbuch.empresa.local` ni direcciones IP internas.

1. Cree el nombre en el DNS y haga que apunte a la dirección **interna** del servidor. No hace falta que el servidor sea accesible desde internet.
2. Solicite el certificado a su proveedor y acredite el dominio mediante una entrada DNS. También lo ofrecen entidades gratuitas como Let’s Encrypt.
3. Recibirá un archivo PFX o varios archivos de texto (`.crt`, `.key`, `.pem`). Los archivos de texto se unen con OpenSSL, incluido por ejemplo en «Git para Windows»:

```
openssl pkcs12 -export -inkey server.key -in server.crt -certfile cadena.crt -out raumbuch.pfx
```

`cadena.crt` contiene los certificados intermedios del proveedor. No los omita, porque algunos dispositivos seguirían avisando.

### Usar el certificado {#zertifikat-einbinden}

Esto vale para las vías B, C y D:

1. Copie el archivo PFX en la carpeta de datos `C:\ProgramData\HubeSoft\HS-Raumbuch`. Allí puede leerlo el servicio, pero no los demás usuarios.
2. Indique el archivo y la contraseña en `settings.json`. Un nombre sin ruta se refiere a la carpeta de datos.

```json
{
  "Port": 5443,
  "Certificate": "raumbuch.pfx",
  "CertificatePassword": "su contraseña"
}
```

3. Reinicie el servicio: `net stop HS-Raumbuch` y después `net start HS-Raumbuch`.
4. Compruebe en **{{U_Benutzer}}**, apartado **{{U_Zertifikat}}**, que el nombre y la fecha de caducidad son correctos.

Para **renovarlo**, sustituya el archivo PFX y reinicie el servicio. HS-Raumbuch no renueva los certificados propios. Anote la fecha de caducidad; 30 días antes aparece un aviso en **{{U_Benutzer}}**.

### Si no funciona {#zertifikat-probleme}

| Mensaje | Causa y solución |
|---|---|
| El servicio no se inicia | Abra el Visor de eventos de Windows, **Registros de Windows › Aplicación**, origen «HS-Raumbuch». Allí figura el motivo: contraseña incorrecta, archivo inexistente, falta de permiso de lectura o archivo sin clave privada. |
| `NET::ERR_CERT_AUTHORITY_INVALID` | El dispositivo no conoce al emisor. Instale el certificado (vía A) y reinicie el navegador. |
| `NET::ERR_CERT_COMMON_NAME_INVALID` | El nombre de la barra de direcciones no figura en el certificado. Use el nombre correcto o cree un certificado adecuado. |
| `NET::ERR_CERT_DATE_INVALID` | El certificado ha caducado o el reloj del dispositivo está mal. |
| Aviso solo en la tableta | iPhone, iPad: active el ajuste de confianza. Android: instálelo como certificado de CA. En la vía D suele faltar el certificado intermedio. |
| No se puede abrir la página | No se debe al certificado. Compruebe el servicio, el firewall, el perfil de red («privada» en lugar de «pública») y el nombre. Recuerde escribir `https://` al principio. |

## Conceptos básicos {#grundlagen}

### Iniciar sesión {#anmelden}

![Página de inicio de sesión con usuario y contraseña](bild:anmelden)

Escriba el nombre de usuario y la contraseña. Tras cinco intentos fallidos, la cuenta se bloquea durante 15 minutos. Para cambiar su contraseña, haga clic en su nombre, arriba a la derecha. Al lado se eligen el idioma y el aspecto (claro, oscuro, como el sistema). Ambos solo valen para usted en este navegador.

En **en línea** ve quién ha iniciado sesión y qué sala tiene abierta.

### Guardar y trabajar a la vez {#speichern}

- **{{U_Speichern}}** se activa en cuanto cambia algo. Si sale de una página con datos sin guardar, el programa pregunta antes.
- Cuando otra persona guarda, usted ve el nuevo estado al instante.
- Si dos personas han cambiado el mismo registro a la vez, el diálogo **{{U_Konflikt}}** muestra ambas versiones. Usted elige en cada campo cuál vale. Nada se sobrescribe sin avisar.
- Todos los cambios quedan en el historial: quién, cuándo, antes y después.

### Tablas y diálogos {#tabellen}

En todas las tablas, el botón **+** crea una entrada. **{{U_Bearbeiten}}** abre el formulario, el símbolo con dos hojas copia una entrada y la cruz la elimina tras confirmar. La confirmación indica todo lo que se eliminará con ella. Los campos con asterisco son obligatorios.

En los campos de sí o no, el guion significa «sin indicar». Elija **{{A_Nein}}** solo si realmente no está previsto.

Todo se puede manejar con el teclado: tabulador para el campo siguiente, flechas entre pestañas y Esc para cerrar los diálogos.

### Funciones {#rollen}

Lo que puede ver y cambiar depende de su función en el proyecto:

| Función | Puede |
|---|---|
| **{{E_Rolle_Lesen}}** | ver y exportar todo, sin cambiar nada |
| **{{E_Rolle_Planung}}** | cambiar los datos de sus especialidades: arquitectura, climatización y fontanería, electricidad/TI, laboratorio/equipamiento |
| **{{E_Rolle_Bauleitung}}** | gestionar estado, listas de control, defectos y recepciones, pero no los datos de proyecto |
| **{{E_Rolle_Verwaltung}}** | todo en el proyecto, salvo los [porcentajes de los costes](#kosten-sichten) |

Los precios y costes solo los ven quienes tienen marcada la casilla **{{U_KostenSehen}}** y la administración del proyecto.

## Proyecto y salas {#projekte}

### Proyectos {#projekt}

![Página del proyecto con el árbol a la izquierda y los datos a la derecha](bild:projekt)

La página inicial muestra todos los proyectos para los que tiene permisos. Los administradores crean otros con **{{U_ProjektAnlegen}}**.

Dentro del proyecto, a la izquierda está el árbol: edificios, plantas, zonas, [unidades de salas](#raumeinheiten) y salas. Con **{{U_RaumSuchen}}** encuentra una sala por número o nombre. A la derecha se edita lo seleccionado en el árbol. En la propia página del proyecto son:

- **Dirección y promotor.**
- **{{G_Abzug}}:** los huecos de ventanas y puertas solo se descuentan de la superficie de pared a partir del tamaño indicado, y las interrupciones del rodapié a partir de la longitud indicada.
- **{{G_Kosten}}:** IVA, ajuste de precios e imprevistos en porcentaje. Solo los administradores pueden cambiarlos.
- **{{G_Austausch}}:** idioma de los textos en los archivos IFC. Vale para todo el proyecto, para que todos reciban el mismo archivo.
- **{{G_Klassifizierung}}:** nombre y edición del sistema del que proceden los [códigos de clasificación](#kennzeichen).
- **{{Typen_Raumtyp}}:** plantillas con requisitos, por ejemplo «oficina estándar» con temperatura, iluminancia y número de enchufes. Son la base de la comparación entre previsto y real, de los requisitos y del marco de costes.
- **{{Typen_Merkmaldefinition}}:** datos adicionales para los que el programa no tiene campo, véase [Características propias](#eigene-merkmale).

**Orden recomendado para un proyecto nuevo:** crear edificios y plantas, definir tipos de sala, indicar los requisitos, generar o importar salas y, después, las especialidades.

### Edificios, plantas y zonas {#gebaeude}

Seleccione un edificio en el árbol para editar sus plantas, zonas y puertas. La cota determina el orden de las plantas. Las zonas son libres, por ejemplo alas del edificio o departamentos. Seleccione una planta para ver sus salas y crear otras. Se propone el siguiente número de sala libre.

Las plantas, zonas y unidades de salas solo se pueden eliminar cuando ya no tienen salas asignadas. Al eliminar un edificio se eliminan también sus salas; el cuadro de diálogo indica antes todo lo que desaparecerá.

### Unidades de salas: escaleras, patinillos, atrios {#raumeinheiten}

![Unidad de salas con sus salas de abajo arriba](bild:raumeinheit)

Una sala pertenece a una sola planta. Una caja de escalera abarca varias. Por eso, una **{{Typ_Raumeinheit}}** agrupa las salas: «TH-01» es toda la caja de escalera y «TH-01-EG», su parte en la planta baja. Lo mismo vale para huecos de ascensor, patinillos y atrios. Las zonas, como «ala norte», son independientes; una sala puede tener ambas.

1. Seleccione el edificio en el árbol y cree una entrada en **{{Typen_Raumeinheit}}**.
2. **{{U_JeGeschossAnlegen}}** crea una sala por cada planta marcada. Si las salas ya existen, use **{{U_RaeumeZuordnen}}** o elija la unidad en la pestaña Arquitectura de la sala.
3. Introduzca superficie, altura, paredes, luminarias y todo lo demás en cada sala, como siempre.

**¿Qué va en cada sitio?**

- **{{G_Soll}}** valen para todas las salas de la unidad, por ejemplo «F 90» en **{{F_SollBrandschutz}}**. En la [comparación entre previsto y real](#raum-uebersicht) tiene prioridad el objetivo propio de la sala, después la unidad de salas y después el tipo de sala. La superficie mínima solo existe en la sala, en el tipo de sala y en los requisitos.
- **La protección contra incendios** se comprueba por igualdad. El programa no sabe qué clase puede sustituir a otra: «F 120» en lugar de «F 90» aparece como desviación. Compruebe usted esos casos.
- **{{G_Rauch}}:** el objetivo y el estado previsto se indican en la unidad porque afectan a toda la caja de escalera. El programa no comprueba el cumplimiento de la normativa de edificación.
- **{{U_GemeinsameAusstattung}}**, por ejemplo un sistema de evacuación de humos con su mantenimiento, pertenece a la unidad. Cuenta una sola vez en costes, mediciones y mantenimientos. En los costes por planta figura en «{{A_OhneGeschoss}}». Si se evalúa una sola planta, no se incluye.

El programa calcula las plantas abarcadas, la superficie de todas las salas y la **{{B_Gesamthoehe}}**: desde el suelo de la sala más baja hasta el techo de la más alta. Para ello necesita la cota de las plantas y la altura libre de la sala más alta. Si falta alguna, el valor queda vacío. Si una planta intermedia no tiene ninguna sala de la unidad, aparece un aviso.

La [plantilla de Excel](#import-vorlage) tiene una hoja para las unidades de salas y una columna para ellas en salas, equipamiento y mantenimientos. En el equipamiento, indique una sala o una unidad de salas. En los archivos IFC, la unidad es una zona (`IfcZone`) con todas sus salas.

### Identificadores y clasificación {#kennzeichen}

Los edificios, plantas, zonas, unidades de salas, salas, paredes y todos los elementos tienen el grupo **{{G_Kennzeichen}}**; en las salas está en la pestaña Arquitectura. Ambos datos son opcionales.

- **{{F_Kennzeichen}}:** designa un único objeto, por ejemplo `+A.EG.0.1.2`. Solo aparece una vez en todo el proyecto. Si ya está ocupado, el mensaje indica qué objeto lo tiene. El equipo del proyecto decide cómo se forman los identificadores.
- **{{F_Klasse}}:** asigna el objeto a una clase, por ejemplo «despacho». Muchos objetos pueden tener el mismo código, también los tipos de sala. En la página del proyecto, indique en **{{G_Klassifizierung}}** de qué sistema proceden los códigos.

Con muchas salas y elementos es más rápida la [plantilla de Excel](#import-vorlage). El código de clasificación también se puede asignar a varias filas a la vez en los [listados](#listen). Al duplicar se copia el código, pero no el identificador.

En el [archivo IFC](#ausgabe), los códigos figuran como referencias de clasificación y los identificadores como características. Esto vale para todo lo que el archivo contiene como objeto propio: edificios, plantas, zonas, unidades de salas, salas, puertas, ventanas y equipamiento; los tipos de sala solo llevan el código.

El programa no incluye ninguna clasificación y no comprueba los códigos ni la estructura de los identificadores. Las reglas de VDI 6070 sobre identificadores de referencia no están incorporadas.

### Características propias {#eigene-merkmale}

Si el cliente exige datos de salas que no tienen campo, por ejemplo la sobrecarga de uso, la administración del proyecto los define en la página del proyecto, en **{{Typen_Merkmaldefinition}}**. Las características propias solo existen para salas y solo en el proyecto en que se han creado.

- **{{F_Name}}:** denominación en formularios y listados. El programa no la traduce, todos los usuarios ven el mismo texto.
- **{{F_Kennung}}:** nombre corto fijo para los archivos. Si el campo queda vacío, se forma a partir del nombre. Después ya no se puede cambiar.
- **{{F_Art}}:** {{E_Merkmalart_Text}}, {{E_Merkmalart_Zahl}}, {{E_Merkmalart_JaNein}} o {{E_Merkmalart_Auswahl}} de una lista propia.
- **{{F_Fach}}:** quien puede editar esta especialidad introduce los valores.
- **{{F_Vergleich}}:** con «como mínimo», «como máximo» o «igual» se fija un objetivo en el tipo de sala o en la [unidad de salas](#raumeinheiten). La [comparación entre previsto y real](#raum-uebersicht) lo comprueba en cada sala correspondiente.
- **{{G_IfcZiel}}:** conjunto de propiedades y nombre, si el cliente los prescribe. De lo contrario, la característica figura con su identificador en el conjunto `HSRaumbuch_Merkmale`.

Los valores se introducen en la pestaña **{{G_Merkmale}}** de la sala; con muchas salas son más rápidos el [listado](#listen) o la [plantilla de Excel](#import-vorlage). También figuran en la ficha de sala, la lista de características, JSON e IFC. La importación de listas propias y la de IFC no los leen.

Si ya hay valores guardados, la característica no se puede eliminar ni se puede cambiar su tipo. En su lugar, desmarque **{{F_Aktiv}}**: la característica desaparece en todas partes y los valores se conservan.

### La sala {#raum}

Cada sala tiene pestañas para las especialidades. Arriba a la derecha se exporta la **{{A_Raumblatt}}** como PDF o se copia la sala con **{{U_Duplizieren}}**. Se copian los datos, las paredes, las ventanas y el equipamiento, pero no las puertas, los adjuntos, los defectos ni valores individuales como la superficie o la demanda de calor.

**{{U_WerteUebernehmen}}**, en las pestañas de especialidad, toma datos de otra sala. Usted elige los grupos de campos y ve antes qué cambia.

### Pestaña Resumen {#raum-uebersicht}

![Resumen de una sala con valores calculados y comparación](bild:raum-uebersicht)

- **{{A_Berechnet}}:** volumen, caudales de aire, superficies de pared y perímetro. El programa siempre los calcula de nuevo; no se pueden sobrescribir.
- **{{U_SollIst}}:** todos los requisitos de la sala con objetivo, origen del objetivo, valor real y estado. **{{E_Erfuellung_Offen}}** significa que aún no hay valor real.
- **{{Typen_Anhang}}:** planos, fotos y fichas técnicas de la sala.

### Pestaña 3D {#raum-3d}

![Vista 3D de una sala con paredes, ventanas, puerta y radiador](bild:raum-3d)

La sala como imagen giratoria con paredes, ventanas, puertas y radiadores. Las paredes que taparían la vista solo aparecen como líneas.

- **Girar:** arrastrar con el botón del ratón pulsado o con un dedo.
- **Ampliar o reducir:** rueda del ratón o dos dedos.
- **Desplazar:** arrastrar con el botón derecho del ratón.
- Los botones sobre la imagen hacen lo mismo, también con el teclado. **{{U_3dZurueck}}** vuelve a la vista inicial.

El programa siempre calcula de nuevo la forma a partir de los datos de la sala:

1. Tras una importación de [DXF](#import-dxf) o [IFC](#import-ifc) se aplica el contorno del plano, también con paredes inclinadas y curvas. Las salas de una importación anterior lo reciben al importar de nuevo el mismo archivo.
2. En otro caso resulta de las longitudes de las paredes. Nombre las paredes por su orientación en sentido horario: N, E, S, O, y si hay varias N1, N2, etc. El programa reconoce salas con entrantes y esquinas rectas si también se indica la superficie.
3. Si las longitudes no encajan, se muestra en su lugar un rectángulo con la superficie correcta.

**{{F_AbstandMm}}** fija la posición de ventanas, puertas y radiadores en la pared, medida desde la esquina izquierda mirando a la pared desde la sala. Si el campo está vacío, el programa reparte los elementos de manera uniforme. Debajo de la imagen se indica lo que se ha supuesto o no cabe. Los colores aparecen si se han indicado como número RAL, y solo de forma aproximada.

### Pestaña Arquitectura {#raum-architektur}

![Pestaña Arquitectura con datos de la sala, suelo y techo](bild:raum-architektur)

Aquí figuran número, nombre, tipo de sala, uso, tipo de superficie según DIN 277, superficie y altura, así como la composición de suelo y techo con su color. Las composiciones proceden de los [catálogos](#kataloge). De ellas dependen después también las mediciones y los precios.

En **{{G_Soll}}** puede dar a la sala objetivos propios. Prevalecen sobre el objetivo de los requisitos (superficie) y del tipo de sala. Los campos vacíos toman el objetivo de allí.

### Pestaña Paredes {#raum-waende}

Cree primero las paredes: ventanas, puertas, radiadores y aparatos sanitarios pertenecen siempre a una pared. Marque **{{F_Aussenwand}}** donde corresponda. De ello depende el grupo de costes.

### Pestaña Ventanas {#raum-fenster}

Medidas, acristalamiento, protección antirrobo y **{{F_Sonnenschutz}}** de cada ventana.

### Pestaña Puertas {#raum-tueren}

Una puerta existe una sola vez, aunque una dos salas. **+ {{Typ_Tuer}}** crea una nueva. **+ {{Typ_Tuerseite}}** asigna una puerta existente a la pared de esta sala. Una puerta une como máximo dos paredes. En cada asignación figuran el control de acceso, el abrepuertas y el lado de las bisagras.

### Pestaña Climatización {#raum-hls}

![Pestaña Climatización con clima interior y ventilación](bild:raum-hls)

Calefacción, refrigeración y ventilación de la sala; debajo, radiadores, aparatos sanitarios, conexiones de instalaciones y desagües. En la ventilación, **{{F_Luftvorgabe}}** determina qué valor es fijo: la renovación de aire o el aire de impulsión. El programa calcula el otro. Si la impulsión y la extracción difieren, aparece un aviso.

Los radiadores se pueden tomar de datos del fabricante con **{{U_AusVdi}}** en cuanto un administrador los haya importado.

### Pestaña Electricidad/TI {#raum-elt}

Luminarias, conexiones eléctricas y de datos y detectores de incendio.

### Pestaña Protección e higiene {#raum-schutz}

Protección contra incendios, acústica y térmica, accesibilidad, higiene y puntos de toma de agua potable con intervalo de purga.

### Pestaña Equipamiento {#raum-ausstattung}

Muebles, aparatos y equipamiento de laboratorio con fabricante y mantenimiento. El equipamiento de la [unidad de salas](#raumeinheiten) aparece debajo, solo para consulta.

### Pestaña Características propias {#raum-merkmale}

Datos adicionales definidos para este proyecto. La pestaña solo aparece si los hay, véase [Características propias](#eigene-merkmale).

### Pestaña Recepción {#raum-abnahme}

![Pestaña Recepción con oficios y lista de control](bild:raum-abnahme)

Esta pestaña está pensada para trabajar en la obra, también con tableta. Necesita conexión con el servidor.

1. **{{U_GewerkeWaehlen}}:** defina una vez qué oficios afectan a esta sala. Se proponen los oficios de los elementos registrados.
2. Toque un oficio. Debajo aparecen los plazos, la lista de control y los defectos.
3. Responda a los puntos de control con **{{E_Ergebnis_InOrdnung}}**, **{{E_Ergebnis_NichtInOrdnung}}** o **{{E_Ergebnis_Entfaellt}}**. Si algo no es correcto, puede registrar un defecto de inmediato.
4. **{{U_MangelAnlegen}}:** descripción, empresa, plazo y fotos. Marque **{{F_Wesentlich}}** si el defecto impide la recepción.
5. **{{U_AusgefuehrtMelden}}** en cuanto el trabajo esté terminado.
6. **{{U_Abnehmen}}** está reservado a la dirección de obra y a la administración del proyecto. Solo es posible cuando todos los puntos están respondidos y no quedan defectos importantes abiertos. Después, los resultados quedan bloqueados.

Cuando un defecto está corregido, los proyectistas o la dirección de obra lo comunican como subsanado. La dirección de obra lo confirma con **{{U_MangelGeprueft}}**. Una recepción se puede anular indicando el motivo.

**{{A_Checkliste}}** genera una hoja para rellenar en papel; **{{A_Abnahmeprotokoll}}**, los resultados con espacio para firmas.

### Pestaña Historial {#raum-verlauf}

Todos los cambios en esta sala y sus elementos, primero los más recientes. Los cambios de todo el proyecto están en [Evolución](#entwicklung).

## Modelo {#modell}

Aquí se ve el edificio completo de un archivo IFC, con las salas del libro de salas en su interior. No hace falta el programa CAD.

1. Abra el archivo en **{{U_Import}}**, véase [Modelo de edificio (IFC)](#import-ifc).
2. Elija allí **{{U_ModellAblegen}}**. Necesita permiso para modificar los datos de arquitectura. Un archivo con el mismo nombre sustituye la versión anterior.
3. Importe las salas con **{{U_Uebernehmen}}** para que aparezcan en el modelo.

En la vista:

- **{{Typ_Geschoss}}** muestra una sola planta.
- **{{U_Bauteile}}** muestra paredes, forjados y todo lo demás transparentes u opacos, o los oculta.
- **{{U_NurRaumbuch}}** resalta las puertas y ventanas que faltan en el modelo, véase [Diferencias](#modell-unterschiede).
- **Elegir una sala:** haga clic en ella en el dibujo o selecciónela en **{{Typ_Raum}}**. **{{U_RaumOeffnen}}** lleva a sus datos.
- **Girar y ampliar:** como en la [pestaña 3D](#raum-3d), con el ratón o los botones.

Los elementos proceden del archivo; las salas, del libro de salas. Si una sala no coincide con el modelo, uno de los dos no está actualizado. Las salas sin contorno legible no aparecen en la vista; el número se indica encima del dibujo.

El modelo se calcula en el navegador. Con archivos grandes tarda desde unos segundos hasta cerca de un minuto, y una tableta puede llegar a su límite. El modelo no se puede editar.

### Puertas y ventanas que faltan en el modelo {#modell-unterschiede}

Si añade una puerta o una ventana en el libro de salas, todavía no está en el archivo IFC. Por eso la vista compara ambos y resalta lo que solo está en el libro de salas. Lo que ya existe en el modelo no aparece dos veces.

- Los elementos que faltan figuran en una lista debajo del dibujo, cada uno con un enlace a su sala.
- Se comparan el tipo, la pared, la posición y la altura. Si no se ha indicado la distancia en la pared, basta con un elemento del mismo tipo en la misma pared. El dibujo muestra entonces ese elemento en una posición supuesta.
- La sala debe haberse importado de este modelo. La lista indica cuántos elementos no se pudieron comparar.
- No se avisa de los elementos que solo están en el modelo.

El archivo IFC no cambia, tampoco al descargarlo con datos de salas. Añada los elementos en el programa CAD e importe el archivo nuevo; el aviso desaparecerá.

### Datos de salas de vuelta al modelo {#modell-raumdaten}

**{{U_ModellRaumdaten}}** crea una copia del modelo guardado en la que las salas llevan los datos del libro de salas. Basta con el derecho de lectura.

- **Antes** se muestra qué salas están en ambos y cuáles solo en el modelo o solo en el libro de salas. Se vinculan por el identificador (GlobalId), no por el número de sala.
- **Se añaden** conjuntos de propiedades con nombres como `HSRaumbuch_Soll`: datos de la sala, objetivos vigentes, equipamiento técnico, identificador de referencia y código de clasificación, en el idioma indicado en **{{G_Austausch}}**. Lo no indicado se omite y los precios no se incluyen nunca. Las [características propias](#eigene-merkmale) figuran en el conjunto definido para ellas. Si una sala del modelo ya tiene un conjunto ajeno con ese nombre, este no cambia y los valores figuran en `HSRaumbuch_Merkmale`.
- **No cambian** los elementos, la geometría, las mediciones ni las propiedades existentes. Si el modelo ya contiene conjuntos de una vez anterior, solo se sustituyen esos.

Funciona con IFC 2x3, IFC 4 e IFC 4x3.

Su modelo CAD no cambia, y el archivo guardado queda como está. Si un programa CAD incorpora las propiedades del archivo nuevo, y cómo, depende del programa. Los visores IFC las muestran entre las propiedades de la sala.

## Requisitos {#bedarf}

![Requisitos con comparación entre previsto y real](bild:bedarf)

Aquí define cuántas salas de cada tipo se necesitan, si lo desea por edificio y con superficie prevista. La **{{U_SollIst}}** muestra cuántas salas existen ya. Solo se cuentan las salas con tipo asignado. Debajo están las superficies según DIN 277.

**{{U_RaeumeErzeugen}}** crea las salas que faltan. Elija planta, zona, comienzo del número de sala y cantidad. Antes de crearlas ve los números. Las salas reciben el nombre, el uso y la clase de superficie del tipo de sala. La superficie y los valores técnicos quedan vacíos hasta que se planifiquen o lleguen de una [importación](#import). Mientras tanto, la tabla muestra cuántas salas aún no tienen superficie. Si un número ya existe, no se crea ninguna.

## Costes {#kosten}

![Cálculo de costes con sumas por grupo de costes](bild:kosten)

Solo ve esta página si tiene permiso para ver los costes. Todos los precios unitarios son netos. Los grupos de costes se ordenan según la norma alemana DIN 276.

### Dos formas de ver los costes {#kosten-sichten}

- **{{A_Kostenrahmen}}** (al principio): superficies previstas en los requisitos por el índice de costes del tipo de sala.
- **{{A_Kostenberechnung}}** (más adelante): mediciones del libro de salas por los precios unitarios del proyecto.

Son independientes y nunca se suman.

El IVA, el ajuste de precios y los imprevistos se aplican a ambas y se fijan para cada proyecto. Solo los administradores pueden cambiarlos, junto al total con **{{U_ProzenteAendern}}**.

### Mantener los precios {#kosten-preise}

1. En la pestaña **{{Typen_Preisposition}}**, tome la lista de precios de la oficina con **{{U_ZentraleUebernehmen}}**. A partir de ahí, el proyecto trabaja con su propia copia.
2. Añada los precios que falten. La pestaña **{{U_FehlendeAngaben}}** enumera todos los elementos sin precio o sin medición. No están incluidos en la suma.

Los campos más importantes de un precio:

| Campo | Significado |
|---|---|
| **{{F_Preisposition_Schluessel}}** | Composición, tipo o clase a la que se aplica el precio. Vacío significa: todos los elementos de esta clase sin precio propio. |
| **{{F_Kostengruppe}}** | clasificación según DIN 276 |
| **{{F_Gewerk}}**, **{{F_Langtext}}** | para **{{A_Lv}}** y la licitación |
| **{{F_Zaehlweise}}** | «Por cara» para enlucido y pintura. «Elemento compartido» para el núcleo de una pared interior: está registrada en ambas salas y, por tanto, cuenta la mitad en cada una. |

Un elemento puede tener varios precios, por ejemplo hoja y marco de la puerta. Cada puerta se cuenta una vez. Valore la estructura de un forjado **solo en el suelo o solo en el techo**; de lo contrario se cuenta dos veces.

### Exportaciones {#kosten-ausgaben}

El PDF y el Excel contienen sumas y mediciones individuales. **{{A_Lv}}** es un libro de Excel con mediciones y textos por oficio y la columna de precios vacía. Sirve de base para la licitación. Sus precios no están incluidos. Para obtener archivos GAEB, cree una [licitación](#kosten-ausschreibung).

### Licitación con GAEB {#kosten-ausschreibung}

GAEB es el formato habitual en Alemania para intercambiar mediciones y partidas entre proyectistas, programas de licitación y licitadores.

1. Escriba en los precios un texto detallado en **{{F_Langtext}}**. Describe el trabajo a los licitadores. Si falta, solo aparece la denominación.
2. En la pestaña **{{U_Ausschreibung}}**, cree la relación de partidas con **{{U_AusschreibungNeu}}** y elija los oficios. Solo se incluyen los elementos con precio y medición.
3. Descargue el archivo que necesite:

| Archivo | Finalidad | Precios |
|---|---|---|
| **X83** | solicitud de ofertas, para los licitadores | ninguno |
| **X81** | descripción de prestaciones, para seguir trabajando en un programa de licitación | ninguno |
| **X82** | estimación de costes, solo para uso interno | sus precios |

Una licitación queda fijada: los cambios posteriores en salas o precios ya no influyen en ella. Si las mediciones han cambiado, cree una nueva.

**{{U_GaebFassung}}:** El valor predeterminado es 3.3. La versión 3.4, de septiembre de 2026, es más reciente, pero no es compatible con la 3.3. En caso de duda, pregunte al destinatario.

**{{U_AngebotEinlesen}}:** Elija junto a la licitación el archivo X84 del licitador. Para cada partida verá el precio actual y el ofertado, y marcará los precios que debe adoptar el proyecto. Las partidas con discrepancias no se pueden elegir; el motivo figura al lado. Los descuentos no se incluyen. Puede consultar varias ofertas una tras otra, pero no hay cuadro comparativo de precios.

Los pedidos, las modificaciones, la medición en obra y las facturas siguen siendo tarea de un programa de licitación.

## Evolución {#entwicklung}

![Evolución con gráfico y estados guardados](bild:entwicklung)

- **{{U_StaendeVergleichen}}:** con **{{U_StandFesthalten}}** se registran mediciones y costes en un hito, por ejemplo «Proyecto básico». Tras los días de trabajo con cambios, el programa guarda un estado por sí mismo. Después elija dos estados y verá las diferencias por grupo de costes, oficio, edificio, planta, sala o partida.
- **{{U_Aenderungen}}:** ¿quién cambió qué en el periodo elegido? Puede filtrar por persona y clase.

Ambas cosas se pueden exportar a Excel. Los costes solo se incluyen si tiene permiso para verlos.

## Obra {#baustelle}

### Estado de obra {#baustelle-bauablauf}

![Estado de obra: salas y oficios con su estado](bild:baustelle)

La tabla muestra el estado de cada sala y oficio: previsto, ejecutado o recepcionado. Un guion significa que el oficio no afecta a la sala. Marque varias salas para tratarlas juntas:

- **{{U_GewerkeVorschlagen}}** crea los oficios de los elementos registrados.
- **{{U_TermineSetzen}}** fija el inicio y el fin de un oficio.
- **{{U_StandSetzen}}** cambia el estado. Se guarda todo o nada.

### Plazos {#baustelle-termine}

![Plazos como diagrama de barras por oficio](bild:termine)

Para cada oficio, una barra muestra el periodo previsto en todas las salas. La parte azul está ejecutada y la línea discontinua es hoy. **{{U_ImVerzug}}** cuenta las salas cuyo fin previsto ha pasado y que no están ejecutadas. El programa no calcula dependencias entre oficios.

### Defectos {#baustelle-maengel}

Todos los defectos del proyecto, filtrables por edificio, oficio, empresa y estado. El PDF contiene las fotos y sirve para entregarlo a una empresa. Los defectos se registran y editan en la sala, en la pestaña [Recepción](#raum-abnahme).

## Mantenimientos {#wartung}

![Mantenimientos por vencimiento](bild:wartung)

La página muestra por vencimiento todos los elementos con intervalo de mantenimiento o purga. El intervalo se indica en el elemento: equipamiento, radiadores, puertas, detectores de incendio y puntos de toma. Si falta el inicio, pone **{{E_Friststufe_Unbekannt}}**. Marque las entradas realizadas y elija **{{U_ErledigtMelden}}**. Usted fija los intervalos; el programa no establece plazos legales.

## Listados {#listen}

![Listado de salas con fila de filtros](bild:listen)

Los listados muestran un tema en todas las salas, por ejemplo todas las puertas o luminarias.

- **Filtrar y ordenar:** filtre en la fila bajo los encabezados; un clic en un encabezado ordena.
- **{{U_Spalten}}** elige las características que se muestran.
- **{{U_AnsichtSpeichern}}** guarda columnas y filtros para todos los del proyecto.
- **{{U_Sammelaendern}}** da el mismo valor a todas las entradas marcadas. Antes ve cuántas cambian.
- **Excel, PDF y CSV** contienen exactamente lo que muestra el listado.
- **{{A_GlobalId}}** es una columna adicional del listado de salas: el identificador de la sala en archivos IFC, solo de lectura.

## Informes y exportación {#ausgabe}

![Informes y exportación](bild:ausgabe)

Elija primero el alcance: todo el proyecto, un edificio o una planta.

| Exportación | Para qué |
|---|---|
| **{{A_Raumblatt}}** (PDF, Word) | todos los datos de cada sala. El archivo de Word se puede seguir editando. |
| **{{A_Massen}}** (PDF, Excel) | superficies por composición, rodapiés, grupos de puertas, luminarias, bocas de aire |
| **{{A_Sicherheit}}** (PDF) | controles de acceso, contactos y clases de resistencia |
| **{{A_Merkmalliste}}** (Excel) | todas las características, una debajo de otra. La estructura se orienta en VDI 6070; no se garantiza la conformidad. |
| **{{U_Vorlage}}** (Excel) | para rellenar y volver a importar |
| **{{U_Bim}}** | salas con tipo, objetivos y equipamiento, puertas y ventanas, con características y mediciones para programas BIM. Lo no indicado se omite y los costes nunca se incluyen. Geometría 3D solo en [salas procedentes de un modelo IFC](#import-ifc) |
| **{{U_Austausch}}** (JSON) | todos los datos para otros programas |

## Importar {#import}

Toda importación muestra primero una vista previa: ¿qué es nuevo, qué cambia, qué es erróneo? Solo se guarda con **{{U_ImportUebernehmen}}**, y entonces todo o nada. Las salas que faltan en el archivo nunca se eliminan.

### Plantilla de Excel {#import-vorlage}

Descargue la plantilla con los datos existentes, complétela en Excel y vuelva a importarla. Contiene todos los listados y valores de selección. No cambie la columna **ID**: las filas sin ID se crean como nuevas. Si entretanto alguien ha modificado un registro, la vista previa lo indica como error.

### Lista propia (Excel, CSV) {#import-liste}

![Importación de una lista propia con columnas asignadas](bild:import-liste)

Para listas de salas de otras fuentes, por ejemplo el programa de necesidades del promotor:

1. Elija el archivo (`.xlsx` o `.csv`). Guarde antes los archivos `.xls` antiguos como `.xlsx` en Excel.
2. Compruebe la hoja y la fila de los encabezados.
3. Asigne las columnas. El programa reconoce los nombres habituales. El número de sala es obligatorio.
4. **{{U_VorschauErstellen}}** y después aplicar. Las filas con errores se pueden omitir.

El programa convierte las alturas en metros a milímetros. Los edificios, plantas y zonas que falten se crean si tiene permiso para ello.

### Plano CAD (DXF) {#import-dxf}

![Importación de un plano CAD](bild:import-dxf)

1. En el programa CAD, dibuje cada sala como **polilínea cerrada** en una capa propia. El número y el nombre están dentro del contorno como texto o etiqueta.
2. Guarde el plano como **DXF en formato de texto (ASCII)**. HS-Raumbuch no puede leer archivos DWG.
3. Elija el archivo, después la capa de los contornos, la unidad del dibujo y la planta. Compruebe en la vista previa una superficie conocida. Si no coincide, casi siempre la unidad es incorrecta.
4. Con **{{U_WaendeAusUmriss}}** se crea una pared con su longitud por cada lado.

La superficie procede del contorno, también con paredes curvas. Después, la [pestaña 3D](#raum-3d) de la sala muestra el contorno.

### Modelo de edificio (IFC) {#import-ifc}

Se importan edificios, plantas y salas con superficie y altura y, si lo desea, también el mobiliario. Exporte el modelo desde el programa CAD con salas (`IfcSpace`) como `.ifc` o `.ifczip`. Si hay una versión nueva del modelo, vuelva a importarla. Sus demás datos se conservan. Después, la [pestaña 3D](#raum-3d) muestra cada sala por separado con su contorno. Para ver el edificio completo en [Modelo](#modell), guarde el archivo con **{{U_ModellAblegen}}**.

- **Reconocimiento:** las salas se reconocen por su identificador en el modelo (GlobalId), aunque cambie el número. Las salas sin identificador guardado se buscan por edificio y número. Si el número nuevo ya está en uso, la vista previa muestra un error y no cambia nada.
- **Contorno:** se leen cuerpos extruidos en vertical y cuerpos formados por caras planas. La vista previa indica lo que no se ha importado, por ejemplo huecos en la planta.
- **De vuelta al programa CAD:** en el archivo IFC exportado, las salas procedentes de un modelo tienen cuerpo 3D, su posición en el modelo y su identificador. Si se importaron antes de la versión 1.4.0, vuelva a importar el modelo. Las demás salas solo contienen características y mediciones. Si el archivo debe contener el edificio completo, utilice el [modelo con datos de salas](#modell-raumdaten).

## Administración {#verwaltung}

Estas páginas solo las ven los administradores.

### Precios centrales {#preise}

La lista de precios de la oficina como plantilla para todos los proyectos. Los cambios solo surten efecto en un proyecto cuando alguien vuelve a tomar allí los precios. Los buenos precios de un proyecto se pueden devolver desde la página de costes con **{{U_InZentraleUebernehmen}}**.

### Catálogos {#kataloge}

![Catálogos con valores de selección en cuatro idiomas](bild:kataloge)

Todas las listas de selección del programa: usos, composiciones de paredes, suelos y techos, oficios, puntos de control, grupos de costes y más. Cada valor tiene textos en cuatro idiomas. Un valor no se puede eliminar porque puede haber salas que lo usen. En su lugar, desmarque **{{F_Aktiv}}**.

**{{U_VdiTitel}}** importa archivos de fabricantes según VDI 3805, parte 6.

### Usuarios {#benutzer}

![Usuarios, copia de seguridad y certificado](bild:benutzer)

1. **{{U_KontoAnlegen}}:** nombre de usuario, nombre para mostrar y contraseña inicial. Pida a la persona que cambie la contraseña tras iniciar sesión por primera vez.
2. Abra después la cuenta con **{{U_Bearbeiten}}** y asigne en cada proyecto la función, las especialidades y el permiso de costes, véase [Funciones](#rollen).
3. Cuando alguien deje el equipo, desmarque **{{F_Aktiv}}**. Así, el historial conserva el nombre.

Si se ha olvidado una contraseña, un administrador establece aquí una nueva. Si el único administrador ha olvidado la suya, ayuda `HS-Raumbuch.exe /reset-admin` en el servidor.

Debajo están la copia de seguridad y el certificado con fecha de caducidad y huella digital.

## Preguntas frecuentes {#fragen}

**Un campo está en gris.** Le falta el permiso para esa especialidad o el oficio ya está recepcionado.

**La superficie de pared es 0.** Aún no hay paredes, o falta la longitud o la altura.

**Una puerta está en la sala equivocada.** Elimine la asignación, no la puerta, y asígnela a la pared correcta.

**La suma de costes parece demasiado baja.** Compruebe la pestaña **{{U_FehlendeAngaben}}**.

**«Se ha perdido la conexión con el servidor».** La wifi falló un momento o se reinició el servidor. El programa se vuelve a conectar solo. Los datos sin guardar pueden perderse.

**¿Puedo trabajar sin red?** No. Para sótanos sin cobertura, imprima la **{{A_Checkliste}}** vacía e introduzca los resultados más tarde.
