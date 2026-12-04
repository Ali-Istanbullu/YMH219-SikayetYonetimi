using MediatR;
using SikayetYonetimi.Contracts.YapayZeka;

namespace SikayetYonetimi.Application.Sikayetler;

// Vatandas: sikayet metnini yapay zekaya gonder (1 hak). Sonuc saklanir, AnalizId ile sikayet olusturulur.
public sealed record SikayetAnalizEtKomutu(string Metin) : IRequest<AnalizSonucuDto>;
