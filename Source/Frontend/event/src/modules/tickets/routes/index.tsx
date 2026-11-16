import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/TicketFormPage')).default })

/**
 * The Tickets screens (feature 6, menu path `/tickets`): the list of one event (`/tickets?eventId=12`, or the event picker), the add
 * (`/add-ticket`) and the edit or view (`/edit-ticket`); the event and the ticket id travel in the router state (rule F-22).
 */
export const ticketRoutes: RouteObject[] = [
  { path: 'tickets', lazy: async () => ({ Component: (await import('../pages/TicketListPage')).default }) },
  { path: 'add-ticket', lazy: formPage },
  { path: 'edit-ticket', lazy: formPage },
]
