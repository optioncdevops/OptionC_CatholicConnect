import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/CalendarItemFormPage')).default })

/** The Parish Calendar screens (menu feature 58): the calendar (`/parish-calendar`) and the item form (`/add-calendar-item`, `/edit-calendar-item`). */
export const parishCalendarRoutes: RouteObject[] = [
  { path: 'parish-calendar', lazy: async () => ({ Component: (await import('../pages/ParishCalendarPage')).default }) },
  { path: 'add-calendar-item', lazy: formPage },
  { path: 'edit-calendar-item', lazy: formPage },
]
