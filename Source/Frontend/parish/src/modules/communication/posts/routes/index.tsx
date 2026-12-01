import type { RouteObject } from 'react-router-dom'

const listPage = async () => ({ Component: (await import('../pages/PostListPage')).default })
const formPage = async () => ({ Component: (await import('../pages/PostFormPage')).default })

/**
 * The Blogs and Forums screens (menu features 109 and 110): the lists (`/blogs`, `/forums`), the form (`/add-post`, `/edit-post`) and the post with its comments
 * (`/post`); the kind and the post travel in `location.state`.
 */
export const postRoutes: RouteObject[] = [
  { path: 'blogs', lazy: listPage },
  { path: 'forums', lazy: listPage },
  { path: 'add-post', lazy: formPage },
  { path: 'edit-post', lazy: formPage },
  { path: 'post', lazy: async () => ({ Component: (await import('../pages/PostViewPage')).default }) },
]