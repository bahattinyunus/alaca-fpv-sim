# ALACA-FPV Mimari Rehberi & Ajan Kuralları

## 1. Modül İzolasyonu (Assembly Definitions)

Proje, 4 ayrı `.asmdef` (*Assembly Definition*) sınırıyla ayrılmıştır:

| Assembly | Bağımlılıklar | Sorumluluk |
| :--- | :--- | :--- |
| `Alaca.Core` | `Unity.InputSystem` | Ortak arayüzler (`IDamageable`, `IJammerSource`, `IThermalSignature`, `IWindField`), `ScriptableObject` olay kanalları, `InputReaderSO`, `JammerRegistry`, `EnvironmentRegistry`, `WindZoneField`, `WeatherOperationsController`, 50 Hz `TelemetryLogger` |
| `Alaca.FlightPhysics` | `Alaca.Core` | 6-DOF `DroneFlightController`, `PIDController`, `FlightModeManager`, `MotorMixer`, `BatterySimulator`, `Aerodynamics` (rüzgar + türbülans), `PropellerVisualController`, `DroneProfileSO`, `PIDPresetSO` |
| `Alaca.SensorsAndHUD` | `Alaca.Core`, URP, TextMeshPro | `ThermalURP.shader`, `AnalogStatic.shader`, `SensorPostProcessFeature`, `CameraSensorController`, `TelemetryBinder`, `FPV_OSDController` |
| `Alaca.TacticalAI` | `Alaca.Core` | `AIStateMachine` (`Patrol`/`Evade`/`Engage`), `ConvoyVehicleAI`, `JammerEmitter`, `RadarSensor`, `WarheadController` |
| `Alaca.Editor` | Tüm modüller + URP + AI Nav | Tek tıkla proje/sahne/prefab/URP/NavMesh kurucu (`AlacaProjectBuilder`) |
| `Alaca.Tests.EditMode` | Tüm modüller + NUnit | PID, MotorMixer, BatterySimulator, Aerodynamics/Wind, JammerRegistry ve Warhead hasar birim testleri |

> **Kesin Kural:** `FlightPhysics`, `SensorsAndHUD` ve `TacticalAI` birbirini **asla** doğrudan referans almaz. Tüm çapraz iletişim `Alaca.Core` olay kanalları ve `JammerRegistry` üzerinden yürür.

---

## 2. Unity Editor Kurulum Adımları (`Main_TacticalRange.unity`)

### Otomatik Kurulum (Önerilen)
Projeyi Unity 6 LTS (`6000.0.x+`) ile açtıktan sonra üst menüden:
- **Alaca > Build Complete Project (Assets + Prefabs + Scene)**

komutunu çalıştırın. `AlacaProjectBuilder` otomatik olarak URP Pipeline + `SensorPostProcessFeature`, tüm `ScriptableObject` kanalları ve 3 drone profili (`5-inch`, `7-inch`, `10-inch`), materyaller, prefablar, `NavMeshSurface` ve `Assets/_Project/Scenes/Main_TacticalRange.unity` sahnesini oluşturur.

### Manuel Kurulum Referansı
Projeyi elle kurmak isterseniz:

1. **ScriptableObject Varlıklarını Oluştur (`Assets/_Project/ScriptableObjects/`):**
   - `Create > Alaca > Input > Input Reader` -> `AlacaControls.inputactions` dosyasını bağla.
   - `Create > Alaca > Events > Flight Telemetry Channel`
   - `Create > Alaca > Events > Signal Strength Channel`
   - `Create > Alaca > Events > Camera Mode Channel`
   - `Create > Alaca > Events > Void Event Channel` (Failsafe için)
   - `Create > Alaca > Flight > PID Preset` ve `Drone Profile` (PID preset'i Drone Profile içine ata).
2. **URP Renderer Feature Bağlantısı:**
   - `ThermalURP.shader` ve `AnalogStatic.shader` için iki ayrı `Material` oluştur.
   - URP `UniversalRendererData` varlığına **Add Renderer Feature > SensorPostProcessFeature** ekle ve iki materyali ata.
3. **Drone Prefab Kurulumu:**
   - Boş bir GameObject'e `Rigidbody`, `BoxCollider`, `DroneFlightController` ve opsiyonel `WarheadController` ekle; `Tag = Player` yap.
   - Alt objeye FPV `Camera` + `CameraSensorController` + `TelemetryBinder` ekle.
4. **OSD & Telemetri:**
   - Sahneye `Canvas` + `FPV_OSDController` ve `TelemetryLogger` ekleyip olay kanallarını bağla.
5. **Taktiksel Hedef & EW:**
   - NavMesh bake edilmiş zemine `ConvoyVehicleAI` + `NavMeshAgent` + `RadarSensor` ve `JammerEmitter` objeleri yerleştir.

---

## 3. PID Ayar Notları (Başlangıç Profilleri)

| Profil | Kütle | Max İtki / Motor | Pitch/Roll P-I-D | Max Rate (deg/s) |
| :--- | :--- | :--- | :--- | :--- |
| **5-inch Freestyle** | `0.72 kg` | `12.5 N` | `0.018 / 0.004 / 0.0025` | `670` |
| **7-inch Long Range** | `1.35 kg` | `18.0 N` | `0.022 / 0.005 / 0.0032` | `480` |
| **10-inch Heavy Payload** | `2.80 kg` | `32.0 N` | `0.028 / 0.006 / 0.0040` | `320` |
