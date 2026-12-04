using MediatR;
using SikayetYonetimi.Contracts.Sikayetler;

namespace SikayetYonetimi.Application.Sikayetler;

// Vatandas kendi acik sikayetine dosya ekler (resim/PDF, 5 MB, en fazla 3). Boyut istemcinin bildirdigi degil,
// gercekten okunan bayt sayisidir.
public sealed record EkYukleKomutu(Guid SikayetId, string DosyaAdi, Stream Icerik) : IRequest<EkDto>;
