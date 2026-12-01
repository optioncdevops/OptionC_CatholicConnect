import type { RouteObject } from 'react-router-dom'

const listPage = async () => ({ Component: (await import('../pages/ReligiousPeopleListPage')).default })
const formPage = async () => ({ Component: (await import('../pages/ReligiousPersonFormPage')).default })

/**
 * The religious people screens: one list, add and edit route per page (religious men, religious women, seminarians); the pages read the kind from the path and
 * the edit routes take the id from `location.state`.
 */
export const religiousPeopleRoutes: RouteObject[] = [
  { path: 'religious-men', lazy: listPage },
  { path: 'add-religious-man', lazy: formPage },
  { path: 'edit-religious-man', lazy: formPage },
  { path: 'religious-women', lazy: listPage },
  { path: 'add-religious-woman', lazy: formPage },
  { path: 'edit-religious-woman', lazy: formPage },
  { path: 'seminarians', lazy: listPage },
  { path: 'add-seminarian', lazy: formPage },
  { path: 'edit-seminarian', lazy: formPage },
]
