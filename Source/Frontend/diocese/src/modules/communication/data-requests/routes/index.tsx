import type { RouteObject } from 'react-router-dom'
import { DATA_REQUEST_PATHS } from '../utils/dataRequestUtils'

const list = async () => ({ Component: (await import('../pages/DataRequestListPage')).default })
const form = async () => ({ Component: (await import('../pages/DataRequestFormPage')).default })
const submissions = async () => ({ Component: (await import('../pages/DataRequestSubmissionsPage')).default })

/**
 * The Data Request pages (menu "Data Request", feature 52), served by the legacy school system through the Diocese API's forwarder: the list
 * with its tabs (requests, categories, school status, archive), the add and edit form (the id in `location.state`) and the submissions of one
 * request (the id in `location.state`). The paths come from `DATA_REQUEST_PATHS`, so the menu route and the screens use the same text.
 */
export const dataRequestRoutes: RouteObject[] = [
  { path: DATA_REQUEST_PATHS.list.slice(1), lazy: list },
  { path: DATA_REQUEST_PATHS.add.slice(1), lazy: form },
  { path: DATA_REQUEST_PATHS.edit.slice(1), lazy: form },
  { path: DATA_REQUEST_PATHS.submissions.slice(1), lazy: submissions },
]
