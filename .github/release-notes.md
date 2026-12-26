## Eclipse Connection 1.3.1

**English** · [Türkçe](#türkçe) · [Español](#español)

### Fixed in 1.3.1

- **"WinDivert could not be started (error 1058)":** Windows sometimes leaves the driver's entry disabled, for example after another DPI tool was closed or removed. The app now removes the disabled entry and retries by itself. If that isn't enough, it tells you what to do.
- Error messages 654 and 1058 fit on the panel.

The repair was checked with automatic tests, not on a computer that shows the error. If you still see 1058 after a restart, please open an issue with a connection report: it now shows the state of the driver entry.

### About 1.3

Version 1.3 is about web pages that opened without their styles, images or videos when a browser was on the program list or **Apply in browsers too** was on.

### Fixed in 1.3

- **Missing styles, images and videos:** the full bypass method was applied to every site a listed browser opened, and some servers don't accept it. Sites outside your list now get a gentle method measured on your own line.
- **QUIC:** it is no longer blocked for every site of a listed browser, only for target domains and Discord. The refusal is immediate, so programs switch to TCP without waiting.
- **Sites that still have trouble:** only that site is handled differently, and the app remembers it.
- **Secure DNS:** if a provider doesn't answer, another takes over in about half a second instead of several seconds. Long answers are no longer lost, short outages are bridged with the last known answer, and the names of devices at home stay with your router.
- **Self-healing:** no longer pauses protection while it checks, and is no longer triggered by sites outside your list.
- **Home network sharing:** many devices asking at the same time are all answered.
- **Fake reset guard:** if the real server doesn't answer, the program is told after 1.5 seconds instead of being left waiting.

### New in 1.3

- **Gentle method for other sites** (Settings → Network), on by default.
- **Nearby media servers** (Settings → Network), on by default: with all DNS queries encrypted or shared with your home, names outside your list are asked from the provider that finds the closest image and video servers.
- The connection report shows both.

### How 1.3 was tested

With automatic tests and a simulated network of 380 sites built from measurements of a home line in Turkey: 1.2.1 opened 368 of 380 sites with Eclipse Adaptive and 322 with Classic TTL 5; 1.3.0 opened all 380 with both once it had measured the line, which takes a few seconds. It was then used on that same line: Discord connected and pages in a listed browser loaded completely. Other providers have not been tried yet. If a site gives you trouble, please open an issue with a connection report.

**Upgrade:** extract the zip and run `Kur.bat`. Your settings, programs and service mode are kept.

---

### Türkçe

**1.3.1'de düzeltilen**

- **"WinDivert başlatılamadı (hata 1058)":** Windows bazen sürücünün kaydını devre dışı bırakıyor; örneğin başka bir DPI aracı kapatıldıktan ya da kaldırıldıktan sonra. Uygulama artık devre dışı kaydı silip kendisi yeniden deniyor. Bu yetmezse ne yapman gerektiğini söylüyor.
- 654 ve 1058 hata mesajları panele sığıyor.

Onarım otomatik testlerle denendi, hatayı veren bir bilgisayarda denenmedi. Yeniden başlattıktan sonra da 1058 görürsen lütfen bağlantı raporuyla birlikte bildir: rapor artık sürücü kaydının durumunu da gösteriyor.

**1.3 hakkında**

1.3, program listesinde bir tarayıcı varken ya da **Tarayıcılarda da uygula** açıkken tasarımı, fotoğrafları veya videoları yüklenmeden açılan siteler için hazırlandı.

**1.3'te düzeltilenler**

- **Yüklenmeyen tasarım, fotoğraf ve videolar:** tam engel aşma yöntemi, listedeki tarayıcının açtığı her siteye uygulanıyordu ve bazı sunucular bunu kabul etmiyor. Listende olmayan siteler artık kendi hattında ölçülen hafif bir yöntemle açılıyor.
- **QUIC:** artık listedeki tarayıcının tüm sitelerinde değil, yalnızca hedef alan adlarında ve Discord'da engelleniyor. Ret anında bildirildiği için programlar beklemeden TCP'ye geçiyor.
- **Hâlâ sorun çıkaran siteler:** yalnızca o siteye farklı davranılıyor ve bu hatırlanıyor.
- **Güvenli DNS:** bir sağlayıcı yanıt vermezse diğeri birkaç saniye yerine yaklaşık yarım saniyede devralıyor. Uzun yanıtlar kaybolmuyor, kısa kesintilerde bilinen son yanıt kullanılıyor, evdeki cihazların adları modeminde kalıyor.
- **Kendi kendini onarma:** denetlerken korumayı duraklatmıyor ve listende olmayan siteler yüzünden devreye girmiyor.
- **Ev ağı paylaşımı:** aynı anda soran çok sayıda cihazın hepsi yanıt alıyor.
- **Sahte kesinti koruması:** gerçek sunucu yanıt vermezse program bekletilmiyor, 1,5 saniye sonra haberdar ediliyor.

**1.3 ile gelenler**

- **Diğer sitelerde hafif yöntem** (Ayarlar → Ağ), varsayılan olarak açık.
- **Yakın medya sunucuları** (Ayarlar → Ağ), varsayılan olarak açık: tüm DNS sorguları şifrelenirken ya da ev ağıyla paylaşılırken, listende olmayan adlar en yakın fotoğraf ve video sunucularını bulan sağlayıcıya soruluyor.
- Bağlantı raporu ikisini de gösteriyor.

**1.3 nasıl denendi?**

Otomatik testlerle ve Türkiye'deki bir ev hattının ölçümlerinden kurulan 380 sitelik sanal bir ağda: 1.2.1, Eclipse Uyarlamalı ile 380 sitenin 368'ini, Klasik TTL 5 ile 322'sini açtı; 1.3.0 ise birkaç saniyelik hat ölçümünden sonra ikisiyle de 380'inin tamamını açtı. Ardından aynı hatta kullanıldı: Discord bağlandı, listedeki tarayıcıda sayfalar eksiksiz açıldı. Diğer sağlayıcılarda henüz denenmedi. Bir site sorun çıkarırsa lütfen bağlantı raporuyla birlikte bildir.

**Güncelleme:** zip'i çıkar ve `Kur.bat` dosyasını çalıştır. Ayarların, programların ve servis modun korunur.

---

### Español

**Corregido en 1.3.1**

- **"No se pudo iniciar WinDivert (error 1058)":** a veces Windows deja desactivada la entrada del controlador, por ejemplo después de cerrar o quitar otra herramienta DPI. Ahora la aplicación elimina la entrada desactivada y lo vuelve a intentar sola. Si no basta, te dice qué hacer.
- Los mensajes de error 654 y 1058 caben en el panel.

La reparación se comprobó con pruebas automáticas, no en un equipo que muestre el error. Si sigues viendo 1058 después de reiniciar, abre una incidencia con un informe de conexión: ahora muestra el estado de la entrada del controlador.

**Sobre 1.3**

La versión 1.3 se centra en las páginas que se abrían sin estilos, imágenes o vídeos cuando había un navegador en la lista de programas o **Aplicar también en navegadores** estaba activado.

**Corregido en 1.3**

- **Estilos, imágenes y vídeos que no cargaban:** el método completo se aplicaba a todos los sitios que abría un navegador de la lista, y algunos servidores no lo aceptan. Los sitios fuera de tu lista reciben ahora un método ligero medido en tu propia línea.
- **QUIC:** ya no se bloquea en todos los sitios de un navegador de la lista, solo en los dominios de destino y en Discord. El rechazo es inmediato, así que los programas pasan a TCP sin esperar.
- **Sitios que siguen dando problemas:** solo cambia el trato de ese sitio, y la aplicación lo recuerda.
- **DNS seguro:** si un proveedor no responde, otro lo releva en cerca de medio segundo en lugar de varios segundos. Las respuestas largas ya no se pierden, los cortes breves se cubren con la última respuesta conocida y los nombres de los dispositivos de casa se quedan en tu router.
- **Autorreparación:** ya no pausa la protección mientras comprueba ni se activa por sitios fuera de tu lista.
- **Compartir con la red doméstica:** muchos dispositivos que preguntan a la vez reciben todos su respuesta.
- **Protección contra cortes falsos:** si el servidor real no responde, se avisa al programa a los 1,5 segundos en lugar de dejarlo esperando.

**Novedades de 1.3**

- **Método ligero en otros sitios** (Ajustes → Red), activado por defecto.
- **Servidores multimedia cercanos** (Ajustes → Red), activado por defecto: cuando se cifran todas las consultas DNS o se comparten con tu casa, los nombres fuera de tu lista se preguntan al proveedor que encuentra los servidores de imágenes y vídeos más cercanos.
- El informe de conexión muestra ambos.

**Cómo se probó 1.3**

Con pruebas automáticas y una red simulada de 380 sitios creada con mediciones de una línea doméstica de Turquía: 1.2.1 abrió 368 de 380 sitios con Eclipse adaptativo y 322 con TTL 5 clásico; 1.3.0 abrió los 380 con ambos tras medir la línea, lo que tarda unos segundos. Después se usó en esa misma línea: Discord conectó y las páginas se cargaron completas en un navegador de la lista. Aún no se ha probado con otros proveedores. Si un sitio te da problemas, abre una incidencia con un informe de conexión.

**Actualizar:** extrae el zip y ejecuta `Kur.bat`. Se conservan tus ajustes, programas y el modo de servicio.
