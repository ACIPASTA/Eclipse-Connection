<p align="center">
  <img src="assets/logo.png" width="104" alt="Eclipse Connection simgesi">
</p>

<h1 align="center">Eclipse Connection</h1>

<p align="center">
  Discord'u ve seçtiğin programları DPI engeline takılmadan çalıştıran, yalnızca hedef programlara dokunan hafif bir Windows uygulaması.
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
- **Tek tıkla kurulur.** `Kur.bat` eksik .NET Framework'ü ve WinDivert sürücüsünü indirir, doğrular ve kurar.
- **Tamamen açık kaynaktır.** Kod MIT lisanslıdır, harici kütüphane kullanılmaz.

## Özellikler

| Özellik | Açıklama |
|---|---|
| Sade panel | Tek güç düğmesi, sağlayıcı seçimi, etkin yöntem kartı ve otomatik test aynı ekranda |
| 7 hazır yöntem + özel yöntem | Sahte paket türü, TTL, tekrar sayısı, bölme noktaları ve sıra elle ayarlanabilir |
| Otomatik test | Discord sunucularına gerçek TLS bağlantısı kurarak her yöntemi ölçer, en iyisini **EN İYİ** etiketiyle öne çıkarır ve seçer |
| Program listesi | Discord (Stable, PTB, Canary ve güncelleyicisi) hazır gelir. Roblox tek tıkla eklenir. İstediğin `.exe` dosyasını alan adlarıyla birlikte ekleyebilirsin |
| Güvenli DNS (DoH) | Hedef alan adları Cloudflare, Google, AdGuard veya OpenDNS üzerinden şifreli çözülür, operatör DNS'inin yanlış yanıtları devre dışı kalır |
| QUIC engelleme | Hedef programların QUIC denemeleri düşürülür, programlar kararlı TCP bağlantısına geçer |
| Ses bağlantısı koruması | Discord sesli sohbetinin IP keşif paketinden önce sahte UDP paketleri gönderir |
| Windows ile başlat | Görev Zamanlayıcı kullanılır, oturum açılınca UAC sorusu olmadan tepside başlar |
| Tepside sessiz başlat | Açılışta panel gösterilmez, uygulama yalnızca tepside çalışır |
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

1. [Releases](../../releases) sayfasından `EclipseConnection-1.0.0.zip` dosyasını indir ve bir klasöre çıkar.
2. `Kur.bat` dosyasına çift tıkla ve yönetici iznini onayla.
3. Panel açılınca güç düğmesine bas. İlk kullanımda **En iyi yöntemi otomatik bul** düğmesine basman önerilir.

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

## Kullanım

| Sekme | İçerik |
|---|---|
| **Bağlantı** | Güç düğmesi, sağlayıcı seçimi, etkin yöntem ve otomatik test |
| **Yöntemler** | Tüm yöntemler, test sonuçları, **EN İYİ** ve **ÖNERİLEN** etiketleri, özel yöntem düzenleyicisi |
| **Programlar** | Tünellenen programlar. Her biri tek tıkla açılıp kapatılır, yenileri eklenir |
| **Ayarlar** | Başlangıç, servis, DNS, QUIC, ses koruması, günlük kayıtları |

Paneli kapatmak uygulamayı kapatmaz, uygulama tepside çalışmaya devam eder. Tamamen çıkmak için tepsi simgesine sağ tıklayıp **Çıkış**'ı seç. Panel açıkken `Ctrl+1`…`Ctrl+4` sekmeler arasında geçiş yapar.

### Başka bir program eklemek

**Programlar → Program ekle…** ile:

- **Görünen ad:** Listede görünecek ad.
- **Program dosyası:** `Spotify.exe` gibi dosya adları ya da `Discord\Update.exe` gibi yol sonları, virgülle birden fazla. **Gözat…** ile seçilebilir.
- **Alan adları (isteğe bağlı):** Güvenli DNS ile çözülecek alan adları. Alt alan adları kendiliğinden kapsanır.

Ayarlar'daki **Tarayıcılarda da uygula** açıkken, listedeki alan adlarına hangi programdan bağlanılırsa bağlanılsın (örneğin tarayıcıdan discord.com) koruma uygulanır.

### Servis modu

**Ayarlar → Windows servisi olarak çalıştır** açıldığında koruma `EclipseConnection` adlı Windows servisine taşınır. Servis bilgisayar açılırken başlar, çökerse kendini yeniden başlatır ve panel kapalıyken de çalışır. Panel bu durumda servisi yönetir: güç düğmesi servisi başlatır ya da durdurur, ayar değişiklikleri servise anında uygulanır.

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

Kaldırıcı servisi, başlangıç görevini, kısayolları, ayarları ve program klasörünü siler. WinDivert sürücüsü de durdurulur.

## Kaynaktan derleme

```powershell
.\build.bat
.\build.bat -Package
```

