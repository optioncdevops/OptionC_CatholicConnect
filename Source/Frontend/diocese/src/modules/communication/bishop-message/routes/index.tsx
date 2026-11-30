import type { RouteObject } from 'react-router-dom'
import { BISHOP_MESSAGE_PATH } from '../utils/bishopMessageUtils'

/** The Bishop's Message screen (menu "Bishop's Message" 6): one text area; a Read/Write user saves, a Read Only user only reads. */
export const bishopMessageRoutes: RouteObject[] = [
  { path: BISHOP_MESSAGE_PATH.slice(1), lazy: async () => ({ Component: (await import('../pages/BishopMessagePage')).default }) },
]
