import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import '@fontsource-variable/source-sans-3'
import '@fontsource-variable/source-serif-4'
import './index.css'
import App from './App'

const root = document.getElementById('root')
if (!root) throw new Error('The #root element is missing from index.html.')

createRoot(root).render(
  <StrictMode>
    <App />
  </StrictMode>,
)
