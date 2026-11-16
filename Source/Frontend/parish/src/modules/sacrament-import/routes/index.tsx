import type { RouteObject } from 'react-router-dom'

const importPage = async () => ({ Component: (await import('../pages/SacramentImportPage')).default })

/** The register imports (features 9 to 12, reached from the register lists): `/import-baptism`, `/import-eucharist`, `/import-confirmation`, `/import-matrimony`. */
export const sacramentImportRoutes: RouteObject[] = [
  { path: 'import-baptism', lazy: importPage },
  { path: 'import-eucharist', lazy: importPage },
  { path: 'import-confirmation', lazy: importPage },
  { path: 'import-matrimony', lazy: importPage },
]
