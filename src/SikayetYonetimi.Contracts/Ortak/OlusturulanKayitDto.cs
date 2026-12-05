namespace SikayetYonetimi.Contracts.Ortak;

// Yeni kayit olusturan isteklerin cevabi (201 Created; Location basliginda kaydin adresi de var).
public sealed record OlusturulanKayitDto(Guid Id);
