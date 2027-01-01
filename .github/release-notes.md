## Eclipse Connection 1.5.0

**English** · [Türkçe](#türkçe) · [Español](#español)

### Overview

Version 1.5.0 adds a **Network** tab. It measures your connection all the time, explains the result in plain sentences, keeps a history on your PC and shows which programs are using the network. Nothing about the DPI bypass has changed.

### New features

**Network monitoring (Network → Status)**

- Measures latency, jitter and packet loss to your modem, Cloudflare DNS, Google DNS, one external server and, if you want, an address of your own (IP or domain). Also times the DNS server Windows uses.
- Gives a score from 0 to 100 and shows how many points each measured value cost.
- Says what is wrong and where: inside your home, beyond your modem, in DNS or only at one server.
- Learns what is normal for each network, so warnings compare with your own line. Points out times of day at which the connection repeatedly gets worse.

**Connection history (Network → History)**

- One day, 7 days, 30 days or dates of your choice, with charts for score, latency, jitter, packet loss, DNS time and interruptions.
- Comparison with the previous period, a table of days and a timeline of events such as connection lost, restored, high latency, packet loss and DNS failure.
- Kept for 90 days by default (7, 30, 90 or 180). You can clear it at any time.

**Program traffic (Network → Traffic)**

- Lists the programs using the network with their process ID, file location, remote address and port, protocol, state and amounts.
- Search, filters, connection details, and marks for programs without a window or running from a temporary folder.
- Shows only. It never closes a program, blocks a connection or changes a firewall rule.

### Improvements

- The connection report now includes a summary of the last 24 hours.
- New section in **Settings** for turning monitoring on or off and choosing servers, interval and how long the history is kept.
- `Ctrl+1`…`Ctrl+6` now cover the new tab.

### Technical details

- No new dependencies. Everything uses the .NET Framework and Windows APIs.
- Per-program amounts are measured with Windows network events (ETW), not estimated. Totals come from the network adapter.
- History is stored as one text file per day, about 100 KB each, in `%ProgramData%\Eclipse Connection\history`. Damaged lines are skipped.
- Settings files from older versions work unchanged.

### Bug fixes

None. This version adds features and does not fix a known bug.

### Notes

- **New background traffic:** while the app is in the tray, it sends small pings every 10 seconds (to your modem, `1.1.1.1`, `8.8.8.8` and `gateway.discord.gg`) and one DNS query per minute. Turn it off with **Settings → Network monitoring → Measure the connection**. Results never leave your PC.
- Measurements are made by the tray app. The Windows service alone does not measure.
- Amounts per program need administrator rights, which the app already has, and 64-bit Windows. If Windows refuses, the app says so and shows the connections without amounts.
- Measured on 64-bit Windows 11 with automatic tests and real servers. Updating from 1.4.0 and the per-program amounts were also checked on one PC with the installed app. 32-bit Windows and Windows 10 have not been tried with this version. If something looks wrong, please open an issue.

**Install or update:** run `EclipseConnection-Setup-1.5.0.exe`. Your settings are kept. Windows may show "Windows protected your PC" because the file has no paid signature: choose **More info → Run anyway**.

---

### Türkçe

**Genel bakış**

1.5.0 sürümü bir **Ağ** sekmesi ekliyor. Bağlantını sürekli ölçüyor, sonucu sade cümlelerle açıklıyor, geçmişi bilgisayarında saklıyor ve hangi programların ağı kullandığını gösteriyor. DPI atlatma tarafında hiçbir şey değişmedi.

**Yeni özellikler**

*Ağ izleme (Ağ → Durum)*

- Modemine, Cloudflare DNS'e, Google DNS'e, bir dış sunucuya ve istersen kendi seçtiğin bir adrese (IP veya alan adı) olan gecikmeyi, dalgalanmayı ve paket kaybını ölçer. Windows'un kullandığı DNS sunucusunun süresini de ölçer.
- 0 ile 100 arasında bir puan verir ve her ölçülen değerin kaç puan düşürdüğünü gösterir.
- Sorunun ne olduğunu ve nerede olduğunu söyler: evin içinde, modemin ötesinde, DNS'te ya da yalnızca tek bir sunucuda.
- Her ağ için neyin normal olduğunu öğrenir, uyarılar kendi hattınla karşılaştırılır. Bağlantının günün hangi saatlerinde tekrar tekrar kötüleştiğini belirtir.

*Bağlantı geçmişi (Ağ → Geçmiş)*

- Bir gün, 7 gün, 30 gün ya da seçtiğin tarihler; puan, gecikme, dalgalanma, paket kaybı, DNS süresi ve kesinti grafikleri.
- Önceki dönemle karşılaştırma, gün tablosu ve bağlantının kesilmesi, geri gelmesi, yüksek gecikme, paket kaybı, DNS hatası gibi olayların akışı.
- Varsayılan olarak 90 gün saklanır (7, 30, 90 veya 180). İstediğin an silebilirsin.

*Program trafiği (Ağ → Trafik)*

- Ağı kullanan programları işlem numarası, dosya konumu, uzak adres ve port, protokol, durum ve miktarlarıyla listeler.
- Arama, süzgeçler, bağlantı ayrıntıları; penceresiz ya da geçici klasörden çalışan programlar için işaret.
- Yalnızca gösterir. Program kapatmaz, bağlantı engellemez, güvenlik duvarı kuralı değiştirmez.

**İyileştirmeler**

- Bağlantı raporunda artık son 24 saatin özeti var.
- **Ayarlar**'daki yeni bölümden izleme açılıp kapatılır; sunucular, aralık ve geçmişin saklanma süresi seçilir.
- `Ctrl+1`…`Ctrl+6` yeni sekmeyi de kapsıyor.

**Teknik ayrıntılar**

- Yeni bağımlılık yok. Her şey .NET Framework ve Windows API'leriyle çalışıyor.
- Program başına miktarlar tahmin edilmez, Windows ağ olaylarıyla (ETW) ölçülür. Toplamlar ağ bağdaştırıcısından gelir.
- Geçmiş, `%ProgramData%\Eclipse Connection\history` klasöründe her gün için yaklaşık 100 KB'lık bir metin dosyasıdır. Bozuk satırlar atlanır.
- Eski sürümlerin ayar dosyaları olduğu gibi çalışır.

**Hata düzeltmeleri**

Yok. Bu sürüm yeni özellik ekliyor, bilinen bir hatayı düzeltmiyor.

**Notlar**

- **Arka planda yeni trafik:** uygulama tepsideyken 10 saniyede bir küçük pingler (modemine, `1.1.1.1`, `8.8.8.8` ve `gateway.discord.gg` adreslerine) ve dakikada bir DNS sorgusu gönderir. **Ayarlar → Ağ izleme → Bağlantıyı ölç** ile kapatabilirsin. Sonuçlar bilgisayarından çıkmaz.
- Ölçümü tepsideki uygulama yapar. Windows servisi tek başına ölçüm yapmaz.
- Program başına miktarlar için yönetici izni (uygulamada zaten var) ve 64 bit Windows gerekir. Windows izin vermezse uygulama bunu söyler ve bağlantıları miktarsız gösterir.
- 64 bit Windows 11'de otomatik testlerle ve gerçek sunucularla denendi. 1.4.0'dan güncelleme ve program başına miktarlar, kurulu uygulamayla bir bilgisayarda da doğrulandı. 32 bit Windows ve Windows 10 bu sürümle denenmedi. Bir gariplik görürsen lütfen bildir.

**Kurulum veya güncelleme:** `EclipseConnection-Setup-1.5.0.exe` dosyasını çalıştır. Ayarların korunur. Dosyanın ücretli imzası olmadığı için Windows "Windows kişisel bilgisayarınızı korudu" diyebilir: **Ek bilgi → Yine de çalıştır**'ı seç.

---

### Español

**Resumen**

La versión 1.5.0 añade una pestaña **Red**. Mide tu conexión de forma continua, explica el resultado con frases sencillas, guarda un historial en tu PC y muestra qué programas usan la red. La evasión DPI no ha cambiado.

**Funciones nuevas**

*Supervisión de red (Red → Estado)*

- Mide la latencia, la variación y la pérdida de paquetes hacia tu router, Cloudflare DNS, Google DNS, un servidor externo y, si quieres, una dirección propia (IP o dominio). También mide el tiempo del servidor DNS que usa Windows.
- Da una puntuación de 0 a 100 y muestra cuántos puntos ha costado cada valor medido.
- Dice qué falla y dónde: dentro de casa, más allá del router, en el DNS o en un solo servidor.
- Aprende qué es normal en cada red, así los avisos se comparan con tu propia línea. Señala las horas del día en que la conexión empeora una y otra vez.

*Historial de conexión (Red → Historial)*

- Un día, 7 días, 30 días o las fechas que elijas, con gráficos de puntuación, latencia, variación, pérdida de paquetes, tiempo del DNS e interrupciones.
- Comparación con el periodo anterior, tabla por días y cronología de eventos como conexión perdida, restablecida, latencia alta, pérdida de paquetes y fallo de DNS.
- Se guarda 90 días por defecto (7, 30, 90 o 180). Puedes borrarlo cuando quieras.

*Tráfico por programa (Red → Tráfico)*

- Muestra los programas que usan la red con su número de proceso, ubicación del archivo, dirección y puerto remotos, protocolo, estado y cantidades.
- Búsqueda, filtros, detalles de las conexiones y marcas para programas sin ventana o que se ejecutan desde una carpeta temporal.
- Solo muestra. Nunca cierra un programa, bloquea una conexión ni cambia una regla del firewall.

**Mejoras**

- El informe de conexión incluye ahora un resumen de las últimas 24 horas.
- Nueva sección en **Ajustes** para activar o desactivar la supervisión y elegir servidores, intervalo y tiempo que se guarda el historial.
- `Ctrl+1`…`Ctrl+6` cubren también la pestaña nueva.

**Detalles técnicos**

- Sin dependencias nuevas. Todo usa .NET Framework y las API de Windows.
- Las cantidades por programa se miden con los eventos de red de Windows (ETW), no se estiman. Los totales vienen del adaptador de red.
- El historial es un archivo de texto por día, de unos 100 KB, en `%ProgramData%\Eclipse Connection\history`. Las líneas dañadas se omiten.
- Los archivos de ajustes de versiones anteriores funcionan sin cambios.

**Errores corregidos**

Ninguno. Esta versión añade funciones y no corrige ningún error conocido.

**Notas**

- **Tráfico nuevo en segundo plano:** mientras la aplicación está en la bandeja, envía pequeños pings cada 10 segundos (a tu router, `1.1.1.1`, `8.8.8.8` y `gateway.discord.gg`) y una consulta DNS por minuto. Se desactiva en **Ajustes → Supervisión de red → Medir la conexión**. Los resultados no salen de tu PC.
- Mide la aplicación de la bandeja. El servicio de Windows por sí solo no mide.
- Las cantidades por programa necesitan permisos de administrador, que la aplicación ya tiene, y Windows de 64 bits. Si Windows lo rechaza, la aplicación lo indica y muestra las conexiones sin cantidades.
- Probado en Windows 11 de 64 bits con pruebas automáticas y servidores reales. La actualización desde 1.4.0 y las cantidades por programa se comprobaron además en un PC con la aplicación instalada. Windows de 32 bits y Windows 10 no se han probado con esta versión. Si ves algo raro, abre una incidencia.

**Instalar o actualizar:** ejecuta `EclipseConnection-Setup-1.5.0.exe`. Se conservan tus ajustes. Windows puede mostrar "Windows protegió su PC" porque el archivo no tiene firma de pago: elige **Más información → Ejecutar de todas formas**.
