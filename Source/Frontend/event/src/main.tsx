import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import '@fontsource-variable/inter'
import '@fontsource-variable/public-sans'
import '@fontsource-variable/merriweather'
import './index.css'
import App from './App'
import { revokeTokenOnSignOut } from '@modules/session-end'

revokeTokenOnSignOut()

const root = document.getElementById('root')
if (!root) throw new Error('The #root element is missing from index.html.')

createRoot(root).render(
  <StrictMode>
    <App />
  </StrictMode>,
)
