// MUI temasi: acik + koyu. Varsayilan sistem ayari; kullanici ust cubuktaki dugmeyle degistirebilir (tarayici hatirlar).
import { createTheme } from '@mui/material/styles'
import { trTR } from '@mui/material/locale'

export const tema = createTheme(
  {
    cssVariables: { colorSchemeSelector: 'class' },
    colorSchemes: {
      light: { palette: { primary: { main: '#1565c0' }, background: { default: '#f5f7fa' } } },
      dark: { palette: { primary: { main: '#90caf9' } } },
    },
    shape: { borderRadius: 10 },
    typography: {
      fontFamily: 'system-ui, -apple-system, "Segoe UI", Roboto, "Helvetica Neue", Arial, sans-serif',
      button: { textTransform: 'none', fontWeight: 600 },
    },
  },
  trTR,
)
