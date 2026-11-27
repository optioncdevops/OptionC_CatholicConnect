import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { wishlistService } from '../services/wishlistService'
import type { WishlistPayInput, WishlistQuery } from '../types/Wishlist.types'

/** Query keys of the wishlist module: one place, so a mutation invalidates exactly what it changed. */
export const wishlistKeys = {
  all: ['wishlist'] as const,
  list: (query: WishlistQuery) => ['wishlist', 'list', query] as const,
}

/** My Wishlist (paged on the server); the previous page stays while the next loads. */
export const useWishlist = (query: WishlistQuery) =>
  useQuery({ queryKey: wishlistKeys.list(query), queryFn: () => wishlistService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** Every write of the module reads the wishlist again; a payment also reads the giving lists again (new donations). */
function useWishlistMutation<TInput, TResult>(mutationFn: (input: TInput) => Promise<TResult>) {
  const client = useQueryClient()
  return useMutation({
    mutationFn,
    onSettled: async () => {
      await client.invalidateQueries({ queryKey: wishlistKeys.all })
      await client.invalidateQueries({ queryKey: ['giving'] })
    },
  })
}

/** Removes a row. */
export const useRemoveFromWishlist = () => useWishlistMutation((wishlistId: number) => wishlistService.remove(wishlistId))

/** Pays rows. */
export const usePayWishlist = () => useWishlistMutation((input: WishlistPayInput) => wishlistService.pay(input))

/** Opens the MattMoney account page (nothing to read again: the page leaves the app). */
export const useStartAccountSetup = () => useMutation({ mutationFn: (organizationId: number) => wishlistService.startAccountSetup(organizationId) })
