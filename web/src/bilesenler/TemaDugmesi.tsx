import { IconButton, Tooltip } from '@mui/material'
import { useColorScheme } from '@mui/material/styles'
import DarkModeIcon from '@mui/icons-material/DarkMode'
import LightModeIcon from '@mui/icons-material/LightMode'

// Acik/koyu gecisi. Ilk acilista sistem ayari; secim tarayicida hatirlanir (MUI).
export function TemaDugmesi() {
  const { mode, systemMode, setMode } = useColorScheme()
  if (!mode) return null   // ilk cizimde mod henuz bilinmiyor
  const koyu = (mode === 'system' ? systemMode : mode) === 'dark'
  return (
    <Tooltip title={koyu ? 'Açık tema' : 'Koyu tema'}>
      <IconButton color="inherit" onClick={() => setMode(koyu ? 'light' : 'dark')} aria-label={koyu ? 'Açık tema' : 'Koyu tema'}>
        {koyu ? <LightModeIcon /> : <DarkModeIcon />}
      </IconButton>
    </Tooltip>
  )
}
