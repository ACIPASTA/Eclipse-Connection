## Eclipse Connection 1.3.0

**English** · [Türkçe](#türkçe) · [Español](#español)

This version is about web pages that opened without their styles, images or videos when a browser was on the program list or **Apply in browsers too** was on.

### Fixed in 1.3.0

- **Missing styles, images and videos:** the full bypass method was applied to every site a listed browser opened, and some servers don't accept it. Sites outside your list now get a gentle method measured on your own line.
- **QUIC:** it is no longer blocked for every site of a listed browser, only for target domains and Discord. The refusal is immediate, so programs switch to TCP without waiting.
- **Sites that still have trouble:** only that site is handled differently, and the app remembers it.
- **Secure DNS:** if a provider doesn't answer, another takes over in about half a second instead of several seconds. Long answers are no longer lost, short outages are bridged with the last known answer, and the names of devices at home stay with your router.
- **Self-healing:** no longer pauses protection while it checks, and is no longer triggered by sites outside your list.
- **Home network sharing:** many devices asking at the same time are all answered.
- **Fake reset guard:** if the real server doesn't answer, the program is told after 1.5 seconds instead of being left waiting.

### New in 1.3.0

- **Gentle method for other sites** (Settings → Network), on by default.
- **Nearby media servers** (Settings → Network), on by default: with all DNS queries encrypted or shared with your home, names outside your list are asked from the provider that finds the closest image and video servers.
- The connection report shows both.

### How it was tested

With automatic tests and a simulated network of 380 sites built from measurements of a home line in Turkey: 1.2.1 opened 368 of 380 sites with Eclipse Adaptive and 322 with Classic TTL 5; 1.3.0 opened all 380 with both once it had measured the line, which takes a few seconds. It was then used on that same line: Discord connected and pages in a listed browser loaded completely. Other providers have not been tried yet. If a site gives you trouble, please open an issue with a connection report.

**Upgrade:** extract the zip and run `Kur.bat`. Your settings, programs and service mode are kept.

---

### Türkçe

Bu sürüm, program listesinde bir tarayıcı varken ya da **Tarayıcılarda da uygula** açıkken tasarımı, fotoğrafları veya videoları yüklenmeden açılan siteler için hazırlandı.

**1.3.0'da düzeltilenler**

- **Yüklenmeyen tasarım, fotoğraf ve videolar:** tam engel aşma yöntemi, listedeki tarayıcının açtığı her siteye uygulanıyordu ve bazı sunucular bunu kabul etmiyor. Listende olmayan siteler artık kendi hattında ölçülen hafif bir yöntemle açılıyor.
- **QUIC:** artık listedeki tarayıcının tüm sitelerinde değil, yalnızca hedef alan adlarında ve Discord'da engelleniyor. Ret anında bildirildiği için programlar beklemeden TCP'ye geçiyor.
- **Hâlâ sorun çıkaran siteler:** yalnızca o siteye farklı davranılıyor ve bu hatırlanıyor.
- **Güvenli DNS:** bir sağlayıcı yanıt vermezse diğeri birkaç saniye yerine yaklaşık yarım saniyede devralıyor. Uzun yanıtlar kaybolmuyor, kısa kesintilerde bilinen son yanıt kullanılıyor, evdeki cihazların adları modeminde kalıyor.
- **Kendi kendini onarma:** denetlerken korumayı duraklatmıyor ve listende olmayan siteler yüzünden devreye girmiyor.
- **Ev ağı paylaşımı:** aynı anda soran çok sayıda cihazın hepsi yanıt alıyor.
- **Sahte kesinti koruması:** gerçek sunucu yanıt vermezse program bekletilmiyor, 1,5 saniye sonra haberdar ediliyor.

**1.3.0 ile gelenler**

- **Diğer sitelerde hafif yöntem** (Ayarlar → Ağ), varsayılan olarak açık.
- **Yakın medya sunucuları** (Ayarlar → Ağ), varsayılan olarak açık: tüm DNS sorguları şifrelenirken ya da ev ağıyla paylaşılırken, listende olmayan adlar en yakın fotoğraf ve video sunucularını bulan sağlayıcıya soruluyor.
- Bağlantı raporu ikisini de gösteriyor.

**Nasıl denendi?**

Otomatik testlerle ve Türkiye'deki bir ev hattının ölçümlerinden kurulan 380 sitelik sanal bir ağda: 1.2.1, Eclipse Uyarlamalı ile 380 sitenin 368'ini, Klasik TTL 5 ile 322'sini açtı; 1.3.0 ise birkaç saniyelik hat ölçümünden sonra ikisiyle de 380'inin tamamını açtı. Ardından aynı hatta kullanıldı: Discord bağlandı, listedeki tarayıcıda sayfalar eksiksiz açıldı. Diğer sağlayıcılarda henüz denenmedi. Bir site sorun çıkarırsa lütfen bağlantı raporuyla birlikte bildir.

**Güncelleme:** zip'i çıkar ve `Kur.bat` dosyasını çalıştır. Ayarların, programların ve servis modun korunur.

---

### Español

Esta versión se centra en las páginas que se abrían sin estilos, imágenes o vídeos cuando había un navegador en la lista de programas o **Aplicar también en navegadores** estaba activado.

**Corregido en 1.3.0**

- **Estilos, imágenes y vídeos que no cargaban:** el método completo se aplicaba a todos los sitios que abría un navegador de la lista, y algunos servidores no lo aceptan. Los sitios fuera de tu lista reciben ahora un método ligero medido en tu propia línea.
- **QUIC:** ya no se bloquea en todos los sitios de un navegador de la lista, solo en los dominios de destino y en Discord. El rechazo es inmediato, así que los programas pasan a TCP sin esperar.
- **Sitios que siguen dando problemas:** solo cambia el trato de ese sitio, y la aplicación lo recuerda.
- **DNS seguro:** si un proveedor no responde, otro lo releva en cerca de medio segundo en lugar de varios segundos. Las respuestas largas ya no se pierden, los cortes breves se cubren con la última respuesta conocida y los nombres de los dispositivos de casa se quedan en tu router.
- **Autorreparación:** ya no pausa la protección mientras comprueba ni se activa por sitios fuera de tu lista.
- **Compartir con la red doméstica:** muchos dispositivos que preguntan a la vez reciben todos su respuesta.
- **Protección contra cortes falsos:** si el servidor real no responde, se avisa al programa a los 1,5 segundos en lugar de dejarlo esperando.

**Novedades de 1.3.0**

- **Método ligero en otros sitios** (Ajustes → Red), activado por defecto.
- **Servidores multimedia cercanos** (Ajustes → Red), activado por defecto: cuando se cifran todas las consultas DNS o se comparten con tu casa, los nombres fuera de tu lista se preguntan al proveedor que encuentra los servidores de imágenes y vídeos más cercanos.
- El informe de conexión muestra ambos.

**Cómo se probó**

Con pruebas automáticas y una red simulada de 380 sitios creada con mediciones de una línea doméstica de Turquía: 1.2.1 abrió 368 de 380 sitios con Eclipse adaptativo y 322 con TTL 5 clásico; 1.3.0 abrió los 380 con ambos tras medir la línea, lo que tarda unos segundos. Después se usó en esa misma línea: Discord conectó y las páginas se cargaron completas en un navegador de la lista. Aún no se ha probado con otros proveedores. Si un sitio te da problemas, abre una incidencia con un informe de conexión.

**Actualizar:** extrae el zip y ejecuta `Kur.bat`. Se conservan tus ajustes, programas y el modo de servicio.
