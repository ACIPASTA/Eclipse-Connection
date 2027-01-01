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
- **Cuidadoso con todo lo demás.** Si añades un navegador, solo reciben el método completo los sitios que lo necesitan. Los demás se abren con un método ligero medido en tu propia línea, así que sus estilos, imágenes y vídeos siguen cargando.
- **Muestra cómo va tu conexión.** Se miden la latencia, la variación, la pérdida de paquetes, el DNS y los cortes, se explican con frases sencillas y se guardan como historial en tu PC. También puedes ver qué programas usan la red.
- **Comparte con tu casa.** Los teléfonos, tabletas y otros dispositivos de tu red doméstica pueden acceder a Discord a través de tu PC, aunque el PC sea un equipo de sobremesa conectado por cable Ethernet.
- **Instalación con un solo archivo.** Descarga el programa Setup y ejecútalo; el controlador WinDivert va dentro. El Setup de una versión nueva elimina la anterior, conserva tus ajustes e instala la nueva.
- **Totalmente de código abierto.** Licencia MIT, sin bibliotecas de terceros.

## Funciones

| Función | Descripción |
|---|---|
| Panel sencillo | Un botón de encendido, elección de proveedor, tarjeta del método activo y prueba automática en una sola pantalla |
| 14 métodos integrados + personalizado | Tipo de paquete señuelo, TTL, repeticiones, puntos de división, orden, saludo copiado, envoltura, máscara de nombre y secuencia solapada configurables a mano |
| Prueba automática | Mide cada método con conexiones TLS reales a Discord, marca al ganador como **MEJOR** y lo selecciona |
| Análisis a fondo | Si los métodos integrados no bastan, prueba 78 combinaciones en tu línea, compara las que funcionan y guarda la mejor como método personalizado |
| Protección contra cortes falsos | Reconoce los paquetes de desconexión (RST) falsificados por la red y los retiene mientras responde el servidor real |
| Prueba de velocidad | Descarga, subida, ping y variación. Guarda los últimos 10 resultados y compara con y sin protección en un clic |
| Latencia de Discord en vivo | Ping, variación y pérdida hacia Discord con un pequeño gráfico en la pestaña Conexión |
| Supervisión de red | Mide la latencia, la variación, la pérdida de paquetes, el DNS y las interrupciones, da una puntuación con sus motivos y dice con palabras sencillas si el problema está en casa, en el proveedor, en el DNS o en un solo servidor |
| Historial de conexión | Periodos de un día, una semana, un mes o a tu elección, con gráficos, comparación con el periodo anterior, tabla por días y cronología de eventos |
| Tráfico por programa | Muestra los programas que usan la red con sus conexiones y, cuando Windows lo permite, las cantidades medidas. Solo muestra: nunca bloquea ni cierra nada |
| Protección autorreparable | Vigila si las conexiones a los destinos tienen éxito. Si fallan repetidamente, vuelve a probar en segundo plano y cambia a un método que funcione |
| Método ligero en otros sitios | Los sitios fuera de tu lista que abre un navegador de la lista reciben el tratamiento más ligero que funciona en tu línea. Si un sitio da problemas, solo cambia el trato de ese sitio |
| Perfiles por red | Recuerda el mejor método para cada Wi-Fi o red y cambia automáticamente al pasar de una a otra |
| Compartir con la red doméstica | Teléfonos, tabletas y consolas de la misma red acceden a tus aplicaciones de destino usando este PC como servidor DNS |
| Informe de conexión | Diagnostica el DNS, el tipo de bloqueo (DNS, SNI o IP), la distancia al servidor y cada método, y explica el resultado en lenguaje claro |
| Idiomas | Inglés, turco y español. Se elige automáticamente según el idioma de Windows y se puede cambiar en Ajustes |
| Buscar actualizaciones | Manual por defecto. Comprobación diaria opcional que te avisa cuando sale una nueva versión |
| Lista de programas | Discord (Stable, PTB, Canary, con su actualizador y su motor de voz) viene incluido. Roblox se añade con un clic. Añade cualquier `.exe` junto con sus dominios |
| DNS seguro (DoH) | Los dominios de destino se resuelven mediante Cloudflare, Google, AdGuard u OpenDNS, así las respuestas DNS falsas del proveedor dejan de importar. Si un proveedor no responde, otro lo releva en cerca de medio segundo |
| Servidores multimedia cercanos | Cuando se cifran todas las consultas DNS o se comparten con tu casa, los nombres fuera de tu lista se preguntan al proveedor que encuentra los servidores de imágenes y vídeos más cercanos |
| Bloqueo de QUIC | QUIC se rechaza al instante en los dominios de destino y en Discord, que pasan a usar TCP estable sin esperar. Los demás sitios que abre un navegador de la lista siguen usando QUIC |
| Protección de voz | Envía paquetes UDP señuelo antes del paquete de descubrimiento de IP de la voz de Discord |
| Iniciar con Windows | Usa el Programador de tareas; arranca en la bandeja al iniciar sesión sin aviso de UAC |
| Servicio de Windows | Se instala como servicio con un clic. La protección empieza antes de iniciar sesión y sigue activa con el panel cerrado |
| Registros | Los eventos recientes se ven en el panel y se copian con un clic |

## Cómo funciona

El bloqueo de Discord en Turquía se aplica en dos puntos:

1. **DNS:** El servidor DNS del proveedor devuelve respuestas falsas para las direcciones de Discord.
2. **Inspección SNI (DPI):** Se lee el nombre del servidor sin cifrar (SNI) del primer paquete de una conexión HTTPS y se corta la conexión.

