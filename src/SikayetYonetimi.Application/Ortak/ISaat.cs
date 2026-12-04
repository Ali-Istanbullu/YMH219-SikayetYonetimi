namespace SikayetYonetimi.Application.Ortak;

// Simdiki zaman (UTC). Testlerde sabit saat verilir; "3 gun", "90 gun", "24 saat" kurallari boylece test edilir.
public interface ISaat
{
    DateTimeOffset Simdi { get; }
}
