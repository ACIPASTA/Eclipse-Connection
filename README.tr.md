<p align="center">
  <img src="assets/logo.png" width="104" alt="Eclipse Connection simgesi">
</p>

<h1 align="center">Eclipse Connection</h1>

<p align="center">
  Discord'u ve seçtiğin programları DPI engeline takılmadan çalıştıran, yalnızca hedef programlara dokunan hafif bir Windows uygulaması.
</p>

<p align="center">
  <a href="README.md">English</a> · <b>Türkçe</b> · <a href="README.es.md">Español</a>
</p>

<p align="center">
  <a href="LICENSE">MIT Lisansı</a> ·
  Windows 10 / 11 (x64, x86) ·
  .NET Framework 4.8 · WinDivert 2.2.2
</p>

---

## Neden Eclipse Connection?

- **Ping artmaz.** VPN ya da uzak sunucu yoktur. Trafiğin kendi bağlantından, her zamanki yoldan gider. Uygulama yalnızca bağlantı kurulurken giden ilk TLS paketini DPI cihazının okuyamayacağı biçime sokar.
- **Yalnızca hedefe dokunur.** Çekirdek filtresi sadece TLS el sıkışmalarını, DNS sorgularını ve QUIC başlangıç paketlerini görür. Bunlar da yalnızca listedeki programlara aitse işlenir. Oyunlar, tarayıcılar ve indirmeler etkilenmez.
- **Kaynak tüketmez.** İş parçacıkları paket gelene kadar uyur. Panel kapatıldığında bellek serbest bırakılır, geriye yalnızca tepsi simgesi kalır.
- **Sağlayıcına göre ayarlanır.** Türk Telekom, Superonline, Vodafone, TurkNet, Kablonet ve diğerleri için öneri sırası vardır. Tek tıklık otomatik test, bağlantında gerçekten çalışan yöntemi bulur ve seçer.
- **Kendi kendini onarır.** Bağlantılar başarısız olmaya başlarsa çalışan yöntemi kendisi bulur ve kullandığın her ağ için en iyisini hatırlar.
- **Diğer sitelere nazik davranır.** Listeye bir tarayıcı eklersen tam yöntem yalnızca gereken sitelere uygulanır. Diğer siteler, kendi hattında ölçülen hafif bir yöntemle açılır; tasarımları, fotoğrafları ve videoları yüklenmeye devam eder.
- **Bağlantının halini gösterir.** Gecikme, dalgalanma, paket kaybı, DNS ve kesintiler ölçülür, sade cümlelerle açıklanır ve bilgisayarında geçmiş olarak saklanır. Hangi programların ağı kullandığını da görebilirsin.
- **Evinle paylaşır.** Ev ağındaki telefon, tablet ve diğer cihazlar Discord'a bilgisayarın üzerinden erişebilir; bilgisayar Ethernet kablosuyla bağlı, Wi-Fi'ı olmayan bir masaüstü olsa bile.
- **Tek dosyayla kurulur.** Setup programını indirip çalıştırman yeterli, WinDivert sürücüsü içindedir. Yeni sürümün Setup'ı eski sürümü kendisi kaldırır, ayarlarını korur ve yenisini kurar.
- **Tamamen açık kaynaktır.** Kod MIT lisanslıdır, harici kütüphane kullanılmaz.

## Özellikler

| Özellik | Açıklama |
|---|---|
| Sade panel | Tek güç düğmesi, sağlayıcı seçimi, etkin yöntem kartı ve otomatik test aynı ekranda |
| 14 hazır yöntem + özel yöntem | Sahte paket türü, TTL, tekrar sayısı, bölme noktaları, sıra, kopya istek, sarma, ad maskeleme ve sıra örtüşmesi elle ayarlanabilir |
| Otomatik test | Discord sunucularına gerçek TLS bağlantısı kurarak her yöntemi ölçer, en iyisini **EN İYİ** etiketiyle öne çıkarır ve seçer |
| Derin tarama | Hazır yöntemler yetmezse 78 ayar birleşimini hattında dener, çalışanları karşılaştırır ve en iyisini özel yöntem olarak kaydeder |
| Sahte kesinti koruması | Ağın araya soktuğu sahte bağlantı kesme (RST) paketlerini tanır, gerçek sunucu yanıt verene kadar bekletir |
| Hız testi | İndirme, yükleme, ping ve dalgalanma ölçümü. Son 10 sonuç saklanır, koruma açık ve kapalıyken fark tek tıkla karşılaştırılır |
| Canlı Discord gecikmesi | Bağlantı sekmesinde Discord'a olan ping, dalgalanma ve kayıp küçük bir grafikle gösterilir |
| Ağ izleme | Gecikme, dalgalanma, paket kaybı, DNS ve kesintileri ölçer, nedenleriyle birlikte bir puan verir; sorunun evde mi, sağlayıcıda mı, DNS'te mi, yoksa tek bir sunucuda mı olduğunu sade bir dille söyler |
| Bağlantı geçmişi | Günlük, haftalık, aylık ya da seçtiğin tarihler için grafikler, önceki dönemle karşılaştırma, gün tablosu ve olay akışı |
| Program trafiği | Ağı kullanan programları bağlantılarıyla ve Windows izin verdiğinde ölçülen miktarlarla listeler. Yalnızca gösterir, hiçbir şeyi engellemez ya da kapatmaz |
| Kendi kendini onaran koruma | Hedef bağlantıların başarılı olup olmadığını izler. Art arda başarısız olursa arka planda yeniden test eder ve çalışan yönteme geçer |
| Diğer sitelerde hafif yöntem | Listedeki bir tarayıcının açtığı, listende olmayan sitelere hattında çalışan en hafif yöntem uygulanır. Bir site sorun çıkarırsa yalnızca o siteye farklı davranılır |
| Ağa göre profil | Her Wi-Fi veya ağ için en iyi yöntemi hatırlar, ağlar arasında geçince kendiliğinden değiştirir |
| Ev ağı paylaşımı | Aynı ağdaki telefon, tablet ve konsollar bu bilgisayarı DNS sunucusu olarak kullanıp hedef uygulamalara erişir |
| Bağlantı raporu | DNS'i, engelin türünü (DNS, SNI veya IP), sunucu mesafesini ve tüm yöntemleri tanılar, sonucu sade bir dille açıklar |
| Diller | İngilizce, Türkçe ve İspanyolca. Windows diline göre kendiliğinden seçilir, ayarlardan değiştirilebilir |
| Güncelleme denetimi | Varsayılan olarak elle. İsteğe bağlı günlük denetim yeni sürüm çıktığında haber verir |
| Program listesi | Discord (Stable, PTB, Canary, güncelleyicisi ve ses motoruyla birlikte) hazır gelir. Roblox tek tıkla eklenir. İstediğin `.exe` dosyasını alan adlarıyla birlikte ekleyebilirsin |
| Güvenli DNS (DoH) | Hedef alan adları Cloudflare, Google, AdGuard veya OpenDNS üzerinden şifreli çözülür, operatör DNS'inin yanlış yanıtları devre dışı kalır. Bir sağlayıcı yanıt vermezse yaklaşık yarım saniyede diğeri devralır |
| Yakın medya sunucuları | Tüm DNS sorguları şifrelenirken ya da ev ağıyla paylaşılırken, listende olmayan adlar en yakın fotoğraf ve video sunucularını bulan sağlayıcıya sorulur |
| QUIC engelleme | Hedef alan adlarında ve Discord'da QUIC anında reddedilir, programlar beklemeden kararlı TCP bağlantısına geçer. Listedeki tarayıcının açtığı diğer siteler QUIC kullanmaya devam eder |
| Ses bağlantısı koruması | Discord sesli sohbetinin IP keşif paketinden önce sahte UDP paketleri gönderir |
| Windows ile başlat | Görev Zamanlayıcı kullanılır, oturum açılınca UAC sorusu olmadan tepside başlar |
| Windows servisi | Tek tıkla servis olarak kurulur. Koruma oturum açılmadan önce başlar, panel kapalıyken de çalışır |
| Günlük kayıtları | Son olaylar panelden görüntülenir ve tek tıkla kopyalanır |

