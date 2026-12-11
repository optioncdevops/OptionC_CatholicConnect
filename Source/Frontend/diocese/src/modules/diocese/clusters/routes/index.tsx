import type { RouteObject } from 'react-router-dom'

const form = async () => ({ Component: (await import('../pages/ClusterFormPage')).default })

/** The cluster screens (menu "Cluster", feature 11): the list, and the add and edit form (the id in `location.state`). */
export const clusterRoutes: RouteObject[] = [
  { path: 'clusters', lazy: async () => ({ Component: (await import('../pages/ClusterListPage')).default }) },
  { path: 'add-cluster', lazy: form },
  { path: 'edit-cluster', lazy: form },
]
