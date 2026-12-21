<p align="center">
  <img src="assets/logo.png" width="104" alt="Icono de Eclipse Connection">
</p>

<h1 align="center">Eclipse Connection</h1>

<p align="center">
  Una aplicación ligera para Windows que mantiene Discord y los programas que elijas funcionando a pesar del bloqueo DPI, sin tocar nada más que esos programas.
</p>

<p align="center">
  <a href="README.md">English</a> · <a href="README.tr.md">Türkçe</a> · <b>Español</b>
</p>

<p align="center">
  <a href="LICENSE">Licencia MIT</a> ·
  Windows 10 / 11 (x64, x86) ·
  .NET Framework 4.8 · WinDivert 2.2.2
</p>

---

## ¿Por qué Eclipse Connection?

- **Sin ping extra.** No hay VPN ni servidor remoto. Tu tráfico sale por tu propia conexión, por la ruta de siempre. La aplicación solo modifica el primer paquete TLS de cada conexión para que el equipo DPI no pueda leerlo.
- **Solo toca tus destinos.** El filtro del kernel ve únicamente los saludos TLS, las consultas DNS y los paquetes iniciales QUIC, y solo los procesa si pertenecen a un programa de tu lista. Los juegos, navegadores y descargas no se ven afectados.
- **Consume poco.** Los hilos duermen hasta que llega un paquete. Al cerrar el panel se libera su memoria y solo queda el icono de la bandeja.
- **Ajustado a tu proveedor.** Türk Telekom, Superonline, Vodafone, TurkNet, Kablonet y otros tienen su propio orden recomendado. Una prueba de un clic encuentra el método que realmente funciona en tu línea y lo selecciona.
- **Se repara solo.** Si las conexiones empiezan a fallar, la aplicación encuentra por sí misma un método que funcione y recuerda el mejor para cada red que uses.
- **Comparte con tu casa.** Los teléfonos, tabletas y otros dispositivos de tu red doméstica pueden acceder a Discord a través de tu PC, aunque el PC sea un equipo de sobremesa conectado por cable Ethernet.
- **Instalación en un clic.** `Kur.bat` descarga, verifica e instala .NET Framework (si falta) y el controlador WinDivert.
- **Totalmente de código abierto.** Licencia MIT, sin bibliotecas de terceros.

## Funciones

| Función | Descripción |
|---|---|
| Panel sencillo | Un botón de encendido, elección de proveedor, tarjeta del método activo y prueba automática en una sola pantalla |
| 7 métodos integrados + personalizado | Tipo de paquete señuelo, TTL, repeticiones, puntos de división y orden configurables a mano |
| Prueba automática | Mide cada método con conexiones TLS reales a Discord, marca al ganador como **MEJOR** y lo selecciona |
| Protección autorreparable | Vigila si las conexiones a los destinos tienen éxito. Si fallan repetidamente, vuelve a probar en segundo plano y cambia a un método que funcione |
| Perfiles por red | Recuerda el mejor método para cada Wi-Fi o red y cambia automáticamente al pasar de una a otra |
| Compartir con la red doméstica | Teléfonos, tabletas y consolas de la misma red acceden a tus aplicaciones de destino usando este PC como servidor DNS |
| Informe de conexión | Diagnostica el DNS, el tipo de bloqueo (DNS, SNI o IP), la distancia al servidor y cada método, y explica el resultado en lenguaje claro |
| Idiomas | Inglés, turco y español. Se elige automáticamente según el idioma de Windows y se puede cambiar en Ajustes |
| Buscar actualizaciones | Manual por defecto. Comprobación diaria opcional que te avisa cuando sale una nueva versión |
| Lista de programas | Discord (Stable, PTB, Canary y su actualizador) viene incluido. Roblox se añade con un clic. Añade cualquier `.exe` junto con sus dominios |
| DNS seguro (DoH) | Los dominios de destino se resuelven mediante Cloudflare, Google, AdGuard u OpenDNS, así las respuestas DNS falsas del proveedor dejan de importar |
| Bloqueo de QUIC | Se descartan los intentos QUIC de los programas de destino, que pasan a usar TCP estable |
| Protección de voz | Envía paquetes UDP señuelo antes del paquete de descubrimiento de IP de la voz de Discord |
| Iniciar con Windows | Usa el Programador de tareas; arranca en la bandeja al iniciar sesión sin aviso de UAC |
| Servicio de Windows | Se instala como servicio con un clic. La protección empieza antes de iniciar sesión y sigue activa con el panel cerrado |
| Registros | Los eventos recientes se ven en el panel y se copian con un clic |

