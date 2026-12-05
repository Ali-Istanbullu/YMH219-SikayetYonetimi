// Mailpit'in HTTP API'si: API'nin gonderdigi mailleri okur (e-posta dogrulama baglantisi).
const MAILPIT = process.env.MAILPIT_ADRESI ?? 'http://localhost:8025'

export async function baglantiBekle(alici: string, konuParcasi: string): Promise<string> {
  for (let deneme = 0; deneme < 50; deneme++) {
    const liste = await (await fetch(`${MAILPIT}/api/v1/search?query=${encodeURIComponent(`to:${alici}`)}`)).json() as
      { messages: { ID: string; Subject: string }[] }
    const mesaj = liste.messages.find((m) => m.Subject.includes(konuParcasi))
    if (mesaj) {
      const tam = await (await fetch(`${MAILPIT}/api/v1/message/${mesaj.ID}`)).json() as { Text: string }
      const eslesme = tam.Text.match(/https?:\/\/\S+/)
      if (!eslesme) throw new Error('Mailde bağlantı yok')
      return eslesme[0]
    }
    await new Promise((r) => setTimeout(r, 200))
  }
  throw new Error(`${alici} adresine '${konuParcasi}' konulu mail gelmedi`)
}
