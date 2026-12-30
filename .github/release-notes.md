## Eclipse Connection 1.4.0

**English** · [Türkçe](#türkçe) · [Español](#español)

### Setup and updates

- **One Setup program.** `EclipseConnection-Setup-1.4.0.exe` replaces the zip and `Kur.bat`. The WinDivert driver is inside, so nothing else is downloaded unless .NET Framework is missing.
- **Updating is running the new Setup.** It finds the installed version, removes it, installs the new one and keeps your settings, programs, network profiles, service mode and startup option. If something goes wrong, the old version is put back.
- **A real uninstaller.** `Uninstaller.exe` is in the program folder and in **Installed apps**. It can keep your settings if you want.

### Fixed

- **New Discord versions:** Discord moved to a new folder layout and runs voice and video in a separate program (`discord_media.exe`). Earlier versions of this app did not cover that program or the new updater. All parts of Discord are covered now, and your existing program list is updated by itself.
- **Error 1275:** newer Windows 11 versions can refuse WinDivert because of a new driver policy. The app can't lift that, but it now names the cause, and the connection report shows the state of the policy. See the README for details.
- zapret's new `winws2.exe` is recognized as a conflicting tool.

### New

- **Name Mask:** hides only the site name, between decoys that carry a false name. The rest of the request stays whole.
- **Reverse Wrap:** wrapped pieces with the second half sent first.
- Both can be used in the **Custom** method, and **Deep scan** now tries 78 settings.

### How it was tested

With automatic tests: installing, updating from 1.3.1, repairing, rolling back and removing in a separate test folder, and the new methods against six kinds of filters on a simulated network. The two new methods have not been measured on a real line yet, so they come after the proven ones in every recommended order. If something doesn't work, please open an issue with a connection report.

**Install or update:** run `EclipseConnection-Setup-1.4.0.exe`. Windows may show "Windows protected your PC" because the file has no paid signature: choose **More info → Run anyway**.

---

### Türkçe

**Kurulum ve güncelleme**

- **Tek Setup programı.** Zip ve `Kur.bat` yerine artık `EclipseConnection-Setup-1.4.0.exe` var. WinDivert sürücüsü içinde geliyor; .NET Framework eksik değilse başka bir şey indirilmiyor.
- **Güncellemek için yeni Setup'ı çalıştırman yeterli.** Kurulu sürümü bulup kaldırıyor, yenisini kuruyor; ayarların, programların, ağ profillerin, servis modun ve başlangıç seçeneğin korunuyor. Bir şey ters giderse eski sürüm geri konuyor.
- **Gerçek bir kaldırıcı.** `Uninstaller.exe`, program klasöründe ve **Yüklü uygulamalar** listesinde. İstersen ayarlarını saklıyor.

**Düzeltilenler**

- **Yeni Discord sürümleri:** Discord yeni bir klasör düzenine geçti, ses ve görüntüyü ayrı bir programda (`discord_media.exe`) çalıştırıyor. Bu uygulamanın önceki sürümleri o programı ve yeni güncelleyiciyi kapsamıyordu. Artık Discord'un tüm parçaları kapsanıyor, mevcut program listen de kendiliğinden güncelleniyor.
- **Hata 1275:** yeni Windows 11 sürümleri, yeni bir sürücü politikası yüzünden WinDivert'i reddedebiliyor. Uygulama bunu kaldıramaz ama artık nedeni söylüyor, bağlantı raporu da politikanın durumunu gösteriyor. Ayrıntılar README'de.
- zapret'in yeni `winws2.exe` programı çakışan araç olarak tanınıyor.

**Yenilikler**

- **Ad Maskesi:** yalnızca site adını, yanlış ad taşıyan sahte paketlerin arasında gizler. İsteğin geri kalanı bütün gider.
- **Ters Sarma:** sarmalı parçalar, ikinci yarı önce gönderilir.
- İkisi de **Özel** yöntemde kullanılabiliyor, **Derin tarama** artık 78 ayar deniyor.

**Nasıl denendi?**

Otomatik testlerle: kurulum, 1.3.1'den güncelleme, onarma, geri alma ve kaldırma ayrı bir test klasöründe; yeni yöntemler sanal ağda altı tür filtreye karşı. İki yeni yöntem henüz gerçek bir hatta ölçülmedi, bu yüzden her öneri sırasında kendini kanıtlamış yöntemlerden sonra geliyorlar. Bir şey çalışmazsa lütfen bağlantı raporuyla birlikte bildir.

**Kurulum veya güncelleme:** `EclipseConnection-Setup-1.4.0.exe` dosyasını çalıştır. Dosyanın ücretli imzası olmadığı için Windows "Windows kişisel bilgisayarınızı korudu" diyebilir: **Ek bilgi → Yine de çalıştır**'ı seç.

---

### Español

**Instalación y actualizaciones**

- **Un solo programa Setup.** `EclipseConnection-Setup-1.4.0.exe` sustituye al zip y a `Kur.bat`. El controlador WinDivert va dentro, así que no se descarga nada más salvo que falte .NET Framework.
- **Para actualizar basta con ejecutar el nuevo Setup.** Encuentra la versión instalada, la elimina, instala la nueva y conserva tus ajustes, programas, perfiles por red, el modo de servicio y la opción de inicio. Si algo sale mal, se restaura la versión anterior.
- **Un desinstalador de verdad.** `Uninstaller.exe` está en la carpeta del programa y en **Aplicaciones instaladas**. Puede conservar tus ajustes si quieres.

**Corregido**

- **Versiones nuevas de Discord:** Discord cambió su estructura de carpetas y ejecuta la voz y el vídeo en un programa aparte (`discord_media.exe`). Las versiones anteriores de esta aplicación no cubrían ese programa ni el nuevo actualizador. Ahora se cubren todas las partes de Discord y tu lista de programas se actualiza sola.
- **Error 1275:** las versiones recientes de Windows 11 pueden rechazar WinDivert por una nueva directiva de controladores. La aplicación no puede quitarla, pero ahora indica la causa y el informe de conexión muestra el estado de la directiva. Más detalles en el README.
- El nuevo `winws2.exe` de zapret se reconoce como herramienta en conflicto.

**Novedades**

- **Máscara de nombre:** oculta solo el nombre del sitio entre señuelos con un nombre falso. El resto de la petición va entero.
- **Envoltura inversa:** fragmentos envueltos con la segunda mitad por delante.
- Ambas se pueden usar en el método **Personalizado**, y el **Análisis a fondo** prueba ahora 78 ajustes.

**Cómo se probó**

Con pruebas automáticas: instalación, actualización desde 1.3.1, reparación, vuelta atrás y desinstalación en una carpeta de pruebas aparte, y los métodos nuevos contra seis tipos de filtro en una red simulada. Los dos métodos nuevos aún no se han medido en una línea real, por eso van detrás de los ya probados en todos los órdenes recomendados. Si algo no funciona, abre una incidencia con un informe de conexión.

**Instalar o actualizar:** ejecuta `EclipseConnection-Setup-1.4.0.exe`. Windows puede mostrar "Windows protegió su PC" porque el archivo no tiene firma de pago: elige **Más información → Ejecutar de todas formas**.
