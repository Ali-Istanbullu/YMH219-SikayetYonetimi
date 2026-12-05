import { Alert, Box, CircularProgress } from '@mui/material'
import { Navigate, Outlet, useLocation } from 'react-router'
import { useOturum } from '../oturum/useOturum'

// Giris gerektiren sayfalar. Oturum geri getiriliyorsa bekler; giris yoksa giris sayfasina (sonra geri doner).
// Web sitesi vatandaslar icin: calisan/admin masaustu uygulamasini kullanir.
export function KorumaliAlan() {
  const { kullanici, yukleniyor } = useOturum()
  const konum = useLocation()

  if (yukleniyor) {
    return <Box sx={{ display: 'flex', justifyContent: 'center', mt: 8 }}><CircularProgress aria-label="Yükleniyor" /></Box>
  }
  if (!kullanici) {
    return <Navigate to="/giris" replace state={{ donus: konum.pathname + konum.search }} />
  }
  if (kullanici.rol !== 'Vatandas') {
    return <Alert severity="info">Bu site vatandaşlar içindir. Çalışan ve yöneticiler masaüstü uygulamasını kullanır.</Alert>
  }
  return <Outlet />
}
