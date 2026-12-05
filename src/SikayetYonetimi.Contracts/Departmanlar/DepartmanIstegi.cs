namespace SikayetYonetimi.Contracts.Departmanlar;

// Admin'in departman ekleme / duzenleme istegi.
public sealed record DepartmanIstegi(string Ad, bool Aktif = true);
