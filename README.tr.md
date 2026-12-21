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
- **Evinle paylaşır.** Ev ağındaki telefon, tablet ve diğer cihazlar Discord'a bilgisayarın üzerinden erişebilir; bilgisayar Ethernet kablosuyla bağlı, Wi-Fi'ı olmayan bir masaüstü olsa bile.
- **Tek tıkla kurulur.** `Kur.bat` eksik .NET Framework'ü ve WinDivert sürücüsünü indirir, doğrular ve kurar.
- **Tamamen açık kaynaktır.** Kod MIT lisanslıdır, harici kütüphane kullanılmaz.

## Özellikler

| Özellik | Açıklama |
|---|---|
| Sade panel | Tek güç düğmesi, sağlayıcı seçimi, etkin yöntem kartı ve otomatik test aynı ekranda |
| 7 hazır yöntem + özel yöntem | Sahte paket türü, TTL, tekrar sayısı, bölme noktaları ve sıra elle ayarlanabilir |
| Otomatik test | Discord sunucularına gerçek TLS bağlantısı kurarak her yöntemi ölçer, en iyisini **EN İYİ** etiketiyle öne çıkarır ve seçer |
| Kendi kendini onaran koruma | Hedef bağlantıların başarılı olup olmadığını izler. Art arda başarısız olursa arka planda yeniden test eder ve çalışan yönteme geçer |
| Ağa göre profil | Her Wi-Fi veya ağ için en iyi yöntemi hatırlar, ağlar arasında geçince kendiliğinden değiştirir |
| Ev ağı paylaşımı | Aynı ağdaki telefon, tablet ve konsollar bu bilgisayarı DNS sunucusu olarak kullanıp hedef uygulamalara erişir |
| Bağlantı raporu | DNS'i, engelin türünü (DNS, SNI veya IP), sunucu mesafesini ve tüm yöntemleri tanılar, sonucu sade bir dille açıklar |
| Diller | İngilizce, Türkçe ve İspanyolca. Windows diline göre kendiliğinden seçilir, ayarlardan değiştirilebilir |
| Güncelleme denetimi | Varsayılan olarak elle. İsteğe bağlı günlük denetim yeni sürüm çıktığında haber verir |
| Program listesi | Discord (Stable, PTB, Canary ve güncelleyicisi) hazır gelir. Roblox tek tıkla eklenir. İstediğin `.exe` dosyasını alan adlarıyla birlikte ekleyebilirsin |
| Güvenli DNS (DoH) | Hedef alan adları Cloudflare, Google, AdGuard veya OpenDNS üzerinden şifreli çözülür, operatör DNS'inin yanlış yanıtları devre dışı kalır |
| QUIC engelleme | Hedef programların QUIC denemeleri düşürülür, programlar kararlı TCP bağlantısına geçer |
| Ses bağlantısı koruması | Discord sesli sohbetinin IP keşif paketinden önce sahte UDP paketleri gönderir |
| Windows ile başlat | Görev Zamanlayıcı kullanılır, oturum açılınca UAC sorusu olmadan tepside başlar |
| Windows servisi | Tek tıkla servis olarak kurulur. Koruma oturum açılmadan önce başlar, panel kapalıyken de çalışır |
| Günlük kayıtları | Son olaylar panelden görüntülenir ve tek tıkla kopyalanır |

## Nasıl çalışır?

Türkiye'deki Discord engeli iki noktada uygulanır:

1. **DNS:** Operatörün DNS sunucusu Discord adresleri için yanlış yanıt döner.
2. **SNI denetimi (DPI):** HTTPS bağlantısının ilk paketindeki şifrelenmemiş sunucu adı (SNI) okunur ve bağlantı kesilir.