## Nasıl çalışır?

Türkiye'deki Discord engeli iki noktada uygulanır:

1. **DNS:** Operatörün DNS sunucusu Discord adresleri için yanlış yanıt döner.
2. **SNI denetimi (DPI):** HTTPS bağlantısının ilk paketindeki şifrelenmemiş sunucu adı (SNI) okunur ve bağlantı kesilir.

Eclipse Connection, [WinDivert](https://reqrypt.org/windivert.html) sürücüsüyle yalnızca şu paketleri yakalar:

- **TLS ClientHello:** Hedef programın ilk paketinden önce sahte bir el sıkışma (SNI: `www.google.com`) gönderilir. Sahte paket DPI cihazına ulaşır ama sunucuya ulaşmaz: düşük TTL, bozuk sağlama toplamı, geçersiz sıra numarası, MD5 imzası ya da eksik ACK bayrağı sayesinde yolda düşer veya sunucu tarafından yok sayılır. Bazı yöntemlerde sahte paket, gerçek isteğin adı değiştirilmiş bir kopyasıdır; böylece DPI cihazı onu boyutundan ya da içeriğinden ayırt edemez. Gerçek paket ayrıca parçalara bölünür ve gerekirse ters sırada gönderilir. DPI cihazı sahte adı görür, sunucu ise gerçek isteği birleştirir.
- **DNS:** Hedef alan adlarına giden sorgular DNS-over-HTTPS ile çözülür ve yanıt doğrudan programa iletilir. Sonuçlar süresi dolana kadar önbellekte tutulur. Seçtiğin sağlayıcı hızlı yanıt vermezse diğerlerine de sorulur. Hiçbir DoH sunucusuna ulaşılamazsa sorgu, operatörlerin karışmadığı alternatif portlardaki çözücülere sorulur: Quad9 `9.9.9.9:9953`, ardından Yandex `77.88.8.8:1253` (GoodbyeDPI-Turkey'in kullandığı yöntem). Onlar da yanıt vermezse süresi dolalı bir saati geçmemiş son yanıt kullanılır. Evindeki cihazların adları (`.local` ve `.lan` gibi), tüm DNS sorguları şifrelenirken bile hep modeminde kalır.
- **HTTP:** Hedef programların şifresiz (80 numaralı port) isteklerindeki `Host` satırı da aynı yöntemlerle gizlenir.
- **QUIC:** İlk QUIC paketinin içindeki sunucu adı okunur. Hedef alan adlarında ve Discord'da deneme bir ICMP mesajıyla reddedilir, program da anında TCP'ye geçer. Diğer sitelere giden QUIC, o site tam yönteme ihtiyaç duymadıkça olduğu gibi geçer.
- **Sahte RST:** 443 ve 80 numaralı portlardan gelen bağlantı kesme paketleri denetlenir (aşağıya bak).

Bağlantı kurulduktan sonraki tüm veri (mesajlar, görüntü, ses, dosyalar) olduğu gibi akar, uygulama ona dokunmaz. Bu yüzden ping ve hız değişmez.

Sahte paketlerin TTL değeri, **Eclipse Uyarlamalı** ve **Otomatik TTL** yöntemlerinde sunucudan gelen SYN-ACK paketinin TTL değerine bakılarak sunucuya olan uzaklığa göre hesaplanır. Böylece sahte paket DPI cihazını geçer ama sunucuya varmadan düşer.

### Kendi kendini onaran koruma

Koruma açıkken motor, biçimlendirdiği el sıkışmalara gelen yanıtları pasif olarak izler: TLS ServerHello gelirse yöntem çalışıyordur; sıfırlama (RST) ya da altı saniyelik sessizlik başarısızlık sayılır. Hedef alan adlarında art arda üç başarısızlık olursa uygulama önce mevcut yöntemin Discord'a hâlâ ulaşıp ulaşmadığını sessizce denetler. Ulaşıyorsa hiçbir şey kesintiye uğramaz. Ulaşmıyorsa koruma açık kalırken tüm yöntemler arka planda test edilir, en iyi çalışan yönteme geçilir ve bildirim gösterilir. En fazla 10 dakikada bir (başarısız denemeden sonra 30 dakikada bir) yeniden dener. Yalnızca bildirim almak istersen **Ayarlar → Koruma** bölümünden kapatabilirsin. Listende olmayan sitelerdeki sorunlar hiçbir zaman test başlatmaz.

### Diğer sitelerde hafif yöntem

Tam yöntem engelli siteler içindir. Bazı sıradan sunucular bu yöntemin sahte paketlerini ya da çok küçük ilk parçalarını kabul etmez; o zaman sayfa tasarımı, fotoğrafları ya da videoları olmadan açılır. Bu yüzden listedeki bir tarayıcının açtığı, listende olmayan sitelere farklı davranılır:

1. Uygulama, filtrenin hattında ne kadar uzakta olduğunu Discord sunucularıyla ölçer. Bu, koruma açıldıktan sonra birkaç saniye sürer ve yaklaşık altı saatte bir yinelenir.
2. Diğer sitelere, filtreye ancak ulaşan ve sunucudan çok önce düşen tek bir sahte paket gönderilir. Gerçek istek bütün hâlinde ve değiştirilmeden gider.
3. Bir site yine de yanıt vermezse yalnızca o site tam yönteme geçer ya da ona hiç dokunulmaz; bu bilgi altı saat hatırlanır.

**Ayarlar → Ağ → Diğer sitelerde hafif yöntem** kapalıyken, önceki sürümlerde olduğu gibi her siteye seçili yöntem uygulanır.

> Hafif yöntem 1.3.0 ile geldi. Türkiye'deki bir ev hattında alınan ölçümlerle geliştirildi, otomatik testlerle ve 380 sitelik sanal bir ağda denendi, ardından aynı hatta kullanıldı: Discord bağlandı, listedeki tarayıcıda sayfalar eksiksiz açıldı. Diğer sağlayıcılarda henüz denenmedi. Bir site sorun çıkarırsa lütfen bağlantı raporuyla birlikte bildir.

### Yakın medya sunucuları

Büyük siteler fotoğraf ve videolarını dünyanın dört bir yanındaki sunucularda tutar; hangisine bağlanacağını sorduğun DNS sağlayıcısı belirler. **Tüm DNS sorgularını şifrele** ya da **Ev ağı paylaşımı** açıkken uygulama, yaklaşık altı saatte bir on bilinen medya sunucusunun ne kadar hızlı yanıt verdiğini ölçerek dört DoH sağlayıcısını karşılaştırır. Başka bir sağlayıcı belirgin biçimde daha yakın sunucular buluyorsa listende olmayan adlar ona sorulur. Hedef alan adları her zaman senin seçtiğin sağlayıcıyı kullanır. **Ayarlar → Ağ** bölümünden kapatılabilir.

### Derin tarama

**Yöntemler → Derin tarama**, hazır yöntemlerin çalışmadığı ya da daha iyisini aradığın durumlar içindir. Farklı TTL değerleri, sahte paket türleri, bölme noktaları ve sıraları birleştirip 78 ayarı Discord sunucularına karşı tek tek dener. Çalışanların en iyi sekizi üçer tur daha ölçülür; sınırda çalışan ayarlar yerine güvenli payı olanlar tercih edilir. Kazanan **Özel** yönteme kaydedilir ve seçilir. Tarama sırasında koruma duraklatılır, istediğin an **Durdur** ile kesebilirsin. Durdurursan mevcut yöntemin değişmez.

### Sahte kesinti koruması

Bazı DPI cihazları bağlantıyı, sunucudan geliyormuş gibi görünen sahte bir RST paketiyle keser. Bu paketin kat ettiği yol sunucununkinden farklı olduğu için TTL değeri de farklıdır. Uygulama, sunucunun SYN-ACK paketindeki TTL ile RST paketindeki TTL'i karşılaştırır; fark üçten büyükse paketi bekletir. Gerçek sunucu yanıt verirse sahte paket atılır. 1,5 saniye içinde hiçbir şey gelmezse paket programa geri verilir, böylece program boşuna beklemeden yeniden deneyebilir. Yalnızca uygulamanın az önce işlediği hedef bağlantılara uygulanır, diğer tüm RST paketleri anında ve değiştirilmeden iletilir. Bazı DPI cihazları sahte pakete sunucunun TTL değerini kopyalar (geliştirme hattındaki de böyledir); orada bu korumanın etkisi olmaz, işi engel aşma yöntemleri yapar. **Ayarlar → Koruma** bölümünden kapatılabilir.

### Hız testi

**Hız** sekmesi internet hızını programın içinden ölçer: önce ping ve dalgalanma, ardından yaklaşık sekizer saniye indirme ve yükleme. Ölçüm sunucusu Cloudflare'dir (`speed.cloudflare.com`) ve yalnızca **Başlat** düğmesine bastığında bağlanılır. Test hıza göre 10–350 MB veri kullanır, bu yüzden kotalı hatlarda dikkatli ol. Cloudflare bağlantından yapılan testleri geçici olarak sınırlarsa uygulama hemen durur ve ne zaman yeniden deneyebileceğini söyler.

**Açık/kapalı karşılaştır**, hızı önce koruma açıkken, sonra koruma kısa süre duraklatılmışken ölçer ve farkı gösterir. Birkaç yüzdelik farklar hattın olağan dalgalanmasıdır. Son 10 sonuç tarih ve koruma durumuyla bilgisayarında saklanır, **Temizle** ile silinir.

### Canlı Discord gecikmesi

Panel açık ve **Bağlantı** sekmesi görünürken iki saniyede bir `gateway.discord.gg` adresine ping atılır; ortanca gecikme, dalgalanma ve kayıp gösterilir. Panel kapalıyken bu grafik güncellenmez. Sesli sohbet sunucuları bölgeye göre değiştiğinden Discord'un ses ekranındaki ping farklı olabilir.

### Ağ izleme

**Ağ → Durum** bağlantının ne halde olduğunu gösterir. Uygulama çalışırken modemine, Cloudflare DNS'e (`1.1.1.1`), Google DNS'e (`8.8.8.8`), bir dış sunucuya (değiştirmezsen `gateway.discord.gg`) ve yazdıysan kendi seçtiğin bir adrese küçük birer ping gönderir. Dakikada bir de Windows'un kullandığı DNS sunucusuna tek bir sorgu gönderip süresini ölçer. Aralık 5, 10, 30 veya 60 saniye olabilir; varsayılan 10'dur.

Puan son on dakikayı kapsar. 100'den başlar ve yalnızca ölçülen değerler yüzünden düşer:

| Ölçülen değer | Düşen puan |
|---|---|
| Ortalama gecikme | 40 ms'ye kadar yok, 250 ms ve üstünde 25 |
| Dalgalanma | 5 ms'ye kadar yok, 60 ms ve üstünde 20 |
| Paket kaybı | %10 ve üstünde 35 |
| Tutarlılık (olağan değerden uzak ölçümlerin payı) | %5'e kadar yok, %30 ve üstünde 10 |
| Kesintiler | her biri için 5, ayrıca bağlantısız geçen sürenin payı |

Gecikme ve dalgalanma, iki genel DNS sunucusundan hızlı olanından alınır. Hiç yanıt vermeyen bir sunucu, diğeri çalışırken hesaba katılmaz; böylece engellenmiş tek bir sunucu puanı düşürmez. Kesinti ancak art arda üç başarısız turdan sonra sayılır. Uyku ve saat değişikliği kesinti olarak değil, duraklama olarak kaydedilir.

Bir saatlik ölçümden sonra değerler o ağın normaliyle karşılaştırılır. Uygulama; olağandışı yüksek gecikmeyi, paket kaybını, kararsız hattı, yavaş ya da yanıt vermeyen DNS'i, geri kalan her şey yolundayken yavaşlayan tek bir sunucuyu ve bağlantının günün hangi saatinde tekrar tekrar kötüleştiğini haber verir. Sebebin evin içinde mi, dışında mı olduğuna modeminin nasıl yanıt verdiğine bakarak karar verir.

**Ayarlar → Ağ izleme → Bağlantıyı ölç** ile kapatılır. Sunucular, aralık ve geçmişin saklanma süresi **Sunucular ve geçmiş** altındadır.

### Bağlantı geçmişi

**Ağ → Geçmiş** dakikada bir kayıt tutar: ortalama, en düşük ve en yüksek gecikme, dalgalanma, paket kaybı, DNS süresi, kesintiler ve puan. Bir güne, 7 güne, 30 güne ya da seçtiğin tarihlere bakabilirsin; oklar önceki ve sonraki döneme geçer. Grafikler, önceki dönemle karşılaştırma, gün tablosu ve olay akışı (bağlantının kesilmesi ve geri gelmesi, yüksek gecikme, paket kaybı, DNS hatası, kararsızlık) neyin ne zaman olduğunu gösterir.

Kayıtlar bilgisayarındaki küçük metin dosyalarıdır, günde yaklaşık 100 KB yer kaplar ve varsayılan olarak 90 gün saklanır (7, 30, 90 veya 180). Eski günler kendiliğinden silinir, bozuk satırlar atlanır, **Geçmişi sil** hepsini kaldırır. Kendi yazdığın adres ve ağının adı bu dosyalara yazılmaz. Kayıt yalnızca uygulama tepsideyken ya da paneli açıkken tutulur; Windows servisi tek başına ölçüm yapmaz.

### Program trafiği

**Ağ → Trafik** ağı kullanan programları listeler: ad, işlem numarası (PID), dosya konumu, uzak adres ve port, protokol ve bağlantı durumu. Ada, adrese, porta ya da işlem numarasına göre arayabilir, etkin veya arka plandaki programları süzebilir, bir programı açıp tüm bağlantılarını görebilirsin. Açık penceresi olmayan ve geçici klasörden çalışan programlar işaretlenir, çünkü beklenmedik etkinlik genellikle orada görülür. İşaret bir ipucudur, hüküm değil.

- **Tahmin değil, ölçüm.** Program başına miktarlar Windows'un kendi ağ olaylarından (ETW) gelir; TCP ve UDP verisini paket başlıkları olmadan sayar. Üstteki toplamlar ağ bağdaştırıcından gelir ve başlıkları da içerir, bu yüzden biraz daha yüksektir.
- Windows bu ölçüme izin vermezse, örneğin başka bir araç izleme oturumlarını doldurduysa ya da Windows 32 bit ise, bağlantılar ve toplamlar yine gösterilir, uygulama da program miktarlarının alınamadığını söyler.
- Miktarlar sekmeyi açtığında sıfırdan başlar, sekmeden çıkınca ölçüm durur.
- Bu sayfa yalnızca gösterir. Program kapatmaz, bağlantı engellemez, güvenlik duvarı kuralı değiştirmez.

### Ağa göre profil

Her ağ, Windows ağ listesinden (ya da modemin donanım adresinden) tanınır ve kendi yöntemi ve test sonuçlarıyla saklanır. Bir yöntem seçtiğinde ya da testi çalıştırdığında sonuç o anki ağ için kaydedilir. Bir ağa geri döndüğünde o ağın kayıtlı yöntemi kendiliğinden uygulanır. Ayarlardaki **Unut** düğmesi listeyi temizler. En fazla 24 ağ saklanır.

### Ev ağı paylaşımı

**Ayarlar → Ağ → Ev ağı paylaşımı** açıkken ve koruma çalışırken bu bilgisayar, yerel ağın için küçük bir DNS sunucusu ve SNI aktarıcısı olur:

1. Telefon, bilgisayarı DNS sunucusu olarak kullanır.
2. Hedef alan adları (örneğin `discord.com`) için bilgisayar kendi adresini döner; diğer tüm adlar güvenli DNS ile çözülüp olduğu gibi yanıtlanır.
3. Telefon bilgisayarın 443 numaralı portuna bağlanır. Bilgisayar yalnızca sunucu adını okur, gerçek sunucuya bağlanır, bu bağlantıya DPI atlatmayı uygular ve ardından şifreli veriyi içine bakmadan aktarır.

Bilgisayarın Wi-Fi'ı olması gerekmez; bilgisayar kendi Wi-Fi ağını da yayınlamaz. Modem, kablo girişlerini ve Wi-Fi'ını zaten tek bir ev ağında birleştirir. Bu yüzden modeme Ethernet kablosuyla bağlı bir masaüstü, modemin Wi-Fi'ına bağlı bir telefona hizmet verebilir. Her kombinasyon çalışır: bilgisayar kabloyla ya da Wi-Fi ile, cihazlar Wi-Fi ile ya da kabloyla.

Bir cihazı bağlamak için:

1. Cihazı bilgisayarın bağlı olduğu modeme Wi-Fi ya da kabloyla bağla (misafir ağı olmasın).
2. Cihazın DNS'ini uygulamada gösterilen bilgisayar adresi yap (Android: **Wi-Fi → IP ayarları → Statik → DNS 1**; iPhone: **Wi-Fi → (i) → DNS'i Yapılandır → Elle**; başka bir bilgisayar veya konsol: IPv4 / DNS ayarları). Tüm cihazlar için tek seferde ayarlamak istersen modemin DHCP ayarlarında DNS sunucusu olarak bilgisayarın adresini gir.
3. Cihazda Özel DNS'i (Android) ve varsa VPN'i kapat.
4. Uygulamayı tamamen kapatıp yeniden aç. Cihaz önbelleğe aldığı eski adresleri unutana kadar bağlanması bir iki dakika sürebilir; yine bağlanmazsa cihazın Wi-Fi'ını kapatıp aç.

Notlar: bilgisayar açık ve koruma etkin kalmalı. Yalnızca listendeki uygulamaların bağlantıları bilgisayardan geçer; geri kalan her şey doğrudan bağlanır. Sesli sohbet diğer cihazlarda çalışmayabilir. Windows ağı **Özel** olarak görmeli (güvenlik duvarı kuralı özel ağlar ve yerel alt ağ ile sınırlıdır); ağ **Ortak** ise uygulama uyarır. Değiştirmek için: **Ayarlar → Ağ ve İnternet → Ethernet → Ağ profili türü → Özel ağ** (Wi-Fi'da: **Wi-Fi → ağın → Ağ profili türü**). Modemden bilgisayara sabit adres (DHCP rezervasyonu) vermek, yeniden başlatmalardan sonra da kurulumun çalışmasını sağlar.

### Bağlantı raporu

**Ayarlar → Bakım → Bağlantı raporu** korumayı yaklaşık bir dakika duraklatır ve şunları denetler:

- her DoH sağlayıcısı, alternatif portlar, düz DNS ve sistem DNS'in (sistem DNS'i engel sayfası döndürüyor mu);
- Discord'a doğrudan TLS bağlantısı ile aynı sunucuya kontrol adıyla yapılan bağlantının karşılaştırması; bu, SNI engelini sessiz düşürmeden ya da IP engelinden ayırır;
- sunucu mesafesi (TTL), otomatik sahte TTL ve diğer siteler için hafif yöntem;
- en yakın medya sunucularını hangi DNS sağlayıcısının bulduğu;
- tüm yöntemler, tek tek.

Sonunda sade bir özet verir. Rapor kişisel veri içermez (yerel IP, bilgisayar adı veya kullanıcı adı yok), bu yüzden yardım isterken gönül rahatlığıyla paylaşabilirsin.

## Yöntemler

| Yöntem | Ne yapar | GoodbyeDPI / zapret'teki yaklaşık karşılığı |
|---|---|---|
| **Eclipse Uyarlamalı** | Uzaklığa göre hesaplanan TTL'li sahte paket (hesaplanamazsa TTL 5), 2. bayttan ve SNI ortasından bölme, ters sıra | `-5 --set-ttl 5` ve ek SNI bölmesi |
| **Klasik TTL 5** | TTL 5 sahte paket, 2. bayttan bölme, ters sıra | `--set-ttl 5 -e 2 --reverse-frag` |
| **Otomatik TTL** | Yalnızca güvenli uzaklıkta sahte paket, 2. bayttan ters bölme | `-5` |
| **Derin Karıştırma** | Bozuk sağlama toplamlı ve geçmiş sıra numaralı sahte paket, ters bölme | `-9` |
| **Kısa TTL 3** | Yalnızca TTL 3 sahte paket, bölme yok | `--set-ttl 3` |
| **Hafif Bölme** | Sahte paket yok, SNI ortasından tek bölme | `-e` bölmesi |
| **Ters Sıra** | Sahte paket yok, çoklu bölme ve ters sıra | `--reverse-frag` |
| **Ayna Kimlik** | Gerçek isteğin rastgele adlı kopyası sahte paket olur, uzaklığa göre TTL, çoklu bölme ve ters sıra | zapret `fake` + `--dpi-desync-fake-tls-mod` |
| **Sarmalı Bölme** | Gerçek isteğin her parçası iki sahte parçanın arasında gönderilir | zapret `fakedsplit` |
| **Ad Maskesi** | Yalnızca site adı gizlenir: ad, yanlış ad taşıyan sahte paketlerin arasında iki yarım hâlinde gider, isteğin geri kalanı bütün kalır | zapret `hostfakesplit` |
| **Ters Sarma** | Gerçek isteğin parçaları, ondan kopyalanan sahte parçaların arasında gider ve ikinci yarı önce gönderilir | zapret `fakeddisorder` |
| **İmzalı Yem** | TCP MD5 imzası taşıyan sahte paket; sunucu imzayı beklemediği için yok sayar, uzaklıktan bağımsızdır | zapret `--dpi-desync-fooling=md5sig` |
| **Sessiz Yem** | ACK bayrağı olmayan sahte paket; sunucu yok sayar, uzaklıktan bağımsızdır | zapret `--dpi-desync-fooling=datanoack` |
| **Örtüşen Sıra** | Ayrı sahte paket yok; ilk parçanın önüne, sunucunun kırpıp attığı yem veri eklenir | zapret `--dpi-desync-split-seqovl` |
| **Özel** | Tüm ayarlar elle: sahte paket türü, TTL (1–20), tekrar (1–5), bölme noktaları (`2,sni` gibi), ters sıra, kopya istek, sarma, ad maskeleme, sıra örtüşmesi | — |

Özel yöntemde bölme noktası olarak bayt sırası (`1`–`1400`), `host` (sunucu adının başı), `sni` (ortası) ve `end` (sonu) kullanılabilir.

## Sağlayıcıya göre öneriler

Panelde sağlayıcını seçtiğinde yöntemler aşağıdaki sırayla denenir ve ilk sıradaki **ÖNERİLEN** olarak işaretlenir.

| Sağlayıcı | Öneri sırası |
|---|---|
| Bilmiyorum / Diğer | Eclipse Uyarlamalı → Klasik TTL 5 → Ayna Kimlik → Otomatik TTL |
| Türk Telekom | Klasik TTL 5 → Eclipse Uyarlamalı → Ayna Kimlik → Otomatik TTL |
| Turkcell Superonline | Otomatik TTL → Ayna Kimlik → Derin Karıştırma → İmzalı Yem |
| Vodafone Net | Klasik TTL 5 → Eclipse Uyarlamalı → Ayna Kimlik → İmzalı Yem |
| TurkNet | Eclipse Uyarlamalı → Hafif Bölme → Ayna Kimlik → Ters Sıra |
| Kablonet / Türksat | Eclipse Uyarlamalı → Klasik TTL 5 → Ayna Kimlik → Otomatik TTL |
| Millenicom, D-Smart ve diğer altyapılar | Klasik TTL 5 → Eclipse Uyarlamalı → Ayna Kimlik → Otomatik TTL |
| Mobil hat veya modem | Eclipse Uyarlamalı → Ayna Kimlik → Derin Karıştırma → İmzalı Yem |

> Geliştirme sırasında Türkiye'deki bir ev hattında yapılan ölçümde, DPI cihazının SNI'de `discord.com` görünce 10–15 ms içinde bağlantıyı sıfırladığı, TTL değeri 3 ile 8 arasındaki ve MD5 imzalı sahte paketlerin bunu aştığı görüldü: Eclipse Uyarlamalı, Klasik TTL 5, Otomatik TTL, Kısa TTL 3, Ayna Kimlik, Sarmalı Bölme ve İmzalı Yem 36 denemenin 36'sında bağlandı. Tek başına bölme, ters sıra veya sıra örtüşmesi ile bozuk sağlama toplamlı ve ACK'siz sahte paketler o hatta aşamadı; diğer operatörler farklı cihazlar kullandığı için bunlar da listede yer alır. Bu sıralar o ölçüm ve topluluk deneyimlerinden derlenmiş başlangıç noktalarıdır. Operatörler DPI ayarlarını sık değiştirir ve aynı operatörde bile bölgeye göre fark olabilir. Kesin sonuç için panelde **En iyi yöntemi otomatik bul** düğmesine bas. Test, bağlantında çalışan yöntemler arasından listede en önde olanı seçer ve sonuçları **Yöntemler** sekmesinde milisaniye olarak gösterir.
>
> **Ad Maskesi** ve **Ters Sarma** 1.4.0 ile geldi. Sanal bir ağda altı tür filtreyi aştılar ama henüz gerçek bir hatta ölçülmediler; bu yüzden her sırada kendini kanıtlamış yöntemlerden sonra gelirler.

## Kurulum

**Gereksinimler:** Windows 10 veya 11 (64 ya da 32 bit), yönetici hesabı. ARM64 işlemcili cihazlar WinDivert desteklemediği için çalışmaz.

### Setup ile (önerilen)

1. [Releases](../../releases) sayfasından `EclipseConnection-Setup-1.5.0.exe` dosyasını indir ve çalıştır.
2. Yönetici iznini onayla ve **Kur**'a bas.
3. **Aç**'a, ardından güç düğmesine bas. İlk kullanımda **En iyi yöntemi otomatik bul** düğmesine basman önerilir.

Setup ücretli bir sertifikayla imzalı olmadığı için Windows "Windows kişisel bilgisayarınızı korudu" uyarısı gösterebilir. Dosyanın SHA-256 özetini sürüm sayfasındakiyle karşılaştır, ardından **Ek bilgi → Yine de çalıştır**'ı seç.

### Güncelleme

Yeni sürümün Setup dosyasını indirip çalıştır. Kurulu sürümü kendisi tanır, durdurur, dosyalarını kaldırır ve yenisini kurar. Ayarların, programların, ağ profillerin, servis modun ve başlangıç seçeneğin korunur; servis ve panel yeniden başlatılır. `Kur.bat` ile kurulmuş sürümlerde (1.3.1 ve öncesi) de böyle çalışır.

Yolda bir şey ters giderse, örneğin bir dosya kilitliyse, eski sürüm geri konur ve yeniden başlatılır.

Zaten kurulu olan sürümün Setup'ını çalıştırmak dosyalarını onarır. Daha eski bir Setup, yeni sürümün yerine geçmeden önce sorar.

### Setup ne yapar?

1. Yönetici izni ister ve işlemci mimarisini denetler (x64 ve x86 desteklenir).
2. .NET Framework 4.7.2 veya üstü yoksa Microsoft'tan .NET Framework 4.8'i indirir, Microsoft imzasını doğrular ve sessizce kurar. Setup yalnızca bu durumda internete bağlanır.
3. Uygulamayı ve WinDivert 2.2.2'yi açar, her dosyanın SHA-256 özetini Setup hazırlanırken sabitlenen değerle karşılaştırır. Eşleşmezse hiçbir şeye dokunmadan durur.
4. Uygulamayı `C:\Program Files\Eclipse Connection` klasörüne kurar, kısayolları oluşturur ve kaldırıcısıyla birlikte **Yüklü uygulamalar** listesine ekler.

Setup ve kaldırıcı, uygulamada seçili dili kullanır; ilk kurulumda Windows dilini alır (İngilizce, Türkçe veya İspanyolca). Yapılanlar ayar klasöründeki `setup.log` dosyasına yazılır.

Sessiz kurulum için Setup'ı `/quiet` ile çalıştır. Çıkış kodu başarıda `0`, .NET Framework güncellemesinin bitmesi için yeniden başlatma gerekiyorsa `2`, hatada `1` olur.

### Kaynak koddan

Depoyu **Code → Download ZIP** ile indirip çıkar ya da `git clone` ile klonla, `build.bat` dosyasını, ardından `build\EclipseConnection-Setup.exe` dosyasını çalıştır. Derleyici .NET Framework ile birlikte gelir, Visual Studio ya da başka bir araç gerekmez.

## Kullanım

| Sekme | İçerik |
|---|---|
| **Bağlantı** | Güç düğmesi, sağlayıcı seçimi, etkin yöntem ve otomatik test |
| **Yöntemler** | Tüm yöntemler, test sonuçları, **EN İYİ** ve **ÖNERİLEN** etiketleri, derin tarama, özel yöntem düzenleyicisi |
| **Programlar** | Tünellenen programlar. Her biri tek tıkla açılıp kapatılır, yenileri eklenir |
| **Hız** | İnternet hız testi, koruma açık/kapalı karşılaştırması ve son sonuçlar |
| **Ağ** | Puanıyla birlikte bağlantı durumu, grafikli ve olaylı geçmiş, ağı kullanan programlar |
| **Ayarlar** | Dil, başlangıç, servis, kendini onarma, sahte kesinti koruması, ağ profilleri, DNS, yakın medya sunucuları, QUIC, ses koruması, hafif yöntem, ev ağı paylaşımı, ağ izleme, güncellemeler, bağlantı raporu, günlük kayıtları |

Paneli kapatmak uygulamayı kapatmaz, uygulama tepside çalışmaya devam eder. Tamamen çıkmak için tepsi simgesine sağ tıklayıp **Çıkış**'ı seç. Panel açıkken `Ctrl+1`…`Ctrl+6` sekmeler arasında geçiş yapar.

### Başka bir program eklemek

**Programlar → Program ekle…** ile:

- **Görünen ad:** Listede görünecek ad.
- **Program dosyası:** `Spotify.exe` gibi dosya adları ya da `Discord\Update.exe` gibi yol sonları, virgülle birden fazla. **Gözat…** ile seçilebilir.
- **Alan adları (isteğe bağlı):** Güvenli DNS ile çözülecek alan adları. Alt alan adları kendiliğinden kapsanır. Ev ağı paylaşımında yanıtlanan adlar da bunlardır.

Ayarlar'daki **Tarayıcılarda da uygula** açıkken, listedeki alan adlarına hangi programdan bağlanılırsa bağlanılsın (örneğin tarayıcıdan discord.com) koruma uygulanır.

### Güncellemeler

Güncelleme denetimi **varsayılan olarak kapalıdır**: sen izin vermedikçe uygulama GitHub'a kendiliğinden bağlanmaz.

- **Ayarlar → Güncellemeler → Denetle** önce onay ister, ardından `api.github.com` adresine bir kez bağlanır ve daha yeni bir sürüm olup olmadığını söyler.
- **Güncellemeleri otomatik denetle** aynı işi günde en fazla bir kez yapar. Yeni sürüm çıktığında panel ve tepsi bildirimi *"Uygulamanın yeni bir sürümü var. En iyi deneyim için lütfen güncelleyin."* der. Tıklayınca sürüm sayfası tarayıcında açılır.

İstek, User-Agent içinde yalnızca uygulama sürümünü taşır. Güncellemeler hiçbir zaman kendiliğinden indirilmez veya kurulmaz: güncellemek için yeni Setup'ı indirip çalıştır.

### Dil

Dil Windows'tan alınır: Windows Türkçe veya İspanyolca ise o dil kullanılır, diğer tüm dillerde İngilizceye düşer. **Ayarlar → Genel → Dil** ile elle seçebilirsin.

### Servis modu

**Ayarlar → Windows servisi olarak çalıştır** açıldığında koruma `EclipseConnection` adlı Windows servisine taşınır. Servis bilgisayar açılırken başlar, çökerse kendini yeniden başlatır ve panel kapalıyken de çalışır. Panel bu durumda servisi yönetir: güç düğmesi servisi başlatır ya da durdurur, ayar değişiklikleri servise anında uygulanır. Kendini onarma, ağ profilleri ve ev ağı paylaşımı da servisin içinde çalışır.

### Komut satırı

| Parametre | Açıklama |
|---|---|
| `--autostart` | Oturum açılışında kullanılır, **Tepside sessiz başlat** açıksa paneli göstermez |
| `--uninstall` | Kaldırıcıyı açar, `--quiet` ile birlikte sessiz kaldırır |
| `--service` | Windows servisi tarafından kullanılır, elle çalıştırılmaz |

## Kaldırma

**Ayarlar → Uygulamalar → Yüklü uygulamalar** listesinden **Eclipse Connection**'ı kaldır ya da `C:\Program Files\Eclipse Connection` klasöründeki `Uninstaller.exe` dosyasını çalıştır.

Kaldırıcı servisi, başlangıç görevini, güvenlik duvarı kuralını, kısayolları, program dosyalarını ve WinDivert sürücü kaydını siler. **Ayarlarımı sakla** seçeneğini açmazsan ayarların ve bağlantı geçmişin de silinir. Program klasörüne kendin koyduğun dosyalara dokunulmaz.

`Uninstaller.exe --quiet` ayarlar dahil her şeyi sormadan kaldırır.

## Kaynaktan derleme

```powershell
.\build.bat
.\build.bat -Package
```

- Çıktı `build\` klasörüne yazılır: uygulama, `Uninstaller.exe` ve bu ikisini içeren `EclipseConnection-Setup.exe`. WinDivert 2.2.2 resmi GitHub sürümünden indirilir, `scripts/windivert.ps1` içindeki sabit SHA-256 değerleriyle karşılaştırılır ve `build\x64` ile `build\x86` klasörlerine konur.
- Sürüm numarası yalnızca `src/Version.cs` dosyasında yazar.
- `build\` klasöründen doğrudan çalıştırmak için `WinDivert.dll` ve `WinDivert64.sys` (32 bit Windows'ta `x86` klasöründeki `WinDivert32.sys`) dosyalarını exe'nin yanına kopyala. Güvenlik nedeniyle **Windows servisi** ve **Windows ile başlat** yalnızca `Program Files` altına kurulmuş uygulamada açılabilir, çünkü bu özellikler uygulamayı yönetici yetkisiyle başlatır.
- `-Package` parametresi dağıtıma hazır `dist\EclipseConnection-Setup-1.5.0.exe` dosyasını üretir ve SHA-256 özetini yazar.
- Derleme, Windows ile gelen .NET Framework derleyicisini (`csc.exe`, C# 5) kullanır.
- `.github/workflows/build.yml` her gönderimde derler. `v` ile başlayan bir etiket (`v1.5.0` gibi) gönderildiğinde Setup, GitHub Releases'a otomatik yüklenir.

### Proje yapısı

```
assets/            Simge ve logo
scripts/           Derleme betikleri
setup/             Setup ve kaldırıcı: pencereler, geri alınabilen dosya değişimi, metinler
src/Engine.cs      Paket motoru: bölme, sahte paket, DNS, QUIC, sahte RST koruması
src/Flows.cs       Açık el sıkışmalar, yeniden denemeler ve sağlık izleme
src/Sites.cs       Hangi siteye nasıl davranılacağını hatırlar
src/Driver.cs      Takılı kalan WinDivert sürücü kaydını onarır, Windows sürücü politikasını okur
src/Host.cs        Motoru kendini onarma, ağ profilleri ve paylaşımla çalıştırır
src/Strategy.cs    Yöntemler ve sağlayıcı önerileri
src/Prober.cs      Otomatik test ve derin tarama
src/SpeedTest.cs   İnternet hız testi
src/Latency.cs     Gecikme ölçümü ve canlı Discord gecikmesi
src/Monitor.cs     Ağ izleme: sunucular, ölçüm turları, ayarlar
src/Tracker.cs     Kesinti, yüksek gecikme, kayıp ve DNS sorunlarını saptar
src/Quality.cs     İstatistikler ve bağlantı puanı
src/Insight.cs     Ölçümleri ve olayları cümlelere çevirir
src/History.cs     Bağlantı geçmişi dosyaları, özetler ve tekrarlayan düzenler
src/Traffic.cs     Ağı kullanan programlar ve bağlantıları
src/TrafficTrace.cs Windows ağ olaylarından program başına ölçülen trafik
src/Report.cs      Bağlantı raporu
src/Network.cs     Ağ tanıma ve ağa göre profiller
src/Lan.cs         Ev ağı paylaşımı: DNS sunucusu ve SNI aktarıcı
src/Updater.cs     Güncelleme denetimi
src/Lang.cs        İngilizce, Türkçe ve İspanyolca metinler
src/Doh.cs         DNS-over-HTTPS istemcisi
src/Dns.cs         DNS mesajları ve önbellek
src/Near.cs        En yakın medya sunucularını bulan DNS sağlayıcısını seçer
src/Quic.cs        QUIC başlangıç paketlerindeki sunucu adını okur
src/Owners.cs      Bağlantının hangi programa ait olduğunu bulma
src/Tls.cs         TLS ClientHello ve HTTP ayrıştırma, sahte istekler
src/Packet.cs      IPv4/IPv6, TCP ve UDP başlıkları
src/Divert.cs      WinDivert tanımları
src/Native.cs      Windows API tanımları
src/Paths.cs       Program ve ayar klasörleri, bunların korunması
src/Version.cs     Uygulama, Setup ve kaldırıcının ortak sürüm numarası
src/ServiceHost.cs Windows servisi
src/SystemTools.cs Başlangıç görevi, servis kurulumu, güvenlik duvarı kuralı
src/Ui/            Panel, tepsi simgesi ve iletişim kutuları
build.bat          Derleme
```

## Sık sorulan sorular

**Antivirüs veya SmartScreen uyarı veriyor.**
SmartScreen, ücretli imza sertifikası olmayan her programda uyarır; [Kurulum](#kurulum) bölümüne bak. WinDivert, ağ paketlerini yakalayıp değiştirebilen bir sürücü olduğu için bazı antivirüsler onu "RiskTool" ya da "HackTool" olarak işaretler. Microsoft Defender'ın resmi WinDivert arşivini `Malgent` diye işaretlediği de oldu ([WinDivert 411 numaralı bildirim](https://github.com/basil00/WinDivert/issues/411)). Kurulan WinDivert dosyaları resmi sürümle birebir aynıdır ve SHA-256 ile doğrulanır. Uygulamayı kaynak koddan kendin de derleyebilirsin.

**GoodbyeDPI, zapret veya benzeri bir araçla birlikte çalışır mı?**
Aynı anda çalıştırma. İki araç aynı paketleri değiştirmeye çalışır ve bağlantı bozulur. Eclipse Connection, `goodbyedpi.exe`, `winws.exe` ya da `winws2.exe` (zapret) çalışırken korumayı açmaz ve panelde uyarı gösterir. Servis modunda diğer araç kapatıldığında koruma bir dakika içinde kendiliğinden açılır. GoodbyeDPI'ı servis olarak kurduysan önce kendi kaldırma betiğiyle servisini kaldır. Diğer aracın bıraktığı WinDivert 2.x sürücüsü sorun çıkarmaz. Eski bir 1.x sürücü bellekte kaldıysa uygulama onu durdurup yeniden dener, bu da olmazsa panel `654` hatası gösterir ve bilgisayarı yeniden başlatman yeterlidir.

**Ping'i ya da indirme hızını etkiler mi?**
Hayır. Trafik başka bir sunucuya yönlendirilmez. Yalnızca bağlantı kurulurken gönderilen ilk paket işlenir. Kendin görmek için **Hız → Açık/kapalı karşılaştır** düğmesini kullanabilirsin.

**Discord açılıyor ama sesli sohbete bağlanmıyor.**
Önce 1.4.0 veya üstüne güncelle: yeni Discord sürümleri ses ve görüntüyü ayrı bir programda (`discord_media.exe`) çalıştırıyor ve bu uygulamanın önceki sürümleri onu kapsamıyordu. Yine bağlanmazsa **Ayarlar → Ses bağlantısı koruması**'nı aç.

**Çekirdek düzeyinde hile koruması olan bir oyun açılmıyor ya da çöküyor.**
Başka bir araçta, Riot Vanguard'ın WinDivert ile çakıştığına dair [tek bir kullanıcı bildirimi](https://github.com/cagritaskn/GoodbyeDPI-Turkey/issues/178) var; burada yeniden üretilmedi. Benzer bir durum yaşarsan oyunu açmadan önce korumayı kapat.

**Telefonum ev ağı paylaşımıyla bağlanamıyor.**
Uygulamanın bilgisayar adresini yeşil gösterdiğini, Windows'un ağı **Özel** olarak gördüğünü, telefonun DNS'inin tam olarak bu adres olduğunu ve telefonda Özel DNS / VPN'in kapalı olduğunu kontrol et. Bazı modemler Wi-Fi istemcilerini birbirinden yalıtır ("AP isolation" veya "misafir ağı") ya da Wi-Fi ve kablolu cihazları ayrı ağlara koyar; bu durumda paylaşım çalışamaz.

**Bilgisayarımda Wi-Fi yok (kabloyla bağlı masaüstü). Paylaşım yapabilir mi?**
Evet. Bilgisayar Wi-Fi yayını yapmaz, bunu modem yapar. Bilgisayarı modeme Ethernet kablosuyla tak, telefonu modemin Wi-Fi'ına bağla ve yukarıdaki adımları izle. Çalışmayan tek düzen, internete bilgisayarın kendisinin bağlandığı durumdur (modem köprü modunda, bilgisayarda PPPoE bağlantısı): o zaman bilgisayarla diğer cihazlar arasında bir ev ağı yoktur ve uygulama "Ev ağı bulunamadı" der.

**Hiçbir yöntem çalışmıyor.**
Önce **Yöntemler → Derin tarama**'yı dene. Olmazsa **Güvenli DNS** sağlayıcısını değiştirip testi tekrarla, ardından bir **bağlantı raporu** oluştur: özeti engelin DNS, SNI ya da IP düzeyinde olduğunu gösterir. IP düzeyindeki bir engel yerel paket düzenlemesiyle aşılamaz, VPN gerekir.

**Bir site tasarımı, fotoğrafları ya da videoları olmadan açılıyor veya yavaş.**
Varsayılan olarak yalnızca listedeki programlar etkilenir. Listeye tarayıcı eklediysen ya da **Tarayıcılarda da uygula** açıksa 1.3.0 veya üstüne güncelle: önceki sürümler böyle bir tarayıcının açtığı her siteye tam yöntemi uyguluyor ve hepsinde QUIC'i engelliyordu, bazı sunucular da bunu kabul etmiyor. Ardından **Ayarlar → Ağ → Diğer sitelerde hafif yöntem** seçeneğinin açık olduğuna bak. **Tüm DNS sorgularını şifrele** açıksa **Yakın medya sunucuları** da açık kalsın. Tek bir site hâlâ sorun çıkarıyorsa sayfayı bir iki kez yenile; uygulama o siteye davranışını kendiliğinden değiştirir.

**Sürücü yüklenemedi hatası alıyorum.**
Panelde gösterilen hata kodu nedeni belirtir: `577` sürücü imzası doğrulanamadı, `1058` sürücünün Windows kaydı devre dışı kalmış, `1275` sürücü bir güvenlik yazılımı ya da Windows'un yeni sürücü politikası tarafından engellendi, `1753` Windows'un Temel Filtreleme Altyapısı (BFE) hizmeti çalışmıyor demektir. WinDivert imzalıdır ve Güvenli Önyükleme (Secure Boot) açıkken çalışır.

`1058` hatasında 1.3.1 ve üstü, devre dışı kaydı kendisi silip yeniden dener. Hata sürerse GoodbyeDPI, zapret ve benzeri araçları kapatıp **Yeniden başlat**'ı seç (**Kapat** değil: Hızlı Başlatma açıkken Windows eski durumu koruyabilir). Yine gelirse yönetici olarak açılmış bir terminalde `sc.exe delete WinDivert` komutunu çalıştırıp bilgisayarı bir kez daha yeniden başlat. Bu komut yalnızca kaydı siler, uygulama onu yeniden oluşturur.

`1275` hatasında önce antivirüsünün `WinDivert64.sys` dosyasını engelleyip karantinaya almadığına bak. Almadıysa nedeni, Microsoft'un Windows 11'e kademeli olarak getirdiği [sürücü politikası](https://support.microsoft.com/windows/the-windows-driver-policy-ecd2a78c-750c-415d-93f2-e37302ce0443) olabilir: bu politika yalnızca Microsoft'un kendi programı üzerinden imzalanmış sürücüleri kabul eder, WinDivert 2.2.2 ise eski usulle imzalıdır. Politikanın uygulandığı bilgisayarlarda WinDivert kullanan hiçbir araç başlayamaz ([WinDivert 414 numaralı bildirim](https://github.com/basil00/WinDivert/issues/414)). Windows'ta tek bir sürücü için istisna yoktur ve yeni imzayı taşıyan bir WinDivert sürümü henüz çıkmadı; bu yüzden uygulama bunu kendisi çözemez. Bağlantı raporu, politikanın bilgisayarında kapalı mı, yalnızca izlemede mi, yoksa uygulanıyor mu olduğunu gösterir.

**Ayarlar ve günlükler nerede?**
`%ProgramData%\Eclipse Connection` klasöründe: `config.ini`, `panel.log`, `service.log`, `setup.log` ve bağlantı geçmişini tutan `history` klasörü. Bu klasöre yalnızca yöneticiler yazabilir.

## Güvenlik ve gizlilik

- Telemetri, reklam ya da uzak sunucu yoktur. Uygulamanın kendi başına kurduğu bağlantılar yalnızca seçtiğin DoH sağlayıcısına (ulaşılamazsa Quad9 ve Yandex'in alternatif portlarına) giden DNS sorguları, hafif yöntem ölçülürken (açılıştan sonra ve yaklaşık altı saatte bir) ve otomatik test, derin tarama, kendini onarma ile bağlantı raporu sırasında Discord'a yapılan deneme bağlantıları, — yalnızca **Yakın medya sunucuları** ile birlikte **Tüm DNS sorgularını şifrele** ya da **Ev ağı paylaşımı** açıkken ve bağlantı raporu sırasında — yaklaşık altı saatte bir dört DoH sağlayıcısının on bilinen medya sunucusuyla karşılaştırılması, panelin **Bağlantı** sekmesi açıkken `gateway.discord.gg` adresine atılan ping, — **Bağlantıyı ölç** açıkken — modemine, `1.1.1.1`, `8.8.8.8`, `gateway.discord.gg` ya da seçtiğin sunucuya ve kendi yazdığın adrese giden küçük pingler ile dakikada bir `www.msftconnecttest.com` için yapılan DNS sorgusu, — yalnızca sen başlatırsan — `speed.cloudflare.com` ile yapılan hız testi ve — yalnızca sen izin verirsen — güncelleme denetimi için `api.github.com` adresine yapılan tek bir istektir. Hız testinde Cloudflare, ziyaret ettiğin her site gibi IP adresini görür; sonuçlar yalnızca bilgisayarında saklanır.
- **Yakın medya sunucuları** kullanılırken, listende olmayan adlar seçtiğin sağlayıcı yerine dört DoH sağlayıcısından bir başkasına sorulabilir. Yalnızca kendi seçimini kullanmak istersen bu ayarı kapat.
- Ev ağı paylaşımı varsayılan olarak kapalıdır. Açıkken yalnızca özel adreslerde dinler, yalnızca aynı yerel alt ağdaki cihazlara yanıt verir, yalnızca listendeki alan adlarını aktarır ve Windows güvenlik duvarı kuralı uygulamayla, yerel alt ağla ve özel ağlarla sınırlıdır.
- Uygulama `Program Files` altına, ayarlar ise yalnızca yöneticilerin yazabildiği bir klasöre kurulur. Böylece yetkisiz bir kullanıcı yönetici olarak çalışan dosyaları değiştiremez.
- Setup, kurduğu her dosyayı sabit bir SHA-256 değeriyle karşılaştırır, doğrudan `Program Files` içine yazar ve geçici klasörden hiçbir şey çalıştırmaz. .NET Framework'ü indirmesi gerekirse önce Microsoft imzasını doğrular.
- Paket motoru giden paketlerden yalnızca yukarıda sayılanları yakalar. Gelen trafik, uzaklık (TTL) ölçümü ve bağlantı sağlığı için kopyası üzerinden okunur. Tek istisna sahte kesinti korumasıdır: 443 ve 80 numaralı portlardan gelen RST paketleri denetlenir, sahte olanlar en fazla 1,5 saniye bekletilir ya da düşürülür, diğerleri değiştirilmeden iletilir. İçinde veri taşıyan gelen paketler hiçbir zaman bekletilmez ya da değiştirilmez. Kendi oluşturduğu paketleri tekrar yakalamamak için filtre `!impostor` koşulunu kullanır.
- Bağlantı geçmişi bilgisayarında kalır, hiçbir yere gönderilmez. Program trafiği yalnızca sekmesi açıkken okunur ve kaydedilmez.
- Bağlantı raporu yerel IP adresi, bilgisayar adı veya kullanıcı adı içermez. Günlükler ve kayıtlı ağ adları bilgisayarında kalır.

## Lisans

Eclipse Connection [MIT Lisansı](LICENSE) ile dağıtılır.

Setup'ın içinde gelen [WinDivert](https://github.com/basil00/WinDivert) © basil00, LGPL-3.0 (veya GPL-2.0) lisanslıdır. Değiştirilmeden dağıtılır, lisans metni kurulum klasöründeki `WinDivert-LICENSE.txt` dosyasındadır.

## Teşekkürler

DPI atlatma teknikleri konusunda yol gösteren [GoodbyeDPI](https://github.com/ValdikSS/GoodbyeDPI), [GoodbyeDPI-Turkey](https://github.com/cagritaskn/GoodbyeDPI-Turkey) ve [zapret](https://github.com/bol-van/zapret) projelerine ve [WinDivert](https://github.com/basil00/WinDivert)'e teşekkürler. Eclipse Connection bu projelerden kod içermez.

## Sorumluluk reddi

Bu yazılım ağ trafiğini yalnızca senin bilgisayarında düzenler, hiçbir trafiği başka bir sunucuya yönlendirmez. Kullanımının bulunduğun ülkedeki yasalara ve hizmet sağlayıcının kullanım koşullarına uygunluğu kullanıcının sorumluluğundadır. Yazılım "olduğu gibi" sunulur, hiçbir garanti verilmez.