Eclipse Connection usa el controlador [WinDivert](https://reqrypt.org/windivert.html) para capturar solo estos paquetes:

- **TLS ClientHello:** Antes del primer paquete del programa de destino se envía un saludo señuelo (SNI `www.google.com`). El señuelo llega al equipo DPI pero no al servidor: gracias a un TTL bajo, una suma de verificación incorrecta, un número de secuencia no válido, una firma MD5 o la falta del indicador ACK, se pierde por el camino o el servidor lo ignora. En algunos métodos el señuelo es una copia de la petición real con otro nombre, así el equipo DPI no puede distinguirlo por tamaño ni contenido. El paquete real además se divide en partes y, si hace falta, se envía en orden inverso. El equipo DPI ve el nombre señuelo mientras el servidor reconstruye la petición real.
- **DNS:** Las consultas de los dominios de destino se resuelven por DNS sobre HTTPS y la respuesta se entrega directamente al programa. Los resultados se guardan en caché hasta que caducan. Si el proveedor que elegiste no responde rápido, se pregunta también a los demás. Si no se puede llegar a ningún servidor DoH, la consulta va a resolutores en puertos alternativos en los que los proveedores no interfieren: Quad9 `9.9.9.9:9953` y luego Yandex `77.88.8.8:1253` (el método que usa GoodbyeDPI-Turkey). Si tampoco responden, se usa una respuesta que haya caducado hace menos de una hora. Los nombres de los dispositivos de tu casa (como `.local` y `.lan`) se quedan siempre en tu router, incluso cuando se cifran todas las consultas DNS.
- **HTTP:** La línea `Host` de las peticiones sin cifrar (puerto 80) de los programas de destino se oculta con los mismos métodos.
- **QUIC:** Se lee el nombre del servidor que va dentro del primer paquete QUIC. En los dominios de destino y en Discord el intento se rechaza con un mensaje ICMP, y el programa pasa a TCP al instante. El QUIC hacia otros sitios pasa sin cambios, salvo que ese sitio haya necesitado el método completo.
- **RST falso:** Se comprueban los paquetes de desconexión que llegan de los puertos 443 y 80 (ver más abajo).

Todo lo que viene después de establecer la conexión (mensajes, vídeo, voz, archivos) fluye sin cambios. Por eso el ping y la velocidad no varían.

En los métodos **Eclipse adaptativo** y **TTL automático**, el TTL del señuelo se calcula a partir del TTL del SYN-ACK del servidor, es decir, según la distancia al servidor. Así el señuelo pasa el equipo DPI pero muere antes de llegar al servidor.

### Autorreparación

Con la protección activa, el motor observa de forma pasiva las respuestas a los saludos que modificó: un ServerHello de TLS significa que el método funciona; un reinicio (RST) o seis segundos de silencio cuentan como fallo. Tras tres fallos seguidos en dominios de destino, la aplicación comprueba primero en silencio si el método actual sigue llegando a Discord. Si llega, no se interrumpe nada. Si no llega, prueba todos los métodos en segundo plano mientras la protección sigue activa, cambia al mejor que funcione y muestra una notificación. Lo reintenta como mucho cada 10 minutos (30 minutos después de un intento fallido). Si prefieres que solo te avise, desactívalo en **Ajustes → Protección**. Los problemas con sitios fuera de tu lista nunca inician una prueba.

### Método ligero en otros sitios

El método completo está pensado para sitios bloqueados. Algunos servidores corrientes no aceptan sus señuelos o sus primeros fragmentos muy pequeños, y entonces la página se abre sin estilos, imágenes o vídeos. Por eso los sitios fuera de tu lista que abre un navegador de la lista se tratan de otra manera:

1. La aplicación mide a qué distancia está el filtro en tu línea usando los servidores de Discord. Tarda unos segundos tras activar la protección y se repite cada seis horas aproximadamente.
2. Los demás sitios reciben un único señuelo que llega justo hasta el filtro y muere mucho antes del servidor. La petición real se envía entera y sin cambios.
3. Si un sitio sigue sin responder, solo ese sitio pasa al método completo o deja de tocarse, y se recuerda durante seis horas.

Con **Ajustes → Red → Método ligero en otros sitios** desactivado, todos los sitios reciben el método elegido, como en las versiones anteriores.

> El método ligero llegó en la versión 1.3.0. Se desarrolló con mediciones de una línea doméstica de Turquía, se comprobó con pruebas automáticas y una red simulada de 380 sitios, y después se usó en esa misma línea: Discord conectó y las páginas se cargaron completas en un navegador de la lista. Aún no se ha probado con otros proveedores. Si un sitio te da problemas, abre una incidencia con un informe de conexión.

### Servidores multimedia cercanos

Los sitios grandes guardan sus imágenes y vídeos en servidores de todo el mundo, y el proveedor DNS al que preguntas decide cuál te toca. Con **Cifrar todas las consultas DNS** o **Compartir en red doméstica** activado, la aplicación compara los cuatro proveedores DoH cada seis horas aproximadamente, midiendo lo rápido que responden diez servidores multimedia conocidos. Si otro proveedor encuentra servidores claramente más cercanos, los nombres fuera de tu lista se le preguntan a él. Los dominios de destino usan siempre el proveedor que elegiste. Se puede desactivar en **Ajustes → Red**.

### Análisis a fondo

**Métodos → Análisis a fondo** es para líneas en las que los métodos integrados no funcionan o cuando buscas algo mejor. Combina distintos valores de TTL, tipos de señuelo, puntos de división y órdenes, y prueba 78 ajustes contra los servidores de Discord. Los ocho mejores que funcionan se miden tres rondas más; se prefieren los ajustes con margen de seguridad frente a los que funcionan por poco. El ganador se guarda como método **Personalizado** y se selecciona. La protección se pausa durante el análisis y puedes pulsar **Detener** en cualquier momento. Si lo detienes, tu método actual no cambia.

### Protección contra cortes falsos

Algunos equipos DPI cortan la conexión con un paquete RST falsificado que finge venir del servidor. Ese paquete recorre otro camino, así que su TTL también es distinto. La aplicación compara el TTL del SYN-ACK del servidor con el del RST y retiene el paquete si difieren en más de tres. Si el servidor real responde, el paquete falso se descarta. Si no llega nada en 1,5 segundos, se devuelve al programa para que pueda reintentarlo al momento en lugar de esperar. Solo se aplica a conexiones de destino que la aplicación acaba de tratar; cualquier otro RST se entrega al instante y sin cambios. Algunos equipos DPI copian el TTL del servidor en el paquete falso (el de la línea de desarrollo lo hace); ahí esta protección no tiene efecto y son los métodos de evasión los que hacen el trabajo. Se puede desactivar en **Ajustes → Protección**.

### Prueba de velocidad

La pestaña **Velocidad** mide tu conexión desde la aplicación: primero ping y variación, y después unos ocho segundos de descarga y otros tantos de subida. El servidor de medición es Cloudflare (`speed.cloudflare.com`) y solo se contacta cuando pulsas **Iniciar**. Una prueba usa entre 10 y 350 MB según tu línea, así que ten cuidado con las conexiones de datos limitados. Si Cloudflare limita temporalmente las pruebas desde tu conexión, la aplicación se detiene al instante y te dice cuándo volver a intentarlo.

**Comparar con y sin** mide la velocidad con la protección activa, luego con la protección en pausa un momento, y muestra la diferencia. Diferencias de unos pocos puntos son variación normal de la línea. Los últimos 10 resultados se guardan en tu PC con su fecha y el estado de la protección, y **Borrar** los elimina.

### Latencia de Discord en vivo

Con el panel abierto en la pestaña **Conexión**, se hace ping a `gateway.discord.gg` cada dos segundos y se muestran la latencia mediana, la variación y la pérdida. Con el panel cerrado este gráfico no se actualiza. Los servidores de voz dependen de la región, así que el ping de la pantalla de voz de Discord puede ser distinto.

### Supervisión de red

**Red → Estado** muestra cómo va tu conexión. Mientras la aplicación está en marcha, envía un pequeño ping a tu router, a Cloudflare DNS (`1.1.1.1`), a Google DNS (`8.8.8.8`), a un servidor externo (`gateway.discord.gg` si no lo cambias) y, si la escribes, a una dirección propia. Una vez por minuto mide además una consulta DNS al servidor DNS que usa Windows. El intervalo puede ser de 5, 10, 30 o 60 segundos; por defecto son 10.

La puntuación abarca los últimos diez minutos. Empieza en 100 y solo baja por valores medidos:

| Valor medido | Puntos perdidos |
|---|---|
| Latencia media | ninguno hasta 40 ms, 25 desde 250 ms |
| Variación | ninguno hasta 5 ms, 20 desde 60 ms |
| Pérdida de paquetes | 35 desde el 10 % |
| Constancia (parte de las medidas lejos del valor habitual) | ninguno hasta el 5 %, 10 desde el 30 % |
| Interrupciones | 5 por cada una, más la parte del tiempo sin conexión |

La latencia y la variación se toman del más rápido de los dos servidores DNS públicos, y un servidor que no responde en absoluto no se cuenta mientras el otro funcione; así un solo servidor bloqueado no baja la puntuación. Una interrupción se cuenta solo tras tres rondas fallidas seguidas, y la suspensión del equipo o un cambio de hora se anotan como pausa, no como corte.

Tras una hora de medidas, los valores se comparan con lo normal en esa red. La aplicación avisa entonces de una latencia inusualmente alta, pérdida de paquetes, una línea inestable, un DNS lento o que falla, un solo servidor lento cuando el resto va bien y la hora del día en que la conexión empeora una y otra vez. Según cómo responda tu router, indica si la causa está probablemente dentro o fuera de casa.

Se desactiva en **Ajustes → Supervisión de red → Medir la conexión**. Los servidores, el intervalo y el tiempo que se guarda el historial están en **Servidores e historial**.

### Historial de conexión

**Red → Historial** guarda un registro por minuto: latencia media, mínima y máxima, variación, pérdida de paquetes, tiempo del DNS, interrupciones y puntuación. Puedes ver un día, 7 días, 30 días o las fechas que elijas; las flechas pasan al periodo anterior y al siguiente. Los gráficos, la comparación con el periodo anterior, la tabla por días y la cronología de eventos (conexión perdida y restablecida, latencia alta, pérdida de paquetes, fallo de DNS, inestabilidad) muestran qué pasó y cuándo.

Los registros son pequeños archivos de texto en tu PC, unos 100 KB al día, y se guardan 90 días por defecto (7, 30, 90 o 180). Los días más antiguos se borran solos, las líneas dañadas se omiten y **Borrar historial** lo elimina todo. Tu dirección propia y el nombre de tu red no se escriben en ellos. Solo se registra mientras la aplicación está en la bandeja o con el panel abierto; el servicio de Windows por sí solo no mide.

### Tráfico por programa

**Red → Tráfico** muestra los programas que usan la red: nombre, número de proceso (PID), ubicación del archivo, dirección y puerto remotos, protocolo y estado de la conexión. Puedes buscar por nombre, dirección, puerto o proceso, filtrar los programas activos o en segundo plano y abrir un programa para ver todas sus conexiones. Los programas sin ventana abierta y los que se ejecutan desde una carpeta temporal llevan una marca, porque ahí suele aparecer la actividad inesperada. La marca es una pista, no un veredicto.

- **Medido, no estimado.** Las cantidades por programa vienen de los eventos de red del propio Windows (ETW) y cuentan los datos TCP y UDP sin las cabeceras de los paquetes. Los totales de arriba vienen del adaptador de red e incluyen las cabeceras, por eso son algo mayores.
- Si Windows no permite esa medida, por ejemplo porque otra herramienta ocupa todas sus sesiones de seguimiento o en Windows de 32 bits, se siguen mostrando las conexiones y los totales, y la aplicación indica que las cantidades por programa no están disponibles.
- Las cantidades empiezan de cero al abrir la pestaña y la medida se detiene al salir de ella.
- Esta página solo muestra. Nunca cierra un programa, bloquea una conexión ni cambia una regla del firewall.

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
4. Cierra la aplicación por completo y vuelve a abrirla. La conexión puede tardar uno o dos minutos mientras el dispositivo olvida las direcciones antiguas que guardó; si sigue sin conectar, apaga y enciende la Wi-Fi del dispositivo.

Notas: el PC debe seguir encendido y con la protección activa. Solo las conexiones a las aplicaciones de tu lista pasan por el PC; todo lo demás se conecta directamente. Es posible que el chat de voz no funcione en otros dispositivos. Windows debe considerar la red como **Privada** (la regla del firewall se limita a redes privadas y a la subred local); la aplicación te avisa si es **Pública**. Para cambiarla: **Configuración → Red e Internet → Ethernet → Tipo de perfil de red → Red privada** (en Wi-Fi: **Wi-Fi → tu red → Tipo de perfil de red**). Dar al PC una dirección fija (reserva DHCP en el router) mantiene la configuración tras los reinicios.

### Informe de conexión

**Ajustes → Mantenimiento → Informe de conexión** pausa la protección durante un minuto aproximadamente y comprueba:

- cada proveedor DoH, los puertos alternativos, el DNS normal y el DNS del sistema (y si este devuelve una página de bloqueo);
- una conexión TLS directa a Discord comparada con un nombre de control en el mismo servidor, lo que distingue un bloqueo SNI de un descarte silencioso o un bloqueo por IP;
- la distancia al servidor (TTL), el TTL automático del señuelo y el método ligero para otros sitios;
- qué proveedor DNS encuentra los servidores multimedia más cercanos;
- todos los métodos, uno por uno.

Termina con un resumen en lenguaje claro. El informe no contiene datos personales (ni IP local, ni nombre del equipo, ni nombre de usuario), así que puedes compartirlo sin problema al pedir ayuda.

## Métodos

| Método | Qué hace | Equivalente aproximado en GoodbyeDPI / zapret |
|---|---|---|
| **Eclipse adaptativo** | Señuelo con TTL según la distancia (TTL 5 si no se conoce), división en el byte 2 y en el centro del SNI, orden inverso | `-5 --set-ttl 5` más división SNI |
| **TTL 5 clásico** | Señuelo con TTL 5, división en el byte 2, orden inverso | `--set-ttl 5 -e 2 --reverse-frag` |
| **TTL automático** | Señuelo solo a una distancia segura, división inversa en el byte 2 | `-5` |
| **Mezcla profunda** | Señuelo con suma de verificación incorrecta y número de secuencia pasado, división inversa | `-9` |
| **TTL 3 corto** | Solo señuelo con TTL 3, sin división | `--set-ttl 3` |
| **División ligera** | Sin señuelo, una sola división en el centro del SNI | división `-e` |
| **Orden inverso** | Sin señuelo, varias divisiones en orden inverso | `--reverse-frag` |
| **Saludo espejo** | El señuelo es una copia de la petición real con un nombre aleatorio; TTL según la distancia, varias divisiones en orden inverso | zapret `fake` + `--dpi-desync-fake-tls-mod` |
| **División envuelta** | Cada fragmento de la petición real viaja entre dos fragmentos señuelo | zapret `fakedsplit` |
| **Máscara de nombre** | Solo se oculta el nombre del sitio: viaja en dos mitades entre señuelos con un nombre falso y el resto de la petición va entero | zapret `hostfakesplit` |
| **Envoltura inversa** | Los fragmentos de la petición real viajan entre señuelos copiados de ella y la segunda mitad va primero | zapret `fakeddisorder` |
| **Señuelo firmado** | Señuelo con firma TCP MD5; el servidor no la espera y lo ignora, sin depender de la distancia | zapret `--dpi-desync-fooling=md5sig` |
| **Señuelo silencioso** | Señuelo sin el indicador ACK; el servidor lo ignora, sin depender de la distancia | zapret `--dpi-desync-fooling=datanoack` |
| **Secuencia solapada** | Sin señuelo aparte; antes del primer fragmento van datos señuelo que el servidor recorta | zapret `--dpi-desync-split-seqovl` |
| **Personalizado** | Todo a mano: tipo de señuelo, TTL (1–20), repeticiones (1–5), puntos de división (como `2,sni`), orden inverso, saludo copiado, envoltura, máscara de nombre, secuencia solapada | — |

Los puntos de división personalizados aceptan una posición en bytes (`1`–`1400`), `host` (inicio del nombre del servidor), `sni` (su centro) y `end` (su final).

## Recomendaciones por proveedor

Al elegir tu proveedor, los métodos se prueban en el orden siguiente y el primero se marca como **RECOMENDADO**.

| Proveedor | Orden recomendado |
|---|---|
| No lo sé / Otro | Eclipse adaptativo → TTL 5 clásico → Saludo espejo → TTL automático |
| Türk Telekom | TTL 5 clásico → Eclipse adaptativo → Saludo espejo → TTL automático |
| Turkcell Superonline | TTL automático → Saludo espejo → Mezcla profunda → Señuelo firmado |
| Vodafone Net | TTL 5 clásico → Eclipse adaptativo → Saludo espejo → Señuelo firmado |
| TurkNet | Eclipse adaptativo → División ligera → Saludo espejo → Orden inverso |
| Kablonet / Türksat | Eclipse adaptativo → TTL 5 clásico → Saludo espejo → TTL automático |
| Millenicom, D-Smart y otros revendedores | TTL 5 clásico → Eclipse adaptativo → Saludo espejo → TTL automático |
| Línea móvil o módem | Eclipse adaptativo → Saludo espejo → Mezcla profunda → Señuelo firmado |

> Durante el desarrollo, una medición en una línea doméstica de Turquía mostró que el equipo DPI reiniciaba la conexión entre 10 y 15 ms después de ver `discord.com` en el SNI. Los señuelos con un TTL entre 3 y 8 y los firmados con MD5 lo superaban: Eclipse adaptativo, TTL 5 clásico, TTL automático, TTL 3 corto, Saludo espejo, División envuelta y Señuelo firmado conectaron en 36 de 36 intentos. La división, el orden inverso o la secuencia solapada por sí solos, los señuelos con suma de verificación incorrecta y los señuelos sin ACK no lo superaron en esa línea; se incluyen porque otros proveedores usan equipos distintos. Estos órdenes son puntos de partida basados en esa medición y en la experiencia de la comunidad. Los proveedores cambian a menudo su configuración DPI y los resultados pueden variar por región incluso con el mismo proveedor. Para una respuesta definitiva, pulsa **Buscar automáticamente el mejor método**. La prueba elige el método mejor clasificado que funciona en tu línea y muestra los resultados en milisegundos en la pestaña **Métodos**.
>
> **Máscara de nombre** y **Envoltura inversa** llegaron en la versión 1.4.0. Superaron seis tipos de filtro en una red simulada, pero aún no se han medido en una línea real; por eso van detrás de los métodos ya probados en todos los órdenes.

## Instalación

**Requisitos:** Windows 10 u 11 (64 o 32 bits) y una cuenta de administrador. Los equipos ARM64 no son compatibles porque WinDivert no tiene controlador para ARM64.

### Con Setup (recomendado)

1. Descarga `EclipseConnection-Setup-1.5.0.exe` desde la página de [Releases](../../releases) y ejecútalo.
2. Acepta el aviso de administrador y pulsa **Instalar**.
3. Pulsa **Abrir** y después el botón de encendido. La primera vez se recomienda pulsar **Buscar automáticamente el mejor método**.

Setup no está firmado con un certificado de pago, así que Windows puede mostrar "Windows protegió su PC". Compara el SHA-256 del archivo con el de la página de la versión y elige **Más información → Ejecutar de todas formas**.

### Actualizar

Descarga el Setup de la versión nueva y ejecútalo. Reconoce por sí mismo la versión instalada, la detiene, elimina sus archivos e instala los nuevos. Se conservan tus ajustes, programas, perfiles por red, el modo de servicio y la opción de inicio, y el servicio y el panel vuelven a arrancar. También funciona con las versiones instaladas con `Kur.bat` (1.3.1 y anteriores).

Si algo sale mal por el camino, por ejemplo porque un archivo está bloqueado, se restaura la versión anterior y se vuelve a iniciar.

Ejecutar el Setup de la versión que ya tienes repara sus archivos. Un Setup más antiguo pregunta antes de sustituir una versión más nueva.

### ¿Qué hace Setup?

1. Pide permiso de administrador y comprueba la arquitectura del procesador (se admiten x64 y x86).
2. Si falta .NET Framework 4.7.2 o posterior, descarga .NET Framework 4.8 de Microsoft, verifica la firma de Microsoft y lo instala en silencio. Es el único caso en que Setup usa Internet.
3. Extrae la aplicación y WinDivert 2.2.2 y compara el SHA-256 de cada archivo con el valor fijado al crear Setup. Si no coinciden, se detiene sin tocar nada.
4. Instala la aplicación en `C:\Program Files\Eclipse Connection`, crea los accesos directos y la añade a **Aplicaciones instaladas** junto con su desinstalador.

Setup y el desinstalador usan el idioma elegido en la aplicación, o el de Windows en la primera instalación (inglés, turco o español). Lo que se hizo queda anotado en `setup.log`, en la carpeta de ajustes.

Para una instalación desatendida, ejecuta Setup con `/quiet`. El código de salida es `0` si todo fue bien, `2` si hay que reiniciar Windows para terminar la actualización de .NET Framework y `1` si hubo un error.

### Desde el código fuente

Descarga el repositorio con **Code → Download ZIP** o `git clone`, ejecuta `build.bat` y después `build\EclipseConnection-Setup.exe`. El compilador viene con .NET Framework, así que no hace falta Visual Studio ni otras herramientas.

## Uso

| Pestaña | Contenido |
|---|---|
| **Conexión** | Botón de encendido, elección de proveedor, método activo y prueba automática |
| **Métodos** | Todos los métodos, resultados de las pruebas, etiquetas **MEJOR** y **RECOMENDADO**, análisis a fondo, editor del método personalizado |
| **Programas** | Programas tunelizados. Cada uno se activa o desactiva con un clic; se pueden añadir nuevos |
| **Velocidad** | Prueba de velocidad, comparación con y sin protección, últimos resultados |
| **Red** | Estado de la conexión con puntuación, historial con gráficos y eventos, programas que usan la red |
| **Ajustes** | Idioma, inicio, servicio, autorreparación, protección contra cortes falsos, perfiles por red, DNS, servidores multimedia cercanos, QUIC, protección de voz, método ligero, compartir con la red doméstica, supervisión de red, actualizaciones, informe de conexión, registros |

Cerrar el panel no cierra la aplicación; sigue funcionando en la bandeja. Para salir, haz clic derecho en el icono de la bandeja y elige **Salir**. Con el panel abierto, `Ctrl+1`…`Ctrl+6` cambian de pestaña.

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

La petición solo incluye la versión de la aplicación en su User-Agent. Las actualizaciones nunca se descargan ni se instalan automáticamente: para actualizar, descarga el nuevo Setup y ejecútalo.

### Idioma

El idioma se toma de Windows: si Windows está en turco o en español se usa ese idioma; con cualquier otro idioma se usa el inglés. En **Ajustes → General → Idioma** puedes elegirlo a mano.

### Modo de servicio

Con **Ajustes → Ejecutar como servicio de Windows** activado, la protección pasa a un servicio de Windows llamado `EclipseConnection`. El servicio arranca con el equipo, se reinicia solo si falla y sigue funcionando con el panel cerrado. El panel controla entonces el servicio: el botón de encendido lo inicia o lo detiene y los cambios de ajustes se aplican al momento. La autorreparación, los perfiles por red y la función de compartir con la red doméstica también funcionan dentro del servicio.

### Línea de comandos

| Parámetro | Descripción |
|---|---|
| `--autostart` | Se usa al iniciar sesión. No muestra el panel si **Iniciar en silencio en la bandeja** está activado |
| `--uninstall` | Abre el desinstalador. Con `--quiet`, desinstala en silencio |
| `--service` | Lo usa el servicio de Windows. No lo ejecutes a mano |

## Desinstalación

Quita **Eclipse Connection** desde **Configuración → Aplicaciones → Aplicaciones instaladas** o ejecuta `Uninstaller.exe` en `C:\Program Files\Eclipse Connection`.

El desinstalador elimina el servicio, la tarea de inicio, la regla del firewall, los accesos directos, los archivos del programa y la entrada del controlador WinDivert. También se borran tus ajustes, salvo que actives **Conservar mi configuración**, que conserva también el historial de conexión. Los archivos que hayas puesto tú en la carpeta del programa no se tocan.

`Uninstaller.exe --quiet` lo elimina todo, incluidos los ajustes, sin preguntar.

## Compilar desde el código

```powershell
.\build.bat
.\build.bat -Package
```

- La salida va a `build\`: la aplicación, `Uninstaller.exe` y `EclipseConnection-Setup.exe`, que contiene los otros dos. WinDivert 2.2.2 se descarga de su versión oficial en GitHub, se compara con los valores SHA-256 fijados en `scripts/windivert.ps1` y se coloca en `build\x64` y `build\x86`.
- El número de versión solo está escrito en `src/Version.cs`.
- Para ejecutarla directamente desde `build\`, copia `WinDivert.dll` y `WinDivert64.sys` (en Windows de 32 bits, `WinDivert32.sys` de la carpeta `x86`) junto al exe. Por seguridad, **Servicio de Windows** e **Iniciar con Windows** solo se pueden activar en una aplicación instalada en `Program Files`, porque inician la aplicación con permisos de administrador.
- `-Package` crea `dist\EclipseConnection-Setup-1.5.0.exe` y muestra su SHA-256.
- La compilación usa el compilador de .NET Framework incluido en Windows (`csc.exe`, C# 5).
- `.github/workflows/build.yml` compila en cada envío. Al enviar una etiqueta que empiece por `v` (como `v1.5.0`), Setup se sube automáticamente a GitHub Releases.

### Estructura del proyecto

```
assets/            Icono y logotipo
scripts/           Scripts de compilación
setup/             Setup y desinstalador: ventanas, sustitución de archivos con vuelta atrás, textos
src/Engine.cs      Motor de paquetes: división, señuelos, DNS, QUIC, protección contra RST falsos
src/Flows.cs       Saludos en curso, reintentos y vigilancia de estado
src/Sites.cs       Recuerda qué trato necesita cada sitio
src/Driver.cs      Repara una entrada bloqueada del controlador WinDivert, lee la directiva de controladores de Windows
src/Host.cs        Ejecuta el motor con autorreparación, perfiles por red y uso compartido
src/Strategy.cs    Métodos y recomendaciones por proveedor
src/Prober.cs      Prueba automática y análisis a fondo
src/SpeedTest.cs   Prueba de velocidad de Internet
src/Latency.cs     Medida de latencia y latencia de Discord en vivo
src/Monitor.cs     Supervisión de red: servidores, rondas, ajustes
src/Tracker.cs     Detecta cortes, latencia alta, pérdidas y problemas de DNS
src/Quality.cs     Estadísticas y puntuación de la conexión
src/Insight.cs     Convierte medidas y eventos en frases
src/History.cs     Archivos del historial, resúmenes y patrones repetidos
src/Traffic.cs     Programas que usan la red y sus conexiones
src/TrafficTrace.cs Tráfico medido por programa a partir de los eventos de red de Windows
src/Report.cs      Informe de conexión
src/Network.cs     Identificación de redes y perfiles por red
src/Lan.cs         Compartir con la red doméstica: servidor DNS y proxy SNI
src/Updater.cs     Búsqueda de actualizaciones
src/Lang.cs        Textos en inglés, turco y español
src/Doh.cs         Cliente DNS sobre HTTPS
src/Dns.cs         Mensajes DNS y caché
src/Near.cs        Encuentra el proveedor DNS con los servidores multimedia más cercanos
src/Quic.cs        Lee el nombre del servidor en los paquetes iniciales QUIC
src/Owners.cs      Averigua a qué programa pertenece una conexión
src/Tls.cs         Análisis de TLS ClientHello y HTTP, peticiones señuelo
src/Packet.cs      Cabeceras IPv4/IPv6, TCP y UDP
src/Divert.cs      Definiciones de WinDivert
src/Native.cs      Definiciones de la API de Windows
src/Paths.cs       Carpetas del programa y de los ajustes, y su protección
src/Version.cs     Número de versión común de la aplicación, Setup y el desinstalador
src/ServiceHost.cs Servicio de Windows
src/SystemTools.cs Tarea de inicio, instalación del servicio, regla del firewall
src/Ui/            Panel, icono de la bandeja y diálogos
build.bat          Compilación
```

## Preguntas frecuentes

**Mi antivirus o SmartScreen muestra una advertencia.**
SmartScreen avisa de todo programa sin un certificado de firma de pago; consulta [Instalación](#instalación). WinDivert es un controlador que puede capturar y modificar paquetes de red, por lo que algunos antivirus lo marcan como "RiskTool" o "HackTool", y Microsoft Defender ha llegado a marcar el archivo oficial de WinDivert como `Malgent` ([incidencia 411 de WinDivert](https://github.com/basil00/WinDivert/issues/411)). Los archivos de WinDivert instalados son idénticos a la versión oficial y se verifican con SHA-256. También puedes compilar la aplicación tú mismo desde el código.

**¿Funciona junto con GoodbyeDPI, zapret o herramientas similares?**
No las ejecutes a la vez. Ambas herramientas intentan modificar los mismos paquetes y las conexiones se rompen. Eclipse Connection no se activa mientras `goodbyedpi.exe`, `winws.exe` o `winws2.exe` (zapret) estén en ejecución y muestra un aviso. En modo servicio, la protección se activa sola en menos de un minuto después de cerrar la otra herramienta. Si instalaste GoodbyeDPI como servicio, quita primero ese servicio con su propio script de desinstalación. Un controlador WinDivert 2.x que haya dejado otra herramienta no da problemas. Si sigue cargado un controlador 1.x antiguo, la aplicación lo detiene y lo vuelve a intentar; si no lo consigue, el panel muestra el error `654` y basta con reiniciar el equipo.

**¿Afecta al ping o a la velocidad de descarga?**
No. El tráfico no pasa por ningún otro servidor. Solo se procesa el primer paquete de cada conexión. Para comprobarlo, usa **Velocidad → Comparar con y sin**.

**Discord se abre pero el chat de voz no conecta.**
Actualiza primero a la versión 1.4.0 o posterior: las versiones nuevas de Discord ejecutan la voz y el vídeo en un programa aparte (`discord_media.exe`) que las versiones anteriores de esta aplicación no cubrían. Si sigue sin conectar, activa **Ajustes → Protección de voz**.

**Un juego con antitrampas a nivel de kernel no arranca o se cierra.**
Hay un [único aviso de un usuario](https://github.com/cagritaskn/GoodbyeDPI-Turkey/issues/178) sobre un conflicto entre Riot Vanguard y WinDivert en otra herramienta. Aquí no se ha reproducido. Si te ocurre algo parecido, desactiva la protección antes de abrir el juego.

**Mi teléfono no se conecta mediante la función de compartir con la red doméstica.**
Comprueba que la aplicación muestra la dirección del PC en verde, que Windows considera la red como **Privada**, que el DNS del teléfono es exactamente esa dirección y que el DNS privado y la VPN están desactivados en el teléfono. Algunos routers aíslan entre sí a los clientes Wi-Fi ("aislamiento AP" o "red de invitados") o separan en redes distintas los dispositivos Wi-Fi y los de cable; ahí no puede funcionar.

**Mi PC no tiene Wi-Fi (un sobremesa con cable). ¿Puede compartir?**
Sí. El PC nunca emite Wi-Fi; eso lo hace el módem. Conecta el PC al módem o router con un cable Ethernet, conecta el teléfono a la Wi-Fi del módem y sigue los pasos anteriores. La única configuración que no funciona es la de un PC que marca la conexión a Internet él mismo (conexión PPPoE en el PC con el módem en modo puente): entonces no hay red doméstica entre el PC y los demás dispositivos, y la aplicación muestra "No hay red doméstica".

**Ningún método funciona.**
Prueba primero **Métodos → Análisis a fondo**. Si no basta, cambia el proveedor de **DNS seguro**, repite la prueba y después genera un **informe de conexión**: su resumen indica si el bloqueo es a nivel de DNS, SNI o IP. Un bloqueo por IP no se puede resolver modificando paquetes localmente; hace falta una VPN.

**Una web se abre sin estilos, imágenes o vídeos, o va lenta.**
Por defecto solo se ven afectados los programas de la lista. Si añadiste un navegador o activaste **Aplicar también en navegadores**, actualiza a la versión 1.3.0 o posterior: las anteriores aplicaban el método completo a todos los sitios que abría ese navegador y bloqueaban QUIC en todos ellos, y algunos servidores no lo aceptan. Después comprueba que **Ajustes → Red → Método ligero en otros sitios** esté activado. Si usas **Cifrar todas las consultas DNS**, deja activado también **Servidores multimedia cercanos**. Si un sitio concreto sigue dando problemas, recárgalo una o dos veces: la aplicación cambia sola el trato de ese sitio.

**Aparece un error de que no se pudo cargar el controlador.**
El código de error del panel indica el motivo: `577` no se pudo verificar la firma del controlador, `1058` la entrada del controlador en Windows quedó desactivada, `1275` un software de seguridad o la nueva directiva de controladores de Windows bloqueó el controlador, `1753` el servicio Motor de filtrado de base (BFE) de Windows no está en ejecución. WinDivert está firmado y funciona con el Arranque seguro (Secure Boot) activado.

Con `1058`, la versión 1.3.1 y posteriores eliminan la entrada desactivada y lo vuelven a intentar solas. Si el error continúa, cierra GoodbyeDPI, zapret y herramientas similares y elige **Reiniciar** (no **Apagar**: con el Inicio rápido, Windows puede conservar el estado anterior). Si vuelve a aparecer, ejecuta `sc.exe delete WinDivert` en un terminal abierto como administrador y reinicia otra vez. Solo se elimina la entrada; la aplicación la crea de nuevo.

Con `1275`, comprueba primero si tu antivirus bloqueó o puso en cuarentena `WinDivert64.sys`. Si no es así, la causa puede ser la [directiva de controladores de Windows](https://support.microsoft.com/windows/the-windows-driver-policy-ecd2a78c-750c-415d-93f2-e37302ce0443) que Microsoft está llevando poco a poco a Windows 11: solo acepta controladores firmados mediante el programa de la propia Microsoft, y WinDivert 2.2.2 está firmado a la manera antigua. Donde la directiva se aplica, ninguna herramienta basada en WinDivert puede arrancar ([incidencia 414 de WinDivert](https://github.com/basil00/WinDivert/issues/414)). Windows no permite una excepción para un solo controlador y todavía no hay una versión de WinDivert con la firma nueva, así que la aplicación no puede resolverlo por sí misma. El informe de conexión muestra si en tu PC la directiva está desactivada, solo observando o aplicada.

**¿Dónde están los ajustes y los registros?**
En `%ProgramData%\Eclipse Connection`: `config.ini`, `panel.log`, `service.log`, `setup.log` y la carpeta `history` con el historial de conexión. Solo los administradores pueden escribir en esta carpeta.

## Seguridad y privacidad

- Sin telemetría, anuncios ni servidores remotos. Las únicas conexiones que la aplicación hace por su cuenta son consultas DNS al proveedor DoH que elijas (o, si no responde, a los puertos alternativos de Quad9 y Yandex), conexiones de prueba a Discord mientras mide el método ligero (tras el arranque y cada seis horas aproximadamente) y durante la prueba automática, el análisis a fondo, la autorreparación y el informe de conexión, —solo con **Servidores multimedia cercanos** y además **Cifrar todas las consultas DNS** o **Compartir en red doméstica** activados, y durante el informe de conexión— una comparación de los cuatro proveedores DoH con diez servidores multimedia conocidos cada seis horas aproximadamente, el ping a `gateway.discord.gg` mientras la pestaña **Conexión** está abierta, —con **Medir la conexión** activado— los pequeños pings a tu router, `1.1.1.1`, `8.8.8.8`, `gateway.discord.gg` o el servidor que elijas y tu dirección propia, junto con una consulta DNS de `www.msftconnecttest.com` por minuto, —solo cuando la inicias— la prueba de velocidad con `speed.cloudflare.com` y —solo si lo permites— una única petición a `api.github.com` para buscar actualizaciones. Durante la prueba de velocidad Cloudflare ve tu dirección IP como cualquier web que visites; los resultados se guardan solo en tu PC.
- Cuando se usa **Servidores multimedia cercanos**, los nombres fuera de tu lista pueden preguntarse a otro de los cuatro proveedores DoH en lugar del que elegiste. Desactiva la opción para usar solo tu elección.
- La función de compartir con la red doméstica está desactivada por defecto. Cuando está activa, solo escucha en direcciones privadas, solo responde a dispositivos de la misma subred local, solo reenvía los dominios de tu lista y la regla del firewall de Windows se limita a la aplicación, a la subred local y a las redes privadas.
- La aplicación se instala en `Program Files` y sus ajustes se guardan en una carpeta en la que solo pueden escribir los administradores, así que un usuario sin privilegios no puede manipular archivos que se ejecutan como administrador.
- Setup compara cada archivo que instala con un valor SHA-256 fijo, lo escribe directamente en `Program Files` y nunca ejecuta nada desde una carpeta temporal. Si tiene que descargar .NET Framework, verifica antes la firma de Microsoft.
- De los paquetes salientes, el motor solo captura los indicados arriba. El tráfico entrante se lee de una copia, solo para medir la distancia (TTL) y el estado de las conexiones. La única excepción es la protección contra cortes falsos: se comprueban los paquetes RST que llegan de los puertos 443 y 80, los falsificados se retienen hasta 1,5 segundos o se descartan, y los demás se entregan sin cambios. Los paquetes entrantes con datos nunca se retienen ni se modifican. El filtro usa `!impostor` para que el motor nunca vuelva a capturar sus propios paquetes.
- El historial de conexión se queda en tu PC y nunca se envía a ninguna parte. El tráfico por programa solo se lee con su pestaña abierta y no se guarda.
- El informe de conexión no contiene la IP local, el nombre del equipo ni el nombre de usuario. Los registros y los nombres de red guardados se quedan en tu PC.

## Licencia

Eclipse Connection se distribuye bajo la [Licencia MIT](LICENSE).

[WinDivert](https://github.com/basil00/WinDivert), incluido en Setup, es © basil00 y tiene licencia LGPL-3.0 (o GPL-2.0). Se distribuye sin modificar; su licencia está en `WinDivert-LICENSE.txt`, en la carpeta de instalación.

## Agradecimientos

Gracias a [GoodbyeDPI](https://github.com/ValdikSS/GoodbyeDPI), [GoodbyeDPI-Turkey](https://github.com/cagritaskn/GoodbyeDPI-Turkey) y [zapret](https://github.com/bol-van/zapret) por abrir camino en las técnicas de evasión DPI, y a [WinDivert](https://github.com/basil00/WinDivert). Eclipse Connection no contiene código de estos proyectos.

## Aviso legal

Este software solo modifica el tráfico de red en tu propio equipo y nunca lo desvía a otro servidor. Es tu responsabilidad asegurarte de que su uso cumple las leyes de tu país y las condiciones de servicio de tu proveedor. El software se ofrece "tal cual", sin ninguna garantía.