- Çıktı `build\` klasörüne yazılır. WinDivert dosyaları doğrulanarak `build\x64` ve `build\x86` klasörlerine konur.
- `build\` klasöründen doğrudan çalıştırmak için `WinDivert.dll` ve `WinDivert64.sys` (32 bit Windows'ta `x86` klasöründeki `WinDivert32.sys`) dosyalarını exe'nin yanına kopyala. Güvenlik nedeniyle **Windows servisi** ve **Windows ile başlat** yalnızca `Program Files` altına kurulmuş uygulamada açılabilir, çünkü bu özellikler uygulamayı yönetici yetkisiyle başlatır.
- `-Package` parametresi dağıtıma hazır `dist\EclipseConnection-1.0.0.zip` paketini üretir ve SHA-256 özetini yazar.
- Derleme, Windows ile gelen .NET Framework derleyicisini (`csc.exe`, C# 5) kullanır.
- `.github/workflows/build.yml` her gönderimde derler. `v` ile başlayan bir etiket (`v1.0.0` gibi) gönderildiğinde paket GitHub Releases'a otomatik yüklenir.

### Proje yapısı

```
assets/            Simge ve logo
scripts/           Derleme ve kurulum betikleri
src/Engine.cs      Paket motoru: TLS bölme, sahte paket, DNS ve QUIC işleme
src/Strategy.cs    Yöntemler ve sağlayıcı önerileri
src/Prober.cs      Otomatik test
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

**Hiçbir yöntem çalışmıyor.**
Önce **Güvenli DNS** sağlayıcısını değiştirip testi tekrarla. Hâlâ çalışmıyorsa sağlayıcın engeli DPI yerine IP düzeyinde uyguluyor olabilir. Bu durumda yerel paket düzenlemesi yeterli olmaz, VPN gerekir.

**Bazı siteler yavaşladı.**
Varsayılan olarak yalnızca listedeki programlar etkilenir. **Tarayıcılarda da uygula** açıksa ve tarayıcıda yavaşlık varsa TTL kullanmayan bir yöntem (Hafif Bölme, Ters Sıra) dene.

**Sürücü yüklenemedi hatası alıyorum.**
Panelde gösterilen hata kodu nedeni belirtir: `577` sürücü imzası doğrulanamadı, `1275` sürücü bir güvenlik yazılımı tarafından engellendi, `1753` Windows'un Temel Filtreleme Altyapısı (BFE) hizmeti çalışmıyor demektir. WinDivert imzalıdır ve Güvenli Önyükleme (Secure Boot) açıkken çalışır.

**Ayarlar ve günlükler nerede?**
`%ProgramData%\Eclipse Connection` klasöründe: `config.ini`, `panel.log`, `service.log`. Bu klasöre yalnızca yöneticiler yazabilir.

## Güvenlik ve gizlilik

- Telemetri, reklam ya da uzak sunucu yoktur. Uygulamanın kendi başına kurduğu bağlantılar yalnızca seçtiğin DoH sağlayıcısına (ulaşılamazsa Quad9 ve Yandex'in alternatif portlarına) giden DNS sorguları ve otomatik test sırasında Discord'a yapılan deneme bağlantılarıdır.
- Uygulama `Program Files` altına, ayarlar ise yalnızca yöneticilerin yazabildiği bir klasöre kurulur. Böylece yetkisiz bir kullanıcı yönetici olarak çalışan dosyaları değiştiremez.
- Kurulumda indirilen her dosya doğrulanır: WinDivert için sabit SHA-256 özetleri, .NET Framework için Microsoft Authenticode imzası.
- Paket motoru yalnızca giden paketleri yakalar. Gelen trafik yalnızca uzaklık (TTL) ölçümü için kopyası üzerinden okunur, hiçbir zaman bekletilmez ya da değiştirilmez. Kendi oluşturduğu paketleri tekrar yakalamamak için filtre `!impostor` koşulunu kullanır.

## Lisans

Eclipse Connection [MIT Lisansı](LICENSE) ile dağıtılır.

Kurulumda kullanılan [WinDivert](https://github.com/basil00/WinDivert) © basil00, LGPL-3.0 (veya GPL-2.0) lisanslıdır. Değiştirilmeden dağıtılır, lisans metni kurulum klasöründeki `WinDivert-LICENSE.txt` dosyasındadır.

## Teşekkürler

DPI atlatma teknikleri konusunda yol gösteren [GoodbyeDPI](https://github.com/ValdikSS/GoodbyeDPI), [GoodbyeDPI-Turkey](https://github.com/cagritaskn/GoodbyeDPI-Turkey) ve [zapret](https://github.com/bol-van/zapret) projelerine ve [WinDivert](https://github.com/basil00/WinDivert)'e teşekkürler. Eclipse Connection bu projelerden kod içermez.

## Sorumluluk reddi

Bu yazılım ağ trafiğini yalnızca senin bilgisayarında düzenler, hiçbir trafiği başka bir sunucuya yönlendirmez. Kullanımının bulunduğun ülkedeki yasalara ve hizmet sağlayıcının kullanım koşullarına uygunluğu kullanıcının sorumluluğundadır. Yazılım "olduğu gibi" sunulur, hiçbir garanti verilmez.