## Cómo funciona

El bloqueo de Discord en Turquía se aplica en dos puntos:

1. **DNS:** El servidor DNS del proveedor devuelve respuestas falsas para las direcciones de Discord.
2. **Inspección SNI (DPI):** Se lee el nombre del servidor sin cifrar (SNI) del primer paquete de una conexión HTTPS y se corta la conexión.

Eclipse Connection usa el controlador [WinDivert](https://reqrypt.org/windivert.html) para capturar solo estos paquetes:

- **TLS ClientHello:** Antes del primer paquete del programa de destino se envía un saludo señuelo (SNI `www.google.com`). El señuelo llega al equipo DPI pero no al servidor: gracias a un TTL bajo, una suma de verificación incorrecta o un número de secuencia no válido, se pierde por el camino o el servidor lo ignora. El paquete real además se divide en partes y, si hace falta, se envía en orden inverso. El equipo DPI ve el nombre señuelo mientras el servidor reconstruye la petición real.
- **DNS:** Las consultas de los dominios de destino se resuelven por DNS sobre HTTPS y la respuesta se entrega directamente al programa. Los resultados se guardan en caché hasta que caducan. Si no se puede llegar a ningún servidor DoH, la consulta va a resolutores en puertos alternativos en los que los proveedores no interfieren: Quad9 `9.9.9.9:9953` y luego Yandex `77.88.8.8:1253` (el método que usa GoodbyeDPI-Turkey).
- **QUIC:** Se descartan los paquetes iniciales QUIC de los programas de destino.

Todo lo que viene después de establecer la conexión (mensajes, vídeo, voz, archivos) fluye sin cambios. Por eso el ping y la velocidad no varían.

En los métodos **Eclipse adaptativo** y **TTL automático**, el TTL del señuelo se calcula a partir del TTL del SYN-ACK del servidor, es decir, según la distancia al servidor. Así el señuelo pasa el equipo DPI pero muere antes de llegar al servidor.

### Autorreparación

Con la protección activa, el motor observa de forma pasiva las respuestas a los saludos que modificó: un ServerHello de TLS significa que el método funciona; un reinicio (RST) o seis segundos de silencio cuentan como fallo. Tras tres fallos seguidos (con un margen de 45 segundos después del arranque o de un cambio de red), la aplicación ejecuta la prueba de métodos en segundo plano, mantiene el método actual si sigue funcionando o cambia al mejor que funcione, y muestra una notificación. Lo reintenta como mucho cada 10 minutos (30 minutos después de un intento fallido). Si prefieres que solo te avise, desactívalo en **Ajustes → Protección**.

### Perfiles por red

Cada red se reconoce por la lista de redes de Windows (o por la dirección física del router) y se guarda con su propio método y resultados de prueba. Cuando eliges un método o ejecutas la prueba, se guarda para la red actual. Al volver a una red, se aplica automáticamente su método guardado. **Olvidar** en Ajustes borra la lista. Se guardan hasta 24 redes.

### Compartir con la red doméstica

Con **Ajustes → Red → Compartir en red doméstica** activado y la protección en marcha, este PC se convierte en un pequeño servidor DNS y proxy SNI para tu red local:

1. El teléfono usa el PC como servidor DNS.
2. Para los dominios de destino (como `discord.com`) el PC responde con su propia dirección; cualquier otro nombre se resuelve con DNS seguro y se responde con normalidad.
3. El teléfono se conecta al PC por el puerto 443. El PC solo lee el nombre del servidor, se conecta al servidor real, aplica la evasión DPI a esa conexión y después transmite los datos cifrados sin mirarlos.

El PC no necesita Wi-Fi ni crea una red Wi-Fi propia. Tu módem o router ya une sus puertos de cable y su Wi-Fi en una sola red doméstica, así que un PC de sobremesa conectado al módem con un cable Ethernet puede dar servicio a un teléfono conectado a la Wi-Fi del módem. Cualquier combinación funciona: PC por cable o Wi-Fi, dispositivos por Wi-Fi o cable.

Cómo conectar un dispositivo:

1. Conéctalo al mismo módem o router que el PC, por Wi-Fi o por cable (no a la red de invitados).
2. Pon como DNS la dirección del PC que muestra la aplicación (Android: **Wi-Fi → Ajustes de IP → Estática → DNS 1**; iPhone: **Wi-Fi → (i) → Configurar DNS → Manual**; otro PC o una consola: sus ajustes IPv4 / DNS). Para cubrir todos los dispositivos a la vez, escribe la dirección del PC como servidor DNS en los ajustes DHCP del router.
3. Desactiva el DNS privado (Android) y cualquier VPN en el dispositivo.
4. Cierra la aplicación por completo y vuelve a abrirla.

Notas: el PC debe seguir encendido y con la protección activa. Solo las conexiones a las aplicaciones de tu lista pasan por el PC; todo lo demás se conecta directamente. Es posible que el chat de voz no funcione en otros dispositivos. Windows debe considerar la red como **Privada** (la regla del firewall se limita a redes privadas y a la subred local); la aplicación te avisa si es **Pública**. Para cambiarla: **Configuración → Red e Internet → Ethernet → Tipo de perfil de red → Red privada** (en Wi-Fi: **Wi-Fi → tu red → Tipo de perfil de red**). Dar al PC una dirección fija (reserva DHCP en el router) mantiene la configuración tras los reinicios.

### Informe de conexión

**Ajustes → Mantenimiento → Informe de conexión** pausa la protección durante un minuto aproximadamente y comprueba:

- cada proveedor DoH, los puertos alternativos, el DNS normal y el DNS del sistema (y si este devuelve una página de bloqueo);
- una conexión TLS directa a Discord comparada con un nombre de control en el mismo servidor, lo que distingue un bloqueo SNI de un descarte silencioso o un bloqueo por IP;
- la distancia al servidor (TTL) y el TTL automático del señuelo;
- todos los métodos, uno por uno.

Termina con un resumen en lenguaje claro. El informe no contiene datos personales (ni IP local, ni nombre del equipo, ni nombre de usuario), así que puedes compartirlo sin problema al pedir ayuda.

## Métodos

| Método | Qué hace | Equivalente aproximado en GoodbyeDPI |
|---|---|---|
| **Eclipse adaptativo** | Señuelo con TTL según la distancia (TTL 5 si no se conoce), división en el byte 2 y en el centro del SNI, orden inverso | `-5 --set-ttl 5` más división SNI |
| **TTL 5 clásico** | Señuelo con TTL 5, división en el byte 2, orden inverso | `--set-ttl 5 -e 2 --reverse-frag` |
| **TTL automático** | Señuelo solo a una distancia segura, división inversa en el byte 2 | `-5` |
| **Mezcla profunda** | Señuelo con suma de verificación incorrecta y número de secuencia pasado, división inversa | `-9` |
| **TTL 3 corto** | Solo señuelo con TTL 3, sin división | `--set-ttl 3` |
| **División ligera** | Sin señuelo, una sola división en el centro del SNI | división `-e` |
| **Orden inverso** | Sin señuelo, varias divisiones en orden inverso | `--reverse-frag` |
| **Personalizado** | Todo a mano: tipo de señuelo, TTL (1–20), repeticiones (1–5), puntos de división (como `2,sni`), orden inverso | — |

Los puntos de división personalizados aceptan una posición en bytes (`1`–`1400`), `sni` (centro del nombre del servidor) y `host` (inicio del nombre del servidor).

## Recomendaciones por proveedor

Al elegir tu proveedor, los métodos se prueban en el orden siguiente y el primero se marca como **RECOMENDADO**.

| Proveedor | Orden recomendado |
|---|---|
| No lo sé / Otro | Eclipse adaptativo → TTL 5 clásico → TTL automático → TTL 3 corto |
| Türk Telekom | TTL 5 clásico → Eclipse adaptativo → TTL automático → TTL 3 corto |
| Turkcell Superonline | TTL automático → Mezcla profunda → TTL 3 corto → Eclipse adaptativo |
| Vodafone Net | TTL 5 clásico → Eclipse adaptativo → Mezcla profunda → TTL automático |
| TurkNet | Eclipse adaptativo → División ligera → Orden inverso → TTL 5 clásico |
| Kablonet / Türksat | Eclipse adaptativo → TTL 5 clásico → TTL automático → Mezcla profunda |
| Millenicom, D-Smart y otros revendedores | TTL 5 clásico → Eclipse adaptativo → TTL automático → TTL 3 corto |
| Línea móvil o módem | Eclipse adaptativo → Mezcla profunda → TTL 5 clásico → TTL automático |

> Durante el desarrollo, una medición en una línea doméstica de Turquía mostró que el equipo DPI reiniciaba la conexión entre 10 y 15 ms después de ver `discord.com` en el SNI. Los señuelos con un TTL entre 3 y 8 lo superaban, mientras que la división sola y los señuelos con suma de verificación incorrecta no. Estos órdenes son puntos de partida basados en esa medición y en la experiencia de la comunidad. Los proveedores cambian a menudo su configuración DPI y los resultados pueden variar por región incluso con el mismo proveedor. Para una respuesta definitiva, pulsa **Buscar automáticamente el mejor método**. La prueba elige el método mejor clasificado que funciona en tu línea y muestra los resultados en milisegundos en la pestaña **Métodos**.

## Instalación

**Requisitos:** Windows 10 u 11 (64 o 32 bits) y una cuenta de administrador. Los equipos ARM64 no son compatibles porque WinDivert no tiene controlador para ARM64.

### Con el paquete publicado (recomendado)

1. Descarga `EclipseConnection-1.1.0.zip` desde la página de [Releases](../../releases) y extráelo.
2. Haz doble clic en `Kur.bat` y acepta el aviso de administrador.
3. Cuando se abra el panel, pulsa el botón de encendido. La primera vez se recomienda pulsar **Buscar automáticamente el mejor método**.

Actualizar desde 1.0.0: ejecuta el nuevo `Kur.bat`. Se conservan tus ajustes, programas y el modo de servicio.

### Desde el código fuente

Descarga el repositorio con **Code → Download ZIP** o `git clone` y ejecuta `Kur.bat`. Si no hay un binario compilado, la aplicación se compila desde el código durante la instalación. El compilador viene con .NET Framework, así que no hace falta Visual Studio ni otras herramientas.

### ¿Qué hace Kur.bat?

1. Pide permiso de administrador.
2. Comprueba la arquitectura del procesador (se admiten x64 y x86).
3. Si falta .NET Framework 4.7.2 o posterior, descarga .NET Framework 4.8 de Microsoft, verifica la firma de Microsoft y lo instala en silencio.
4. Descarga WinDivert 2.2.2 de su versión oficial en GitHub y compara el SHA-256 del archivo y de cada fichero con valores fijados en el código. Si no coinciden, la instalación se detiene.
5. Compila la aplicación desde el código si no hay un binario compilado.
6. Instala la aplicación en `C:\Program Files\Eclipse Connection`, crea accesos directos en el menú Inicio y el escritorio y la añade a **Aplicaciones y características**.
7. Si hay una versión anterior instalada, la detiene, la actualiza y reinicia su servicio. Tus ajustes se conservan.

Los mensajes de instalación siguen el idioma de Windows (inglés, turco o español).

## Uso

| Pestaña | Contenido |
|---|---|
| **Conexión** | Botón de encendido, elección de proveedor, método activo y prueba automática |
| **Métodos** | Todos los métodos, resultados de las pruebas, etiquetas **MEJOR** y **RECOMENDADO**, editor del método personalizado |
| **Programas** | Programas tunelizados. Cada uno se activa o desactiva con un clic; se pueden añadir nuevos |
| **Ajustes** | Idioma, inicio, servicio, autorreparación, perfiles por red, DNS, QUIC, protección de voz, compartir con la red doméstica, actualizaciones, informe de conexión, registros |

Cerrar el panel no cierra la aplicación; sigue funcionando en la bandeja. Para salir, haz clic derecho en el icono de la bandeja y elige **Salir**. Con el panel abierto, `Ctrl+1`…`Ctrl+4` cambian de pestaña.

### Añadir otro programa

**Programas → Añadir programa…**:

- **Nombre visible:** El nombre que aparece en la lista.
- **Archivo del programa:** Nombres de archivo como `Spotify.exe` o finales de ruta como `Discord\Update.exe`, separados por comas. **Examinar…** te permite elegir uno.
- **Dominios (opcional):** Dominios que se resuelven con DNS seguro. Los subdominios se incluyen automáticamente. También son los nombres que responde la función de compartir con la red doméstica.

Con **Aplicar también en navegadores** activado, la protección se aplica a los dominios de la lista sin importar qué programa se conecte a ellos (por ejemplo, discord.com en un navegador).

### Actualizaciones

La búsqueda de actualizaciones está **desactivada por defecto**: la aplicación nunca se conecta a GitHub por su cuenta a menos que lo permitas.

- **Ajustes → Actualizaciones → Buscar** pide confirmación, luego se conecta una vez a `api.github.com` y te dice si hay una versión más reciente.
- **Buscar actualizaciones automáticamente** hace lo mismo como mucho una vez al día. Cuando sale una nueva versión, el panel y una notificación de la bandeja dicen *"Hay una nueva versión de la aplicación. Actualice para disfrutar de la mejor experiencia."* Al hacer clic se abre la página de la versión en tu navegador.

La petición solo incluye la versión de la aplicación en su User-Agent. Las actualizaciones nunca se descargan ni se instalan automáticamente.

### Idioma

El idioma se toma de Windows: si Windows está en turco o en español se usa ese idioma; con cualquier otro idioma se usa el inglés. En **Ajustes → General → Idioma** puedes elegirlo a mano.

### Modo de servicio

Con **Ajustes → Ejecutar como servicio de Windows** activado, la protección pasa a un servicio de Windows llamado `EclipseConnection`. El servicio arranca con el equipo, se reinicia solo si falla y sigue funcionando con el panel cerrado. El panel controla entonces el servicio: el botón de encendido lo inicia o lo detiene y los cambios de ajustes se aplican al momento. La autorreparación, los perfiles por red y la función de compartir con la red doméstica también funcionan dentro del servicio.

### Línea de comandos

| Parámetro | Descripción |
|---|---|
| `--autostart` | Se usa al iniciar sesión. No muestra el panel si **Iniciar en silencio en la bandeja** está activado |
| `--uninstall` | Desinstala tras pedir confirmación. Con `--quiet`, desinstala en silencio |
| `--service` | Lo usa el servicio de Windows. No lo ejecutes a mano |

## Desinstalación

Basta con una de estas opciones:

- Ejecuta `Kaldir.bat` del paquete.
- Quita **Eclipse Connection** desde **Configuración → Aplicaciones → Aplicaciones instaladas**.

El desinstalador elimina el servicio, la tarea de inicio, la regla del firewall, los accesos directos, los ajustes y la carpeta del programa. También detiene el controlador WinDivert.

## Compilar desde el código

```powershell
.\build.bat
.\build.bat -Package
```

- La salida va a `build\`. Los archivos de WinDivert se verifican y se colocan en `build\x64` y `build\x86`.
- Para ejecutarla directamente desde `build\`, copia `WinDivert.dll` y `WinDivert64.sys` (en Windows de 32 bits, `WinDivert32.sys` de la carpeta `x86`) junto al exe. Por seguridad, **Servicio de Windows** e **Iniciar con Windows** solo se pueden activar en una aplicación instalada en `Program Files`, porque inician la aplicación con permisos de administrador.
- `-Package` crea el paquete `dist\EclipseConnection-1.1.0.zip` y muestra su SHA-256.
- La compilación usa el compilador de .NET Framework incluido en Windows (`csc.exe`, C# 5).
- `.github/workflows/build.yml` compila en cada envío. Al enviar una etiqueta que empiece por `v` (como `v1.1.0`), el paquete se sube automáticamente a GitHub Releases.

### Estructura del proyecto

```
assets/            Icono y logotipo
scripts/           Scripts de compilación e instalación (lang.ps1 contiene los textos de instalación)
src/Engine.cs      Motor de paquetes: división TLS, señuelos, DNS, QUIC, vigilancia de estado
src/Host.cs        Ejecuta el motor con autorreparación, perfiles por red y uso compartido
src/Strategy.cs    Métodos y recomendaciones por proveedor
src/Prober.cs      Prueba automática
src/Report.cs      Informe de conexión
src/Network.cs     Identificación de redes y perfiles por red
src/Lan.cs         Compartir con la red doméstica: servidor DNS, proxy SNI, regla del firewall
src/Updater.cs     Búsqueda de actualizaciones
src/Lang.cs        Textos en inglés, turco y español
src/Doh.cs         Cliente DNS sobre HTTPS
src/Dns.cs         Mensajes DNS y caché
src/Owners.cs      Averigua a qué programa pertenece una conexión
src/Tls.cs         Análisis de TLS ClientHello y saludo señuelo
src/Packet.cs      Cabeceras IPv4/IPv6, TCP y UDP
src/Native.cs      Definiciones de WinDivert y de la API de Windows
src/ServiceHost.cs Servicio de Windows
src/SystemTools.cs Tarea de inicio, instalación del servicio, desinstalador
src/Ui/            Panel, icono de la bandeja y diálogos
Kur.bat            Instalación en un clic
Kaldir.bat         Desinstalación
build.bat          Compilación
```

## Preguntas frecuentes

**Mi antivirus muestra una advertencia.**
WinDivert es un controlador que puede capturar y modificar paquetes de red, por lo que algunos antivirus lo marcan como "RiskTool" o "HackTool". Los archivos de WinDivert instalados son idénticos a la versión oficial y se verifican con SHA-256. También puedes compilar la aplicación tú mismo desde el código.

**¿Funciona junto con GoodbyeDPI, zapret o herramientas similares?**
No las ejecutes a la vez. Ambas herramientas intentan modificar los mismos paquetes y las conexiones se rompen. Eclipse Connection no se activa mientras `goodbyedpi.exe` o `winws.exe` (zapret) estén en ejecución y muestra un aviso. En modo servicio, la protección se activa sola en menos de un minuto después de cerrar la otra herramienta. Si instalaste GoodbyeDPI como servicio, quita primero ese servicio con su propio script de desinstalación. Un controlador WinDivert 2.x que haya dejado otra herramienta no da problemas. Si sigue cargado un controlador 1.x antiguo, la aplicación lo detiene y lo vuelve a intentar; si no lo consigue, el panel muestra el error `654` y basta con reiniciar el equipo.

**¿Afecta al ping o a la velocidad de descarga?**
No. El tráfico no pasa por ningún otro servidor. Solo se procesa el primer paquete de cada conexión.

**Discord se abre pero el chat de voz no conecta.**
Activa **Ajustes → Protección de voz**.

**Mi teléfono no se conecta mediante la función de compartir con la red doméstica.**
Comprueba que la aplicación muestra la dirección del PC en verde, que Windows considera la red como **Privada**, que el DNS del teléfono es exactamente esa dirección y que el DNS privado y la VPN están desactivados en el teléfono. Algunos routers aíslan entre sí a los clientes Wi-Fi ("aislamiento AP" o "red de invitados") o separan en redes distintas los dispositivos Wi-Fi y los de cable; ahí no puede funcionar.

**Mi PC no tiene Wi-Fi (un sobremesa con cable). ¿Puede compartir?**
Sí. El PC nunca emite Wi-Fi; eso lo hace el módem. Conecta el PC al módem o router con un cable Ethernet, conecta el teléfono a la Wi-Fi del módem y sigue los pasos anteriores. La única configuración que no funciona es la de un PC que marca la conexión a Internet él mismo (conexión PPPoE en el PC con el módem en modo puente): entonces no hay red doméstica entre el PC y los demás dispositivos, y la aplicación muestra "No hay red doméstica".

**Ningún método funciona.**
Cambia el proveedor de **DNS seguro**, repite la prueba y después genera un **informe de conexión**: su resumen indica si el bloqueo es a nivel de DNS, SNI o IP. Un bloqueo por IP no se puede resolver modificando paquetes localmente; hace falta una VPN.

**Algunas webs van más lentas.**
Por defecto solo se ven afectados los programas de la lista. Si **Aplicar también en navegadores** está activado y un navegador va lento, prueba un método sin señuelos TTL (División ligera, Orden inverso).

**Aparece un error de que no se pudo cargar el controlador.**
El código de error del panel indica el motivo: `577` no se pudo verificar la firma del controlador, `1275` un software de seguridad bloqueó el controlador, `1753` el servicio Motor de filtrado de base (BFE) de Windows no está en ejecución. WinDivert está firmado y funciona con el Arranque seguro (Secure Boot) activado.

**¿Dónde están los ajustes y los registros?**
En `%ProgramData%\Eclipse Connection`: `config.ini`, `panel.log`, `service.log`. Solo los administradores pueden escribir en esta carpeta.

## Seguridad y privacidad

- Sin telemetría, anuncios ni servidores remotos. Las únicas conexiones que la aplicación hace por su cuenta son consultas DNS al proveedor DoH que elijas (o, si no responde, a los puertos alternativos de Quad9 y Yandex), conexiones de prueba a Discord durante la prueba automática, la autorreparación y el informe de conexión, y —solo si lo permites— una única petición a `api.github.com` para buscar actualizaciones.
- La función de compartir con la red doméstica está desactivada por defecto. Cuando está activa, solo escucha en direcciones privadas, solo responde a dispositivos de la misma subred local, solo reenvía los dominios de tu lista y la regla del firewall de Windows se limita a la aplicación, a la subred local y a las redes privadas.
- La aplicación se instala en `Program Files` y sus ajustes se guardan en una carpeta en la que solo pueden escribir los administradores, así que un usuario sin privilegios no puede manipular archivos que se ejecutan como administrador.
- Cada archivo descargado durante la instalación se verifica: hashes SHA-256 fijos para WinDivert y la firma Authenticode de Microsoft para .NET Framework.
- El motor de paquetes solo captura paquetes salientes. El tráfico entrante se lee de una copia, solo para medir la distancia (TTL) y el estado de las conexiones; nunca se retiene ni se modifica. El filtro usa `!impostor` para que el motor nunca vuelva a capturar sus propios paquetes.
- El informe de conexión no contiene la IP local, el nombre del equipo ni el nombre de usuario. Los registros y los nombres de red guardados se quedan en tu PC.

## Licencia

Eclipse Connection se distribuye bajo la [Licencia MIT](LICENSE).

[WinDivert](https://github.com/basil00/WinDivert), usado durante la instalación, es © basil00 y tiene licencia LGPL-3.0 (o GPL-2.0). Se distribuye sin modificar; su licencia está en `WinDivert-LICENSE.txt`, en la carpeta de instalación.

## Agradecimientos

Gracias a [GoodbyeDPI](https://github.com/ValdikSS/GoodbyeDPI), [GoodbyeDPI-Turkey](https://github.com/cagritaskn/GoodbyeDPI-Turkey) y [zapret](https://github.com/bol-van/zapret) por abrir camino en las técnicas de evasión DPI, y a [WinDivert](https://github.com/basil00/WinDivert). Eclipse Connection no contiene código de estos proyectos.

## Aviso legal

Este software solo modifica el tráfico de red en tu propio equipo y nunca lo desvía a otro servidor. Es tu responsabilidad asegurarte de que su uso cumple las leyes de tu país y las condiciones de servicio de tu proveedor. El software se ofrece "tal cual", sin ninguna garantía.
