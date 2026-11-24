import type { RouteObject } from 'react-router-dom'

const form = async () => ({ Component: (await import('../pages/CongregationFormPage')).default })
const provinceForm = async () => ({ Component: (await import('../pages/ProvinceFormPage')).default })

/** The congregation master screens (menu "Congregations", feature 10): the list, the add and edit form (the id in `location.state`) and the add and edit province form (congregation and province in `location.state`). */
export const congregationRoutes: RouteObject[] = [
  { path: 'congregations', lazy: async () => ({ Component: (await import('../pages/CongregationListPage')).default }) },
  { path: 'add-congregation', lazy: form },
  { path: 'edit-congregation', lazy: form },
  { path: 'add-congregation-province', lazy: provinceForm },
  { path: 'edit-congregation-province', lazy: provinceForm },
]
