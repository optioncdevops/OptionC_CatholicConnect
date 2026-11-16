import type { RouteObject } from 'react-router-dom'

const listPage = async () => ({ Component: (await import('../pages/MinistryListPage')).default })
const formPage = async () => ({ Component: (await import('../pages/MinistryFormPage')).default })

/**
 * The councils, associations and communities screens (features 40, 42, 43): one list, add and edit route per page; the pages read the kind from the path and
 * the edit routes take the id from `location.state`. `/edit-my-ministry` is the edit form an office bearer opens from Groups (P64; the id and the API kind
 * number in `location.state`).
 */
export const ministryRoutes: RouteObject[] = [
  { path: 'councils', lazy: listPage },
  { path: 'add-council', lazy: formPage },
  { path: 'edit-council', lazy: formPage },
  { path: 'associations', lazy: listPage },
  { path: 'add-association', lazy: formPage },
  { path: 'edit-association', lazy: formPage },
  { path: 'communities', lazy: listPage },
  { path: 'add-community', lazy: formPage },
  { path: 'edit-community', lazy: formPage },
  { path: 'edit-my-ministry', lazy: formPage },
]
