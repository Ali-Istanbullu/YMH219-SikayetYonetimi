import { Alert, Box, Button, Card, CardActionArea, CardContent, Chip, CircularProgress, MenuItem, Pagination, Stack, TextField, Typography } from '@mui/material'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { Link as RouterLink, useSearchParams } from 'react-router'
import { SAYFA_BOYUTU, sikayetApi } from '../api/sikayetler'
import type { SikayetDurumu } from '../api/tipler'
import { DurumEtiketi } from '../bilesenler/DurumEtiketi'
import { durumAdlari, tarih } from '../ortak/etiketler'
import { hataMesaji } from '../ortak/sunucuHatalari'

// Vatandasin sikayetleri (yeniden eskiye). Durum "sayfa acilinca" guncellenir (Ali karari: canli degil).
// Sayfa ve filtre adreste: geri tusu ve yenileme ayni listeyi gosterir.
export function SikayetlerimSayfasi() {
  const [parametreler, setParametreler] = useSearchParams()
  const sayfa = Math.max(1, Number(parametreler.get('sayfa')) || 1)
  const durum = (parametreler.get('durum') as SikayetDurumu | null) ?? null

  const sorgu = useQuery({
    queryKey: ['sikayetler', sayfa, durum],
    queryFn: () => sikayetApi.listele(sayfa, durum),
    placeholderData: keepPreviousData,
  })

  function degistir(yeni: { sayfa?: number; durum?: string }) {
    const p = new URLSearchParams(parametreler)
    if (yeni.durum !== undefined) {
      if (yeni.durum) p.set('durum', yeni.durum); else p.delete('durum')
      p.delete('sayfa')
    }
    if (yeni.sayfa !== undefined) p.set('sayfa', String(yeni.sayfa))
    setParametreler(p)
  }

  const sayfaSayisi = sorgu.data ? Math.max(1, Math.ceil(sorgu.data.toplam / SAYFA_BOYUTU)) : 1

  return (
    <Stack spacing={2}>
      <Stack direction="row" spacing={2} sx={{ alignItems: 'center' }}>
        <Typography variant="h5" component="h1" sx={{ flexGrow: 1 }}>Şikayetlerim</Typography>
        <TextField select size="small" label="Durum" value={durum ?? ''} onChange={(e) => degistir({ durum: e.target.value })} sx={{ minWidth: 180 }}
          slotProps={{ select: { displayEmpty: true }, inputLabel: { shrink: true } }}>
          <MenuItem value="">Hepsi</MenuItem>
          {Object.entries(durumAdlari).map(([deger, ad]) => <MenuItem key={deger} value={deger}>{ad}</MenuItem>)}
        </TextField>
        <Button variant="contained" component={RouterLink} to="/sikayetler/yeni">Yeni şikayet</Button>
      </Stack>

      {sorgu.isPending && <Box sx={{ display: 'flex', justifyContent: 'center' }}><CircularProgress aria-label="Yükleniyor" /></Box>}
      {sorgu.isError && <Alert severity="error" action={<Button onClick={() => sorgu.refetch()}>Tekrar dene</Button>}>{hataMesaji(sorgu.error)}</Alert>}
      {sorgu.data?.toplam === 0 && (
        <Alert severity="info">{durum ? 'Bu durumda şikayetiniz yok.' : 'Henüz şikayetiniz yok.'}</Alert>
      )}

      {sorgu.data?.ogeler.map((s) => (
        <Card key={s.id} variant="outlined">
          <CardActionArea component={RouterLink} to={`/sikayetler/${s.id}`}>
            <CardContent>
              <Stack direction="row" spacing={1} sx={{ mb: 0.5, alignItems: 'center' }}>
                <Typography variant="subtitle1" sx={{ flexGrow: 1, fontWeight: 600 }}>{s.baslik}</Typography>
                {s.oncelik === 'Yuksek' && <Chip size="small" color="error" variant="outlined" label="Yüksek öncelik" />}
                <DurumEtiketi durum={s.durum} />
              </Stack>
              <Typography variant="body2" color="text.secondary">
                {tarih(s.olusturmaZamani)}{s.departmanAdi ? ` · ${s.departmanAdi}` : ''}
              </Typography>
            </CardContent>
          </CardActionArea>
        </Card>
      ))}

      {sayfaSayisi > 1 && (
        <Pagination sx={{ alignSelf: 'center' }} count={sayfaSayisi} page={sayfa} onChange={(_, s) => degistir({ sayfa: s })} />
      )}
    </Stack>
  )
}
