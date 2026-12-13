# 🦅 ALACA-FPV: Taktiksel FPV İHA & Elektronik Harp Simülasyonu

![Unity 6 LTS](https://img.shields.io/badge/Unity-6000.0.x%20LTS-000000?logo=unity&logoColor=white)
![Render Pipeline](https://img.shields.io/badge/Pipeline-URP-blue)
![Architecture](https://img.shields.io/badge/Architecture-Decoupled%203--Layer-brightgreen)
![License](https://img.shields.io/badge/License-MIT-yellow.svg)

**ALACA-FPV**, açık kaynaklı 6-DOF quadcopter uçuş fiziği, elektro-optik/termal sensör simülasyonu ve otonom tehdit yapay zekası modüllerinin tek bir **Unity 6 (URP)** mimarisinde birleştirilmesiyle geliştirilen taktiksel bir FPV drone simülasyonudur.

Proje; yoğun elektronik karıştırma (**Jamming**), GNSS/GPS aldatmacası (**Spoofing**) ve görüş kısıtlamalarının bulunduğu zorlu muharebe sahalarında; hedef tespiti, düşük irtifa manevra ve angajman senaryolarını gerçeğe en yakın telemetri ve fizik tepkileriyle simüle etmek amacıyla tasarlanmıştır.

---

## 🎯 Projenin Temel Amacı ve Vizyonu

Geleneksel oyun motoru simülasyonlarının aksine **ALACA-FPV**, birbirinden bağımsız üç çekirdeği gevşek bağlı (*decoupled*) bir arayüz (`Interface`) ve olay kanalı (`ScriptableObject Event Channel`) mimarisiyle birleştirir. Bu yapı sayesinde:

* **Modüler Değiştirilebilirlik:** Uçuş kontrolcüsü, kamera shader'ları veya yapay zeka algoritmaları birbirinin kodunu bozmadan güncellenebilir.
* **Gerçekçi Elektronik Harp (EW) Modeli:** Drone, sahadaki karıştırıcı (*Jammer*) kaynaklarına yaklaştıkça yalnızca ekranda parazit oluşmaz; kontrol gecikmesi (*latency*) artar, telemetri verileri bozulur ve failsafe senaryoları tetiklenir.
* **Ajan Destekli Geliştirme Uyumluluğu:** İsim alanları (`Namespace`), `Assembly Definition (.asmdef)` sınırları ve klasör hiyerarşisi keskin biçimde izole edildiği için çoklu yapay zeka ajanları (Google Antigravity / Cursor / Copilot) paralel olarak çakışmasız kod üretebilir.

---

## 🏗️ Sistem Mimarisi (3 Katmanlı Hibrit Yapı)

Sistem, üç ana modülün merkezdeki `Alaca.Core` çekirdeği üzerinden haberleşmesi prensibine dayanır. Alt modüller birbirine **doğrudan referans veremez** (`.asmdef` ile zorunlu kılınmıştır):

```text
                  ┌──────────────────────────────────────┐
                  │             Alaca.Core               │
                  │  (Interfaces, EventChannels, Input)  │
                  └──────┬───────────┬───────────┬───────┘
                         │           │           │
         ┌───────────────▼──┐   ┌────▼─────────┐   ┌──▼───────────────┐
         │  FlightPhysics   │   │ SensorsAndHUD│   │    TacticalAI    │
         │ (6-DOF & PID)    │   │ (FLIR & OSD) │   │ (Convoy & Radar) │
         └──────────────────┘   └──────────────┘   └──────────────────┘
```

### 1. Uçuş Fiziği & İtki Çekirdeği (`Alaca.FlightPhysics`)
* **6-DOF Aerodinamik Model:** Pervane itki eğrileri, hava direnci (*drag*), yer etkisi (*ground effect*) ve ani manevralarda oluşan pervane türbülansı (*propwash*) simülasyonu.
* **PID Kontrol Döngüleri:** Gerçek uçuş kontrolcüleri (Betaflight / INAV) referans alınarak tasarlanmış **Acro (Rate)**, **Angle (Stabilize)** ve **Horizon** uçuş modları.
* **Batarya & Güç Yönetimi:** LiPo hücre voltajı düşümü (*voltage sag*), yüksek gazda akım çekimi ve kritik voltaj uyarıları.
* **Girdi Soyutlaması:** Unity `New Input System` tabanlı `InputReaderSO`; ELRS/Crossfire radyo kumandaları (HID Joystick), Xbox/PS kontrolcüleri ve klavye ile tam uyumludur.

### 2. Sensör, Shader & Elektronik Harp Katmanı (`Alaca.SensorsAndHUD`)
* **Çok Spektrumlu Kamera Sistemi:**
  * **Standart EO (Elektro-Optik):** Geniş açılı (FOV 120°–150°) FPV kamerası.
  * **Termal (FLIR):** Isı imzasına duyarlı shader tabanlı **White-Hot** (Beyaz-Sıcak) ve **Black-Hot** (Siyah-Sıcak) görüntüleme modları.
  * **Gece Görüşü (NVG):** Düşük ışık amplifikasyonu ve fosfor yeşili gürültü filtresi.
* **Dinamik OSD (On-Screen Display):** Yapay ufuk çizgisi, pusula yönü, barometrik/lazer irtifa, yer hızı, batarya tüketimi (mAh) ve **LQ (Link Quality) / RSSI** göstergeleri.
* **Elektronik Harp (EW) Bozulma Efektleri:** `IJammerSource` arayüzüne sahip vericilerin menziline girildiğinde mesafe ve yönelim açısına bağlı olarak artan analog/dijital video paraziti, tarama çizgileri (*scanlines*), senkronizasyon kayması (*rolling shutter*) ve komut gecikmesi.

### 3. Taktiksel Sahne & Otonom Tehditler (`Alaca.TacticalAI`)
* **Konvoy ve Devriye Yapay Zekası:** `Unity NavMesh` üzerinde belirli rotaları takip eden, tehdit algıladığında dağılma veya hızlanma manevrası yapan zırhlı araç ve lojistik konvoyları.
* **Hava Savunma & Radar Kapsaması:** Görüş hattı (*Line-of-Sight*) ve radar kesit alanı (*RCS*) hesabı yapan erken uyarı ve nokta savunma sistemleri.
* **Fiziksel Hasar ve Harp Başlığı Modeli:** Çarpma hızı, vuruş açısı ve zırh delme katsayısına göre hesaplama yapan `IDamageable` arayüzü ve şarapnel etki alanı simülasyonu.

---

## 📂 Klasör ve İsim Alanı (Namespace) Düzeni

```text
alaca-fpv-sim/
├── Assets/
│   ├── _Project/
│   │   ├── Core/                   # Namespace: Alaca.Core (Alaca.Core.asmdef)
│   │   │   ├── Interfaces/         # IDamageable, IJammerSource, IThermalSignature
│   │   │   ├── Events/             # ScriptableObject tabanlı EventChannel sınıfları
│   │   │   ├── Input/              # InputReaderSO ve AlacaControls.inputactions
│   │   │   └── Telemetry/          # 50 Hz CSV/JSON telemetri kaydedici
│   │   ├── FlightPhysics/          # Namespace: Alaca.FlightPhysics (Alaca.FlightPhysics.asmdef)
│   │   │   ├── Controllers/        # PIDController, FlightModeManager, DroneFlightController
│   │   │   ├── Propulsion/         # MotorMixer, BatterySimulator, Aerodynamics
│   │   │   └── Data/               # DroneProfileSO, PIDPresetSO
│   │   ├── SensorsAndHUD/          # Namespace: Alaca.SensorsAndHUD (Alaca.SensorsAndHUD.asmdef)
│   │   │   ├── Shaders/            # ThermalURP.shader, AnalogStatic.shader
│   │   │   ├── Rendering/          # SensorPostProcessFeature (URP ScriptableRendererFeature)
│   │   │   └── UI/                 # FPV_OSDController, TelemetryBinder, CameraSensorController
│   │   ├── TacticalAI/             # Namespace: Alaca.TacticalAI (Alaca.TacticalAI.asmdef)
│   │   │   ├── StateMachines/      # AIStateMachine, PatrolState, EvadeState, EngageState, ConvoyVehicleAI
│   │   │   ├── EW/                 # JammerEmitter, RadarSensor
│   │   │   └── Combat/             # WarheadController
│   │   ├── Models/                 # 3D OBJ varlıkları (ALACA-5X gövde, pervane, zırhlı APC, Jammer, sığınak)
│   │   ├── Textures/               # Prosedürel PBR albedo dokuları (karbon, kamuflaj, arazi, asfalt, helipad)
│   │   ├── Audio/                  # FPV motor, EW analog parazit, harp başlığı patlama ve düşük batarya WAV sesleri
│   │   ├── Editor/                 # Tek tıkla sahne/URP/prefab/NavMesh kuran AlacaProjectBuilder
│   │   ├── Tests/                  # EditMode NUnit birim testleri (PID, Mikser, Batarya, Rüzgar, EW, Hasar)
│   │   ├── ScriptableObjects/      # Drone profilleri, PID presetleri, olay kanalı assetleri
│   │   ├── Prefabs/                # Modüler drone, hedef araç ve jammer prefabları
│   │   └── Scenes/                 # Test poligonu ve operasyon sahneleri
│   └── ThirdParty/                 # Harici açık kaynak kodlar (Assembly Definition ile izole)
├── Docs/                           # Mimari şemalar, PID ayar notları ve ajan kuralları
├── Packages/                       # Unity paket bağımlılıkları (URP, InputSystem, AI Navigation)
├── ProjectSettings/                # Unity 6 LTS proje yapılandırması
├── LICENSE
└── README.md
```

---

## 🚀 Kurulum ve Çalıştırma

### Sistem Gereksinimleri
* **Oyun Motoru:** Unity `6000.0.x` (Unity 6 LTS) — Universal Render Pipeline (URP)
* **IDE / Ajan Ortamı:** Google Antigravity, JetBrains Rider veya VS Code (C# Dev Kit ile)
* **İşletim Sistemi:** Windows 10/11 (DX12) veya Linux (Vulkan)
* **Donanım (Önerilen):** En az 8 GB VRAM'e sahip GPU (Termal ve post-processing shader katmanları için)

### Adım Adım Kurulum

1. Depoyu yerel makinenize klonlayın:
   ```bash
   git clone https://github.com/bahattinyunus/alaca-fpv-sim.git
   cd alaca-fpv-sim
   ```
2. **Unity Hub** uygulamasını açın ve **Add project from disk** seçeneği ile klonladığınız klasörü seçin.
3. Unity Editor ilk açılışta `Packages/manifest.json` içerisindeki **URP**, **New Input System** ve **AI Navigation** paketlerini otomatik olarak indirecektir.
4. Unity Editor açıldığında üst menüden **Alaca > Build Complete Project (Assets + Prefabs + Scene)** seçeneğine tıklayarak tüm `ScriptableObject`, URP Renderer Feature, materyal, prefab, NavMesh ve `Assets/_Project/Scenes/Main_TacticalRange.unity` sahnesini tek tıkla oluşturun ve **Play** butonuna basın.

---

## 🎮 Kontroller ve Kumanda Eşlemesi (Mode 2)

Gerçek FPV kumandalarınızı USB üzerinden bağlayarak doğrudan **Mode 2** standardında uçuş yapabilirsiniz. Kumanda bağlı değilse klavye kontrolleri otomatik devreye girer:

| Kontrol Ekseni / Eylem | Radyo Kumanda (Mode 2) | Klavye Kısayolu | Açıklama |
| :--- | :--- | :--- | :--- |
| **Gaz (Throttle)** | Sol Stick (Dikey) | `W` / `S` | Motor devrini ve dikey itkiyi kontrol eder |
| **Sapma (Yaw)** | Sol Stick (Yatay) | `A` / `D` | Drone'u dikey eksende (Y) döndürür |
| **Yunuslama (Pitch)** | Sağ Stick (Dikey) | `Yukarı` / `Aşağı Ok` | Burun aşağı/yukarı eğimini kontrol eder |
| **Yatış (Roll)** | Sağ Stick (Yatay) | `Sol` / `Sağ Ok` | Sağa/sola yatış açısını kontrol eder |
| **Uçuş Modu Değiştir** | Aux 1 (3 Konumlu Switch) | `1` / `2` / `3` | Acro / Angle / Horizon geçişi |
| **Sensör / Kamera Modu** | Aux 2 Switch | `C` | EO (Normal) / Termal (FLIR) / Gece Görüşü |
| **Arm / Disarm** | Arm Switch | `Space` | Motorları aktif eder veya acil durdurur |
| **OSD Bilgilerini Gizle** | Aux 3 Switch | `H` | Ekrandaki telemetri katmanını açar/kapatır |
| **Hızlı Sıfırlama (Reset)** | Momentary Button | `R` | Drone'u başlangıç noktasına konumlandırır |
| **Hava Durumu / Gece Ops** | Aux 4 Switch | `F` | ClearDay / OvercastWindy / HeavyFog / NightOps / Storm geçişi |

---

## 📊 Telemetri ve Veri Kaydı (Telemetry Logging)

Uçuş testleri ve PID ayarlamaları sırasında analiz yapılabilmesi için simülasyon arka planda **CSV** veya **JSON** formatında telemetri kaydı alabilir:

* **Örnekleme Hızı:** `50 Hz` (Her `20 ms`'de bir veri kaydı)
* **Kaydedilen Parametreler:** Zaman damgası, 3 eksen ivmeölçer/jiroskop verisi, PID hata payları, batarya voltajı & mAh tüketimi, anlık RSSI/LQ değeri ve Jammer sinyal gücü.
* **Çıktı Dizini:** `Application.persistentDataPath/TelemetryLogs/`

---

## 🛠️ Geliştirme Yol Haritası (Roadmap)

- [x] **Faz 1 — Çekirdek Mimari:** `Alaca.Core` arayüzlerinin (`IDamageable`, `IJammerSource`, `IThermalSignature`), `InputReaderSO` ve `ScriptableObject` olay kanallarının oluşturulması.
- [x] **Faz 2 — Uçuş Fiziği Çekirdeği:** 6-DOF quadcopter fiziğinin `Alaca.FlightPhysics` altına kurulması, PID kontrol döngüleri (Acro/Angle/Horizon), motor mikseri ve batarya/aerodinamik simülasyonu.
- [x] **Faz 3 — Sensör ve EW Shaderları:** URP `ScriptableRendererFeature` olarak Termal (FLIR White-Hot/Black-Hot), NVG ve EW analog parazit shader'ları ile dinamik OSD katmanının eklenmesi.
- [x] **Faz 4 — Taktiksel AI & EW Sistemleri:** NavMesh konvoy durum makinesi (`Patrol`/`Evade`/`Engage`), Jammer vericisi, RCS/LoS tabanlı radar sensörü ve harp başlığı hasar modelinin yazılması.
- [x] **Faz 5 — Sahne, Prefab & 3D Varlık Entegrasyonu:** `Alaca.Editor` altında tek tıkla URP pipeline, `SensorPostProcessFeature`, 3 drone profili/PID preset'i, prefablar, NavMesh ve `Main_TacticalRange.unity` sahnesini kuran `AlacaProjectBuilder` ve EditMode birim testlerinin eklenmesi.
- [x] **Faz 6 — Rüzgar Tüneli & Hava Durumu:** `IWindField`, `EnvironmentRegistry`, irtifa katmanlı `WindZoneField`, dinamik sis/gece operasyonu yöneten `WeatherOperationsController`, aerodinamik rüzgar/türbülans entegrasyonu ve OSD hava durumu göstergesinin eklenmesi.

---

## 🤝 Katkıda Bulunma (Contributing)

Açık kaynak katkılarınız projeyi büyütür! Katkıda bulunurken mimari bütünlüğü korumak için lütfen şu kurallara uyun:

1. Modüller arası doğrudan referans (`Alaca.FlightPhysics` içinde `Alaca.TacticalAI` çağırmak gibi) **kesinlikle kullanmayın**; iletişimi `Alaca.Core` üzerindeki arayüz ve olay kanalları üzerinden kurun.
2. Yeni özellikler için `feature/ozellik-adi` formatında dal (*branch*) açın.
3. Harici açık kaynak kod ekliyorsanız mutlaka `Assets/ThirdParty/` altına koyun ve kendi `.asmdef` (*Assembly Definition*) dosyasını oluşturun.

Detaylı mimari rehber ve ajan kuralları için [Docs/ARCHITECTURE.md](Docs/ARCHITECTURE.md) dosyasına göz atın.

---

## 📄 Lisans

Bu proje **MIT Lisansı** ile lisanslanmıştır. Detaylar için [LICENSE](LICENSE) dosyasına göz atabilirsiniz. Projede kullanılan üçüncü taraf açık kaynak bileşenlerin orijinal lisansları ilgili `Assets/ThirdParty/` klasörlerinde korunmaktadır.

<!-- ARAT-DYNAMICS-BRAND -->
<div align="center">

<h3>🦅 ALACA-FPV: Taktiksel FPV İHA &amp; Elektronik Harp Simülasyonu — SİSTEM TASARIMI</h3>

<p>
  <i>Disiplinler arası sistem düşüncesi ve ileri teknoloji odağında geliştirilen proje.</i>
</p>

<p>
  <a href="https://github.com/ARAT-DYNAMICS">
    <img src="https://img.shields.io/badge/ARAT_DYNAMICS-ENGINEERING-0B1F3A?style=for-the-badge" alt="Arat Dynamics Engineering" />
  </a>
  <a href="https://github.com/bahattinyunus/alaca-fpv-sim#readme">
    <img src="https://img.shields.io/badge/PROJECT%20FOCUS-S%C4%B0STEM%20TASARIMI-C8102E?style=for-the-badge" alt="PROJECT FOCUS: SİSTEM TASARIMI" />
  </a>
  <a href="LICENSE">
    <img src="https://img.shields.io/badge/OPEN_SOURCE-ARAT_DYNAMICS-1E293B?style=for-the-badge" alt="Open source by Arat Dynamics" />
  </a>
</p>

<p>
  <strong>Building What Comes Next</strong><br/>
  <sub>Tasarım &amp; Mühendislik: <a href="https://github.com/ARAT-DYNAMICS"><strong>Arat Dynamics</strong></a> &nbsp;·&nbsp; <a href="https://github.com/bahattinyunus"><strong>Bahattin Yunus ÇETİN</strong></a></sub>
</p>

<p>
  <sub><a href="https://github.com/bahattinyunus/alaca-fpv-sim#readme">↑ Başa Dön</a></sub>
</p>

</div>
<!-- /ARAT-DYNAMICS-BRAND -->
