import { useRef, useState } from 'react'
import {
  Alert, Box, Button, Card, CardContent, Chip, CircularProgress, Divider, Link, List, ListItem, ListItemText, Paper,
  Stack, TextField, Typography,
} from '@mui/material'
import AttachFileIcon from '@mui/icons-material/AttachFile'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link as RouterLink, useLocation, useParams } from 'react-router'
import { sikayetApi } from '../api/sikayetler'
import type { EkDto, SikayetDetayDto } from '../api/tipler'
import { DurumEtiketi } from '../bilesenler/DurumEtiketi'
import { hareketAdlari, oncelikAdlari, tarih } from '../ortak/etiketler'
import { EK_EN_FAZLA_SAYI, ekHatasi, mesajMetni } from '../ortak/kurallar'
import { hataMesaji } from '../ortak/sunucuHatalari'

// Sikayet detayi: durum, metin, otomatik cozum cevabi, mesajlasma, ekler, gecmis. Sayfa acilinca guncel hali yuklenir.
export function SikayetDetaySayfasi() {
  const { id } = useParams() as { id: string }
  const yeni = (useLocation().state as { yeni?: boolean } | null)?.yeni ?? false
  const sorgu = useQuery({ queryKey: ['sikayet', id], queryFn: () => sikayetApi.detay(id) })

  if (sorgu.isPending) return <Box sx={{ display: 'flex', justifyContent: 'center' }}><CircularProgress aria-label="Yükleniyor" /></Box>
  if (sorgu.isError) return <Alert severity="error">{hataMesaji(sorgu.error)}</Alert>
  const s = sorgu.data

  return (
    <Stack spacing={2}>
      <Link component={RouterLink} to="/sikayetler">← Şikayetlerim</Link>
      {yeni && <Alert severity="success">Şikayetiniz alındı. İsterseniz aşağıdan dosya ekleyebilirsiniz.</Alert>}
      <Stack direction="row" spacing={1} useFlexGap sx={{ alignItems: 'center', flexWrap: 'wrap' }}>
        <Typography variant="h5" component="h1" sx={{ flexGrow: 1 }}>{s.baslik}</Typography>
        {s.oncelik === 'Yuksek' && <Chip size="small" color="error" variant="outlined" label={`${oncelikAdlari[s.oncelik]} öncelik`} />}
        <DurumEtiketi durum={s.durum} />
      </Stack>
      <Typography variant="body2" color="text.secondary">
        {tarih(s.olusturmaZamani)}{s.departmanAdi ? ` · ${s.departmanAdi}` : ''}{s.cozumZamani ? ` · Çözüm: ${tarih(s.cozumZamani)}` : ''}
      </Typography>
      <Paper variant="outlined" sx={{ p: 2, whiteSpace: 'pre-wrap' }}>{s.metin}</Paper>

      {s.durum === 'OtoCozumBekliyor' && s.otoCozumMetni && <OtoCozum sikayet={s} />}
      <Mesajlar sikayet={s} />
      <Ekler sikayet={s} />
      <Gecmis sikayet={s} />
    </Stack>
  )
}

// Sikayet degisince detay ve liste tazelenir.
function useTazele(id: string) {
  const sorgular = useQueryClient()
  return () => Promise.all([
    sorgular.invalidateQueries({ queryKey: ['sikayet', id] }),
    sorgular.invalidateQueries({ queryKey: ['sikayetler'] }),
  ])
}

function OtoCozum({ sikayet }: { sikayet: SikayetDetayDto }) {
  const tazele = useTazele(sikayet.id)
  const cevap = useMutation({ mutationFn: (cozdu: boolean) => sikayetApi.otoCozumCevapla(sikayet.id, cozdu), onSuccess: tazele })
  return (
    <Card variant="outlined" sx={{ borderColor: 'warning.main' }}>
      <CardContent>
        <Stack spacing={1.5}>
          <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>Önerilen çözüm</Typography>
          <Typography sx={{ whiteSpace: 'pre-wrap' }}>{sikayet.otoCozumMetni}</Typography>
          <Typography variant="body2" color="text.secondary">
            Sorununuz çözüldü mü? "Çözmedi" derseniz şikayetiniz hemen ilgili departmana iletilir. 3 gün içinde cevap
            vermezseniz de departmana iletilir.
          </Typography>
          {cevap.isError && <Alert severity="error">{hataMesaji(cevap.error)}</Alert>}
          <Stack direction="row" spacing={1}>
            <Button variant="contained" color="success" disabled={cevap.isPending} onClick={() => cevap.mutate(true)}>Çözdü</Button>
            <Button variant="outlined" disabled={cevap.isPending} onClick={() => cevap.mutate(false)}>Çözmedi</Button>
          </Stack>
        </Stack>
      </CardContent>
    </Card>
  )
}