Eclipse Connection, [WinDivert](https://reqrypt.org/windivert.html) sürücüsüyle yalnızca şu paketleri yakalar:

- **TLS ClientHello:** Hedef programın ilk paketinden önce sahte bir el sıkışma (SNI: `www.google.com`) gönderilir. Sahte paket DPI cihazına ulaşır ama sunucuya ulaşmaz: düşük TTL, bozuk sağlama toplamı ya da geçersiz sıra numarası sayesinde yolda düşer veya sunucu tarafından yok sayılır. Gerçek paket ayrıca parçalara bölünür ve gerekirse ters sırada gönderilir. DPI cihazı sahte adı görür, sunucu ise gerçek isteği birleştirir.
- **DNS:** Hedef alan adlarına giden sorgular DNS-over-HTTPS ile çözülür ve yanıt doğrudan programa iletilir. Sonuçlar süresi dolana kadar önbellekte tutulur. Hiçbir DoH sunucusuna ulaşılamazsa sorgu, operatörlerin karışmadığı alternatif portlardaki çözücülere sorulur: Quad9 `9.9.9.9:9953`, ardından Yandex `77.88.8.8:1253` (GoodbyeDPI-Turkey'in kullandığı yöntem).
- **QUIC:** Hedef programların QUIC başlangıç paketleri düşürülür.

Bağlantı kurulduktan sonraki tüm veri (mesajlar, görüntü, ses, dosyalar) olduğu gibi akar, uygulama ona dokunmaz. Bu yüzden ping ve hız değişmez.

Sahte paketlerin TTL değeri, **Eclipse Uyarlamalı** ve **Otomatik TTL** yöntemlerinde sunucudan gelen SYN-ACK paketinin TTL değerine bakılarak sunucuya olan uzaklığa göre hesaplanır. Böylece sahte paket DPI cihazını geçer ama sunucuya varmadan düşer.

### Kendi kendini onaran koruma

Koruma açıkken motor, biçimlendirdiği el sıkışmalara gelen yanıtları pasif olarak izler: TLS ServerHello gelirse yöntem çalışıyordur; sıfırlama (RST) ya da altı saniyelik sessizlik başarısızlık sayılır. Art arda üç başarısızlıkta (açılıştan ve ağ değişiminden sonra kısa bir bekleme süresiyle) uygulama yöntem testini arka planda çalıştırır, mevcut yöntem hâlâ çalışıyorsa onu korur, çalışmıyorsa en iyi çalışan yönteme geçer ve bildirim gösterir. En fazla 10 dakikada bir (başarısız denemeden sonra 30 dakikada bir) yeniden dener. Yalnızca bildirim almak istersen **Ayarlar → Koruma** bölümünden kapatabilirsin.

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
4. Uygulamayı tamamen kapatıp yeniden aç.

Notlar: bilgisayar açık ve koruma etkin kalmalı. Yalnızca listendeki uygulamaların bağlantıları bilgisayardan geçer; geri kalan her şey doğrudan bağlanır. Sesli sohbet diğer cihazlarda çalışmayabilir. Windows ağı **Özel** olarak görmeli (güvenlik duvarı kuralı özel ağlar ve yerel alt ağ ile sınırlıdır); ağ **Ortak** ise uygulama uyarır. Değiştirmek için: **Ayarlar → Ağ ve İnternet → Ethernet → Ağ profili türü → Özel ağ** (Wi-Fi'da: **Wi-Fi → ağın → Ağ profili türü**). Modemden bilgisayara sabit adres (DHCP rezervasyonu) vermek, yeniden başlatmalardan sonra da kurulumun çalışmasını sağlar.

### Bağlantı raporu

**Ayarlar → Bakım → Bağlantı raporu** korumayı yaklaşık bir dakika duraklatır ve şunları denetler:

- her DoH sağlayıcısı, alternatif portlar, düz DNS ve sistem DNS'in (sistem DNS'i engel sayfası döndürüyor mu);
- Discord'a doğrudan TLS bağlantısı ile aynı sunucuya kontrol adıyla yapılan bağlantının karşılaştırması; bu, SNI engelini sessiz düşürmeden ya da IP engelinden ayırır;
- sunucu mesafesi (TTL) ve otomatik sahte TTL;
- tüm yöntemler, tek tek.

Sonunda sade bir özet verir. Rapor kişisel veri içermez (yerel IP, bilgisayar adı veya kullanıcı adı yok), bu yüzden yardım isterken gönül rahatlığıyla paylaşabilirsin.

## Yöntemler

| Yöntem | Ne yapar | GoodbyeDPI'daki yaklaşık karşılığı |
|---|---|---|
| **Eclipse Uyarlamalı** | Uzaklığa göre hesaplanan TTL'li sahte paket (hesaplanamazsa TTL 5), 2. bayttan ve SNI ortasından bölme, ters sıra | `-5 --set-ttl 5` ve ek SNI bölmesi |
| **Klasik TTL 5** | TTL 5 sahte paket, 2. bayttan bölme, ters sıra | `--set-ttl 5 -e 2 --reverse-frag` |
| **Otomatik TTL** | Yalnızca güvenli uzaklıkta sahte paket, 2. bayttan ters bölme | `-5` |
| **Derin Karıştırma** | Bozuk sağlama toplamlı ve geçmiş sıra numaralı sahte paket, ters bölme | `-9` |
| **Kısa TTL 3** | Yalnızca TTL 3 sahte paket, bölme yok | `--set-ttl 3` |
| **Hafif Bölme** | Sahte paket yok, SNI ortasından tek bölme | `-e` bölmesi |
| **Ters Sıra** | Sahte paket yok, çoklu bölme ve ters sıra | `--reverse-frag` |
| **Özel** | Tüm ayarlar elle: sahte paket türü, TTL (1–20), tekrar (1–5), bölme noktaları (`2,sni` gibi), ters sıra | — |

Özel yöntemde bölme noktası olarak bayt sırası (`1`–`1400`), `sni` (sunucu adının ortası) ve `host` (sunucu adının başı) kullanılabilir.

## Sağlayıcıya göre öneriler

Panelde sağlayıcını seçtiğinde yöntemler aşağıdaki sırayla denenir ve ilk sıradaki **ÖNERİLEN** olarak işaretlenir.

| Sağlayıcı | Öneri sırası |
|---|---|
| Bilmiyorum / Diğer | Eclipse Uyarlamalı → Klasik TTL 5 → Otomatik TTL → Kısa TTL 3 |
| Türk Telekom | Klasik TTL 5 → Eclipse Uyarlamalı → Otomatik TTL → Kısa TTL 3 |
| Turkcell Superonline | Otomatik TTL → Derin Karıştırma → Kısa TTL 3 → Eclipse Uyarlamalı |
| Vodafone Net | Klasik TTL 5 → Eclipse Uyarlamalı → Derin Karıştırma → Otomatik TTL |
| TurkNet | Eclipse Uyarlamalı → Hafif Bölme → Ters Sıra → Klasik TTL 5 |
| Kablonet / Türksat | Eclipse Uyarlamalı → Klasik TTL 5 → Otomatik TTL → Derin Karıştırma |
| Millenicom, D-Smart ve diğer altyapılar | Klasik TTL 5 → Eclipse Uyarlamalı → Otomatik TTL → Kısa TTL 3 |
| Mobil hat veya modem | Eclipse Uyarlamalı → Derin Karıştırma → Klasik TTL 5 → Otomatik TTL |

> Geliştirme sırasında Türkiye'deki bir ev hattında yapılan ölçümde, DPI cihazının SNI'de `discord.com` görünce 10–15 ms içinde bağlantıyı sıfırladığı, TTL değeri 3 ile 8 arasındaki sahte paketlerin bunu aştığı, tek başına bölmenin ve bozuk sağlama toplamlı sahte paketlerin ise aşamadığı görüldü. Bu sıralar o ölçüm ve topluluk deneyimlerinden derlenmiş başlangıç noktalarıdır. Operatörler DPI ayarlarını sık değiştirir ve aynı operatörde bile bölgeye göre fark olabilir. Kesin sonuç için panelde **En iyi yöntemi otomatik bul** düğmesine bas. Test, bağlantında çalışan yöntemler arasından listede en önde olanı seçer ve sonuçları **Yöntemler** sekmesinde milisaniye olarak gösterir.

## Kurulum

**Gereksinimler:** Windows 10 veya 11 (64 ya da 32 bit), yönetici hesabı. ARM64 işlemcili cihazlar WinDivert desteklemediği için çalışmaz.

### Hazır paketle (önerilen)

1. [Releases](../../releases) sayfasından `EclipseConnection-1.1.0.zip` dosyasını indir ve bir klasöre çıkar.
2. `Kur.bat` dosyasına çift tıkla ve yönetici iznini onayla.
3. Panel açılınca güç düğmesine bas. İlk kullanımda **En iyi yöntemi otomatik bul** düğmesine basman önerilir.

1.0.0'dan güncelleme: yeni `Kur.bat` dosyasını çalıştırman yeterli. Ayarların, programların ve servis modun korunur.

### Kaynak koddan

Depoyu **Code → Download ZIP** ile indirip çıkar ya da `git clone` ile klonla, ardından `Kur.bat` dosyasını çalıştır. Hazır derleme bulunmadığında uygulama kurulum sırasında kaynak koddan derlenir. Derleyici .NET Framework ile birlikte gelir, Visual Studio ya da başka bir araç gerekmez.

### Kur.bat ne yapar?

1. Yönetici izni ister.
2. İşlemci mimarisini denetler (x64 ve x86 desteklenir).
3. .NET Framework 4.7.2 veya üstü yoksa Microsoft'tan .NET Framework 4.8'i indirir, Microsoft imzasını doğrular ve sessizce kurar.
4. WinDivert 2.2.2'yi resmi GitHub sürümünden indirir ve arşivin ve her dosyanın SHA-256 özetini koddaki sabit değerlerle karşılaştırır. Eşleşmezse kurulumu durdurur.
5. Hazır derleme yoksa uygulamayı kaynak koddan derler.
6. Uygulamayı `C:\Program Files\Eclipse Connection` klasörüne kurar, Başlat menüsü ve masaüstü kısayolu oluşturur, **Uygulamalar ve özellikler** listesine ekler.
7. Daha önce kurulmuş bir sürüm varsa durdurur, günceller ve servisini yeniden başlatır. Ayarların korunur.

Kurulum mesajları Windows diline göre (İngilizce, Türkçe veya İspanyolca) gösterilir.

## Kullanım

| Sekme | İçerik |
|---|---|
| **Bağlantı** | Güç düğmesi, sağlayıcı seçimi, etkin yöntem ve otomatik test |
| **Yöntemler** | Tüm yöntemler, test sonuçları, **EN İYİ** ve **ÖNERİLEN** etiketleri, özel yöntem düzenleyicisi |
| **Programlar** | Tünellenen programlar. Her biri tek tıkla açılıp kapatılır, yenileri eklenir |
| **Ayarlar** | Dil, başlangıç, servis, kendini onarma, ağ profilleri, DNS, QUIC, ses koruması, ev ağı paylaşımı, güncellemeler, bağlantı raporu, günlük kayıtları |

Paneli kapatmak uygulamayı kapatmaz, uygulama tepside çalışmaya devam eder. Tamamen çıkmak için tepsi simgesine sağ tıklayıp **Çıkış**'ı seç. Panel açıkken `Ctrl+1`…`Ctrl+4` sekmeler arasında geçiş yapar.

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

İstek, User-Agent içinde yalnızca uygulama sürümünü taşır. Güncellemeler hiçbir zaman kendiliğinden indirilmez veya kurulmaz.

### Dil

Dil Windows'tan alınır: Windows Türkçe veya İspanyolca ise o dil kullanılır, diğer tüm dillerde İngilizceye düşer. **Ayarlar → Genel → Dil** ile elle seçebilirsin.

### Servis modu

**Ayarlar → Windows servisi olarak çalıştır** açıldığında koruma `EclipseConnection` adlı Windows servisine taşınır. Servis bilgisayar açılırken başlar, çökerse kendini yeniden başlatır ve panel kapalıyken de çalışır. Panel bu durumda servisi yönetir: güç düğmesi servisi başlatır ya da durdurur, ayar değişiklikleri servise anında uygulanır. Kendini onarma, ağ profilleri ve ev ağı paylaşımı da servisin içinde çalışır.

### Komut satırı

| Parametre | Açıklama |
|---|---|
| `--autostart` | Oturum açılışında kullanılır, **Tepside sessiz başlat** açıksa paneli göstermez |
| `--uninstall` | Uygulamayı onay sorarak kaldırır, `--quiet` ile birlikte sessiz kaldırır |
| `--service` | Windows servisi tarafından kullanılır, elle çalıştırılmaz |

## Kaldırma

Aşağıdakilerden biri yeterlidir:

- Paketteki `Kaldir.bat` dosyasını çalıştır.
- **Ayarlar → Uygulamalar → Yüklü uygulamalar** listesinden **Eclipse Connection**'ı kaldır.

Kaldırıcı servisi, başlangıç görevini, güvenlik duvarı kuralını, kısayolları, ayarları ve program klasörünü siler. WinDivert sürücüsü de durdurulur.

## Kaynaktan derleme

```powershell
.\build.bat
.\build.bat -Package
```

- Çıktı `build\` klasörüne yazılır. WinDivert dosyaları doğrulanarak `build\x64` ve `build\x86` klasörlerine konur.
- `build\` klasöründen doğrudan çalıştırmak için `WinDivert.dll` ve `WinDivert64.sys` (32 bit Windows'ta `x86` klasöründeki `WinDivert32.sys`) dosyalarını exe'nin yanına kopyala. Güvenlik nedeniyle **Windows servisi** ve **Windows ile başlat** yalnızca `Program Files` altına kurulmuş uygulamada açılabilir, çünkü bu özellikler uygulamayı yönetici yetkisiyle başlatır.
- `-Package` parametresi dağıtıma hazır `dist\EclipseConnection-1.1.0.zip` paketini üretir ve SHA-256 özetini yazar.
- Derleme, Windows ile gelen .NET Framework derleyicisini (`csc.exe`, C# 5) kullanır.
- `.github/workflows/build.yml` her gönderimde derler. `v` ile başlayan bir etiket (`v1.1.0` gibi) gönderildiğinde paket GitHub Releases'a otomatik yüklenir.

### Proje yapısı

```
assets/            Simge ve logo
scripts/           Derleme ve kurulum betikleri (lang.ps1 kurulum metinlerini içerir)
src/Engine.cs      Paket motoru: TLS bölme, sahte paket, DNS, QUIC, sağlık izleme
src/Host.cs        Motoru kendini onarma, ağ profilleri ve paylaşımla çalıştırır
src/Strategy.cs    Yöntemler ve sağlayıcı önerileri
src/Prober.cs      Otomatik test
src/Report.cs      Bağlantı raporu
src/Network.cs     Ağ tanıma ve ağa göre profiller
src/Lan.cs         Ev ağı paylaşımı: DNS sunucusu, SNI aktarıcı, güvenlik duvarı kuralı
src/Updater.cs     Güncelleme denetimi
src/Lang.cs        İngilizce, Türkçe ve İspanyolca metinler
src/Doh.cs         DNS-over-HTTPS istemcisi
src/Dns.cs         DNS mesajları ve önbellek
src/Owners.cs      Bağlantının hangi programa ait olduğunu bulma
src/Tls.cs         TLS ClientHello ayrıştırma ve sahte el sıkışma
src/Packet.cs      IPv4/IPv6, TCP ve UDP başlıkları
src/Native.cs      WinDivert ve Windows API tanımları
src/ServiceHost.cs Windows servisi
src/SystemTools.cs Başlangıç görevi, servis kurulumu, kaldırıcı
src/Ui/            Panel, tepsi simgesi ve iletişim kutuları
Kur.bat            Tek tıkla kurulum
Kaldir.bat         Kaldırma
build.bat          Derleme
```

## Sık sorulan sorular

**Antivirüs uyarı veriyor.**
WinDivert, ağ paketlerini yakalayıp değiştirebilen bir sürücü olduğu için bazı antivirüsler onu "RiskTool" ya da "HackTool" olarak işaretler. Kurulan WinDivert dosyaları resmi sürümle birebir aynıdır ve SHA-256 ile doğrulanır. Uygulamayı kaynak koddan kendin de derleyebilirsin.

**GoodbyeDPI, zapret veya benzeri bir araçla birlikte çalışır mı?**
Aynı anda çalıştırma. İki araç aynı paketleri değiştirmeye çalışır ve bağlantı bozulur. Eclipse Connection, `goodbyedpi.exe` ya da `winws.exe` (zapret) çalışırken korumayı açmaz ve panelde uyarı gösterir. Servis modunda diğer araç kapatıldığında koruma bir dakika içinde kendiliğinden açılır. GoodbyeDPI'ı servis olarak kurduysan önce kendi kaldırma betiğiyle servisini kaldır. Diğer aracın bıraktığı WinDivert 2.x sürücüsü sorun çıkarmaz. Eski bir 1.x sürücü bellekte kaldıysa uygulama onu durdurup yeniden dener, bu da olmazsa panel `654` hatası gösterir ve bilgisayarı yeniden başlatman yeterlidir.

**Ping'i ya da indirme hızını etkiler mi?**
Hayır. Trafik başka bir sunucuya yönlendirilmez. Yalnızca bağlantı kurulurken gönderilen ilk paket işlenir.

**Discord açılıyor ama sesli sohbete bağlanmıyor.**
**Ayarlar → Ses bağlantısı koruması**'nı aç.

**Telefonum ev ağı paylaşımıyla bağlanamıyor.**
Uygulamanın bilgisayar adresini yeşil gösterdiğini, Windows'un ağı **Özel** olarak gördüğünü, telefonun DNS'inin tam olarak bu adres olduğunu ve telefonda Özel DNS / VPN'in kapalı olduğunu kontrol et. Bazı modemler Wi-Fi istemcilerini birbirinden yalıtır ("AP isolation" veya "misafir ağı") ya da Wi-Fi ve kablolu cihazları ayrı ağlara koyar; bu durumda paylaşım çalışamaz.

**Bilgisayarımda Wi-Fi yok (kabloyla bağlı masaüstü). Paylaşım yapabilir mi?**
Evet. Bilgisayar Wi-Fi yayını yapmaz, bunu modem yapar. Bilgisayarı modeme Ethernet kablosuyla tak, telefonu modemin Wi-Fi'ına bağla ve yukarıdaki adımları izle. Çalışmayan tek düzen, internete bilgisayarın kendisinin bağlandığı durumdur (modem köprü modunda, bilgisayarda PPPoE bağlantısı): o zaman bilgisayarla diğer cihazlar arasında bir ev ağı yoktur ve uygulama "Ev ağı bulunamadı" der.

**Hiçbir yöntem çalışmıyor.**
**Güvenli DNS** sağlayıcısını değiştirip testi tekrarla, ardından bir **bağlantı raporu** oluştur: özeti engelin DNS, SNI ya da IP düzeyinde olduğunu gösterir. IP düzeyindeki bir engel yerel paket düzenlemesiyle aşılamaz, VPN gerekir.

**Bazı siteler yavaşladı.**
Varsayılan olarak yalnızca listedeki programlar etkilenir. **Tarayıcılarda da uygula** açıksa ve tarayıcıda yavaşlık varsa TTL kullanmayan bir yöntem (Hafif Bölme, Ters Sıra) dene.

**Sürücü yüklenemedi hatası alıyorum.**
Panelde gösterilen hata kodu nedeni belirtir: `577` sürücü imzası doğrulanamadı, `1275` sürücü bir güvenlik yazılımı tarafından engellendi, `1753` Windows'un Temel Filtreleme Altyapısı (BFE) hizmeti çalışmıyor demektir. WinDivert imzalıdır ve Güvenli Önyükleme (Secure Boot) açıkken çalışır.

**Ayarlar ve günlükler nerede?**
`%ProgramData%\Eclipse Connection` klasöründe: `config.ini`, `panel.log`, `service.log`. Bu klasöre yalnızca yöneticiler yazabilir.

## Güvenlik ve gizlilik

- Telemetri, reklam ya da uzak sunucu yoktur. Uygulamanın kendi başına kurduğu bağlantılar yalnızca seçtiğin DoH sağlayıcısına (ulaşılamazsa Quad9 ve Yandex'in alternatif portlarına) giden DNS sorguları, otomatik test, kendini onarma ve bağlantı raporu sırasında Discord'a yapılan deneme bağlantıları ve — yalnızca sen izin verirsen — güncelleme denetimi için `api.github.com` adresine yapılan tek bir istektir.
- Ev ağı paylaşımı varsayılan olarak kapalıdır. Açıkken yalnızca özel adreslerde dinler, yalnızca aynı yerel alt ağdaki cihazlara yanıt verir, yalnızca listendeki alan adlarını aktarır ve Windows güvenlik duvarı kuralı uygulamayla, yerel alt ağla ve özel ağlarla sınırlıdır.
- Uygulama `Program Files` altına, ayarlar ise yalnızca yöneticilerin yazabildiği bir klasöre kurulur. Böylece yetkisiz bir kullanıcı yönetici olarak çalışan dosyaları değiştiremez.
- Kurulumda indirilen her dosya doğrulanır: WinDivert için sabit SHA-256 özetleri, .NET Framework için Microsoft Authenticode imzası.
- Paket motoru yalnızca giden paketleri yakalar. Gelen trafik yalnızca uzaklık (TTL) ölçümü ve bağlantı sağlığı için kopyası üzerinden okunur, hiçbir zaman bekletilmez ya da değiştirilmez. Kendi oluşturduğu paketleri tekrar yakalamamak için filtre `!impostor` koşulunu kullanır.
- Bağlantı raporu yerel IP adresi, bilgisayar adı veya kullanıcı adı içermez. Günlükler ve kayıtlı ağ adları bilgisayarında kalır.

## Lisans

Eclipse Connection [MIT Lisansı](LICENSE) ile dağıtılır.

Kurulumda kullanılan [WinDivert](https://github.com/basil00/WinDivert) © basil00, LGPL-3.0 (veya GPL-2.0) lisanslıdır. Değiştirilmeden dağıtılır, lisans metni kurulum klasöründeki `WinDivert-LICENSE.txt` dosyasındadır.

## Teşekkürler

DPI atlatma teknikleri konusunda yol gösteren [GoodbyeDPI](https://github.com/ValdikSS/GoodbyeDPI), [GoodbyeDPI-Turkey](https://github.com/cagritaskn/GoodbyeDPI-Turkey) ve [zapret](https://github.com/bol-van/zapret) projelerine ve [WinDivert](https://github.com/basil00/WinDivert)'e teşekkürler. Eclipse Connection bu projelerden kod içermez.

## Sorumluluk reddi

Bu yazılım ağ trafiğini yalnızca senin bilgisayarında düzenler, hiçbir trafiği başka bir sunucuya yönlendirmez. Kullanımının bulunduğun ülkedeki yasalara ve hizmet sağlayıcının kullanım koşullarına uygunluğu kullanıcının sorumluluğundadır. Yazılım "olduğu gibi" sunulur, hiçbir garanti verilmez.
