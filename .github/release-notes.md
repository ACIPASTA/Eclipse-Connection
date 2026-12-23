## Eclipse Connection 1.2.1

**English** · [Türkçe](#türkçe) · [Español](#español)

### Fixed in 1.2.1

- **Speed test:** no longer fails with "HTTP 429". It asks Cloudflare for smaller pieces, uses about half the data and has a strict upper limit. If Cloudflare still limits your connection, the app stops at once and tells you when to try again.

### New in 1.2

- **5 new bypass methods:** Mirror Hello, Wrapped Split, Signed Decoy, Silent Decoy and Sequence Overlap, for a total of 12 built-in methods.
- **Deep scan:** tries more than 60 combinations on your line, compares the ones that work and saves the best as your custom method.
- **Speed test:** download, upload, ping and jitter inside the app, with the last 10 results and a one-click comparison of protection on and off.
- **Live Discord latency:** ping, jitter and loss with a small graph on the Connection tab.
- **Better filtering:** unencrypted HTTP requests of target programs are covered too, and disconnect (RST) packets forged by the network are recognized and ignored.
- **More reliable test:** a method is marked as working only after it connects to all Discord servers twice in a row. Running tests can be stopped.
- **Custom method:** MD5 signature, missing ACK, mirrored hello, wrapping, sequence overlap and the `end` split point.
- The "new version available" notice that kept showing up in 1.1.1 is fixed.

**Upgrade:** extract the zip and run `Kur.bat`. Your settings, programs and service mode are kept.

---

### Türkçe

**1.2.1'de düzeltilen**

- **Hız testi:** artık "HTTP 429" hatası vermiyor. Cloudflare'den daha küçük parçalar istiyor, yaklaşık yarısı kadar veri harcıyor ve kesin bir üst sınırı var. Cloudflare yine de sınırlarsa uygulama hemen durup ne zaman yeniden deneyebileceğini söylüyor.

**1.2 ile gelenler**

- **5 yeni engel aşma yöntemi:** Ayna Kimlik, Sarmalı Bölme, İmzalı Yem, Sessiz Yem ve Örtüşen Sıra. Toplam 12 hazır yöntem oldu.
- **Derin tarama:** hattında 60'tan fazla ayar birleşimini dener, çalışanları karşılaştırır ve en iyisini özel yöntem olarak kaydeder.
- **Hız testi:** programın içinden indirme, yükleme, ping ve dalgalanma ölçümü; son 10 sonuç ve koruma açık/kapalı karşılaştırması.
- **Canlı Discord gecikmesi:** Bağlantı sekmesinde küçük bir grafikle ping, dalgalanma ve kayıp.
- **Daha iyi filtreleme:** hedef programların şifresiz HTTP istekleri de kapsanır; ağın araya soktuğu sahte bağlantı kesme (RST) paketleri tanınır ve yok sayılır.
- **Daha güvenilir test:** bir yöntem ancak tüm Discord sunucularına art arda iki kez bağlanırsa çalışıyor sayılır. Süren testler durdurulabilir.
- **Özel yöntem:** MD5 imzası, ACK'siz paket, kopya istek, sarma, sıra örtüşmesi ve `end` bölme noktası.
- 1.1.1'de sürekli çıkan "yeni sürüm var" uyarısı düzeltildi.

**Güncelleme:** zip'i çıkar ve `Kur.bat` dosyasını çalıştır. Ayarların, programların ve servis modun korunur.

---

### Español

**Corregido en 1.2.1**

- **Prueba de velocidad:** ya no falla con "HTTP 429". Pide a Cloudflare fragmentos más pequeños, usa cerca de la mitad de datos y tiene un límite máximo estricto. Si Cloudflare aun así limita tu conexión, la aplicación se detiene al instante y te dice cuándo volver a intentarlo.

**Novedades de 1.2**

- **5 métodos nuevos:** Saludo espejo, División envuelta, Señuelo firmado, Señuelo silencioso y Secuencia solapada; en total, 12 métodos integrados.
- **Análisis a fondo:** prueba más de 60 combinaciones en tu línea, compara las que funcionan y guarda la mejor como método personalizado.
- **Prueba de velocidad:** descarga, subida, ping y variación dentro de la aplicación, con los últimos 10 resultados y comparación con y sin protección en un clic.
- **Latencia de Discord en vivo:** ping, variación y pérdida con un pequeño gráfico en la pestaña Conexión.
- **Mejor filtrado:** también se cubren las peticiones HTTP sin cifrar de los programas de destino, y se reconocen e ignoran los paquetes de desconexión (RST) falsificados por la red.
- **Prueba más fiable:** un método solo se marca como válido si conecta dos veces seguidas con todos los servidores de Discord. Las pruebas en curso se pueden detener.
- **Método personalizado:** firma MD5, sin ACK, saludo copiado, envoltura, secuencia solapada y el punto de división `end`.
- Corregido el aviso de "nueva versión" que aparecía siempre en 1.1.1.

**Actualizar:** extrae el zip y ejecuta `Kur.bat`. Se conservan tus ajustes, programas y el modo de servicio.
