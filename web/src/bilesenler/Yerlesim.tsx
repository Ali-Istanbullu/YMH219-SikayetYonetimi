import { AppBar, Box, Button, Container, Toolbar, Typography } from '@mui/material'
import { Link as RouterLink, Outlet, useNavigate } from 'react-router'
import { useOturum } from '../oturum/useOturum'
import { TemaDugmesi } from './TemaDugmesi'

// Butun sayfalarin cercevesi: ust cubuk + icerik.
export function Yerlesim() {
  const { kullanici, cikisYap } = useOturum()
  const git = useNavigate()

  async function cikis() {
    await cikisYap()
    git('/giris', { replace: true })
  }

  return (
    <Box sx={{ minHeight: '100vh', bgcolor: 'background.default' }}>
      <AppBar position="static" elevation={0}>
        <Toolbar sx={{ gap: 1 }}>
          <Typography variant="h6" component={RouterLink} to="/" sx={{ color: 'inherit', textDecoration: 'none', flexGrow: 1 }}>
            Şikayet Yönetimi
          </Typography>
          {kullanici && (
            <>
              <Button color="inherit" component={RouterLink} to="/sikayetler">Şikayetlerim</Button>
              <Button color="inherit" component={RouterLink} to="/sikayetler/yeni">Yeni şikayet</Button>
            </>
          )}
          <TemaDugmesi />
          {kullanici && <Button color="inherit" onClick={cikis}>Çıkış</Button>}
        </Toolbar>
      </AppBar>
      <Container maxWidth="md" sx={{ py: 4 }}>
        <Outlet />
      </Container>
    </Box>
  )
}
