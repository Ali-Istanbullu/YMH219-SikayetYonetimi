namespace SikayetYonetimi.Domain.Ortak;

// Beklenen is kurali ihlali: "cozulmus sikayete mesaj yazilamaz", "en fazla 3 ek" gibi.
// Mesaj kullaniciya aynen gosterilebilir (Turkce, ne yapilacagini soyler). API bunu 400/409 cevabina cevirir.
// Kod hatalari (bug) bu turle SARILMAZ.
public sealed class DomainHatasi(string mesaj) : Exception(mesaj);