function Mesajlar({ sikayet }: { sikayet: SikayetDetayDto }) {
  const tazele = useTazele(sikayet.id)
  const [metin, setMetin] = useState('')
  const [hata, setHata] = useState<string | null>(null)
  const gonder = useMutation({
    mutationFn: (m: string) => sikayetApi.mesajYaz(sikayet.id, m),
    onSuccess: async () => { setMetin(''); await tazele() },
    onError: (e) => setHata(hataMesaji(e)),
  })
  // Departmana ulasmamis sikayete (otomatik cozum bekleyen) ve cozulmuse mesaj yazilamaz (sunucu kurali ayni).
  const yazilabilir = sikayet.durum === 'Departmanda' || sikayet.durum === 'Yonlendirilmemis'

  function yolla() {
    const sonuc = mesajMetni.safeParse(metin)
    if (!sonuc.success) { setHata(sonuc.error.issues[0].message); return }
    setHata(null)
    gonder.mutate(sonuc.data)
  }

  return (
    <Stack spacing={1}>
      <Typography variant="h6" component="h2">Mesajlar</Typography>
      {sikayet.mesajlar.length === 0 && <Typography color="text.secondary">Henüz mesaj yok.</Typography>}
      {sikayet.mesajlar.map((m) => (
        <Paper key={m.id} variant="outlined" sx={{
          p: 1.5, maxWidth: '85%', alignSelf: m.vatandastanMi ? 'flex-end' : 'flex-start',
          bgcolor: m.nihaiCozumMu ? 'success.main' : m.vatandastanMi ? 'action.selected' : 'background.paper',
          color: m.nihaiCozumMu ? 'success.contrastText' : 'text.primary',
        }}>
          <Typography variant="caption" sx={{ opacity: 0.8 }}>
            {m.nihaiCozumMu ? 'Nihai çözüm' : m.vatandastanMi ? 'Siz' : 'Yetkili'} · {tarih(m.zaman)}
          </Typography>
          <Typography sx={{ whiteSpace: 'pre-wrap' }}>{m.metin}</Typography>
        </Paper>
      ))}
      {yazilabilir && (
        <Stack spacing={1}>
          <TextField label="Mesajınız" multiline minRows={2} value={metin} onChange={(e) => setMetin(e.target.value)}
            error={Boolean(hata)} helperText={hata} disabled={gonder.isPending} />
          <Button variant="contained" sx={{ alignSelf: 'flex-end' }} onClick={yolla} disabled={gonder.isPending}>Gönder</Button>
        </Stack>
      )}
    </Stack>
  )
}

function Ekler({ sikayet }: { sikayet: SikayetDetayDto }) {
  const tazele = useTazele(sikayet.id)
  const secici = useRef<HTMLInputElement>(null)
  const [hata, setHata] = useState<string | null>(null)
  const yukle = useMutation({
    mutationFn: (dosya: File) => sikayetApi.ekYukle(sikayet.id, dosya),
    onSuccess: tazele,
    onError: (e) => setHata(hataMesaji(e)),
  })
  const eklenebilir = sikayet.durum !== 'Cozuldu' && sikayet.ekler.length < EK_EN_FAZLA_SAYI

  function sec(dosya: File | undefined) {
    if (secici.current) secici.current.value = ''   // ayni dosya tekrar secilebilsin
    if (!dosya) return
    const sorun = ekHatasi(dosya)
    setHata(sorun)
    if (!sorun) yukle.mutate(dosya)
  }

  // Ek, oturum anahtariyla indirilir (duz baglanti anahtar tasiyamaz); tarayiciya dosya olarak verilir.
  async function indir(ek: EkDto) {
    try {
      const blob = await sikayetApi.ekIndir(sikayet.id, ek.id)
      const adres = URL.createObjectURL(blob)
      const a = document.createElement('a')
      a.href = adres
      a.download = ek.dosyaAdi
      a.click()
      URL.revokeObjectURL(adres)
    } catch (e) {
      setHata(hataMesaji(e))
    }
  }

  return (
    <Stack spacing={1}>
      <Typography variant="h6" component="h2">Ekler</Typography>
      {sikayet.ekler.length === 0 && <Typography color="text.secondary">Ek yok.</Typography>}
      <List dense disablePadding>
        {sikayet.ekler.map((ek) => (
          <ListItem key={ek.id} disableGutters secondaryAction={<Button size="small" onClick={() => indir(ek)}>İndir</Button>}>
            <AttachFileIcon fontSize="small" sx={{ mr: 1 }} />
            <ListItemText primary={ek.dosyaAdi} secondary={`${(ek.boyut / 1024).toFixed(0)} KB`} />
          </ListItem>
        ))}
      </List>
      {hata && <Alert severity="error">{hata}</Alert>}
      {eklenebilir && (
        <>
          <input ref={secici} type="file" hidden accept="image/jpeg,image/png,image/webp,application/pdf"
            data-testid="ek-secici" onChange={(e) => sec(e.target.files?.[0])} />
          <Button variant="outlined" sx={{ alignSelf: 'flex-start' }} disabled={yukle.isPending} onClick={() => secici.current?.click()}>
            {yukle.isPending ? 'Yükleniyor…' : `Dosya ekle (${sikayet.ekler.length}/${EK_EN_FAZLA_SAYI})`}
          </Button>
          <Typography variant="caption" color="text.secondary">Resim (JPEG, PNG, WebP) ya da PDF, en çok 5 MB.</Typography>
        </>
      )}
    </Stack>
  )
}

function Gecmis({ sikayet }: { sikayet: SikayetDetayDto }) {
  return (
    <Stack spacing={1}>
      <Divider />
      <Typography variant="h6" component="h2">Geçmiş</Typography>
      <List dense disablePadding>
        {sikayet.hareketler.map((h, i) => (
          <ListItem key={i} disableGutters>
            <ListItemText primary={hareketAdlari[h.tur] ?? h.tur} secondary={tarih(h.zaman)} />
          </ListItem>
        ))}
      </List>
    </Stack>
  )
}
