import type { RouteObject } from 'react-router-dom'

const form = async () => ({ Component: (await import('../pages/CongregationFormPage')).default })
const provinceForm = async () => ({ Component: (await import('../pages/ProvinceFormPage')).default })
const userForm = async () => ({ Component: (await import('../pages/CongregationUserFormPage')).default })

/** The congregation master screens (menu "Congregations", feature 10): the list, the add and edit form (the id in `location.state`) the add and edit province form (congregation and province in `location.state`) and the add Provincial / edit portal user form (congregation, account id and its row in `location.state`). */
export const congregationRoutes: RouteObject[] = [
  { path: 'congregations', lazy: async () => ({ Component: (await import('../pages/CongregationListPage')).default }) },
  { path: 'add-congregation', lazy: form },
  { path: 'edit-congregation', lazy: form },
  { path: 'add-congregation-province', lazy: provinceForm },
  { path: 'edit-congregation-province', lazy: provinceForm },
  { path: 'add-congregation-user', lazy: userForm },
  { path: 'edit-congregation-user', lazy: userForm },
]
