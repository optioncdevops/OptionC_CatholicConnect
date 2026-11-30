import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/SongFormPage')).default })

/** The Song Library screens (menu feature 61): the list (`/song-library`) and the form (`/add-song`, `/edit-song`). */
export const songRoutes: RouteObject[] = [
  { path: 'song-library', lazy: async () => ({ Component: (await import('../pages/SongListPage')).default }) },
  { path: 'add-song', lazy: formPage },
  { path: 'edit-song', lazy: formPage },
]