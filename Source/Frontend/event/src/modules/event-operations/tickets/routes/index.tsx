import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/TicketFormPage')).default })

/**
 * The Tickets screens (feature 6, menu path `/tickets`): the add (`/add-ticket`) and the edit or view (`/edit-ticket`); the event and the ticket id travel in the router state
 * (rule F-22). The list of the tickets is the Tickets section of the Registration Setup page (`/tickets` is a route of the Registration Form module, `TicketsPanel`).
 */
export const ticketRoutes: RouteObject[] = [
  { path: 'add-ticket', lazy: formPage },
  { path: 'edit-ticket', lazy: formPage },
]
