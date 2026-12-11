# ThirdParty Açık Kaynak Paketler

Bu dizin, dışarıdan entegre edilen açık kaynaklı Unity paketlerini ve kodlarını izole etmek için ayrılmıştır.

## Kurallar
1. Her üçüncü taraf paket kendi alt klasöründe (`Assets/ThirdParty/<PaketAdi>/`) saklanmalıdır.
2. Her paketin kendi `.asmdef` (*Assembly Definition*) dosyası olmalıdır.
3. Orijinal `LICENSE` dosyası mutlaka paket klasörü içinde korunmalıdır.
4. `Assets/_Project/` altındaki modüller, harici kütüphanelerle doğrudan sıkı bağ kurmak yerine `Alaca.Core` arayüzleri üzerinden adaptör deseniyle bağlanmalıdır.
