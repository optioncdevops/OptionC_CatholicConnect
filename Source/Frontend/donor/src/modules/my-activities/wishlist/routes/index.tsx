import type { RouteObject } from 'react-router-dom'

/** The wishlist screen of a Donor (inside the layout): My Wishlist (`/wishlist`, menu 311). */
export const wishlistRoutes: RouteObject[] = [
  { path: 'wishlist', lazy: async () => ({ Component: (await import('../pages/WishlistPage')).default }) },
]
