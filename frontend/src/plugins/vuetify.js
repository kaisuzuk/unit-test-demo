import { createVuetify } from 'vuetify'

export const vuetify = createVuetify({
  theme: {
    defaultTheme: 'light',
    themes: {
      light: {
        dark: false,
        colors: {
          primary: '#1f4b99',
          secondary: '#4f6b8a',
          accent: '#d97a2b',
          background: '#f4f6f8',
          surface: '#ffffff',
          success: '#2f7d32',
          warning: '#b26a00',
          error: '#b3261e',
        },
      },
    },
  },
})
