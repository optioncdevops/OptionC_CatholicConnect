import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { subscriptionService } from '../services/subscriptionService'
import type { GroupSubscriptionInput, OrganizationSubscriptionInput, SubscriptionTarget } from '../types/Subscription.types'

/** Query keys of the subscription module. */
export const subscriptionKeys = {
  all: ['subscriptions'] as const,
  list: ['subscriptions', 'list'] as const,
  history: (target: SubscriptionTarget | null) => ['subscriptions', 'history', target?.kind ?? '', target?.id ?? 0] as const,
  logo: (organizationId: number) => ['subscriptions', 'logo', organizationId] as const,
}

export const useSubscriptions = () =>
  useQuery({ queryKey: subscriptionKeys.list, queryFn: () => subscriptionService.list(), select: (result) => result.data })

/** The history of the organisation or group a dialog shows (none while the dialog is closed). */
export const useSubscriptionHistory = (target: SubscriptionTarget | null) =>
  useQuery({
    queryKey: subscriptionKeys.history(target),
    queryFn: () => (target?.kind === 'group' ? subscriptionService.groupHistory(target.id) : subscriptionService.organizationHistory(target?.id ?? 0)),
    select: (result) => result.data,
    enabled: target !== null,
  })

/** An organisation's logo (only when it has one); the card turns it into an object URL. */
export const useSubscriptionLogo = (organizationId: number, hasLogo: boolean) =>
  useQuery({ queryKey: subscriptionKeys.logo(organizationId), queryFn: () => subscriptionService.logo(organizationId), enabled: hasLogo, retry: false })

export const useSetOrganizationSubscription = () => {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: OrganizationSubscriptionInput) => subscriptionService.setOrganization(input), onSuccess: () => client.invalidateQueries({ queryKey: subscriptionKeys.list }) })
}

export const useSetGroupSubscription = () => {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: GroupSubscriptionInput) => subscriptionService.setGroup(input), onSuccess: () => client.invalidateQueries({ queryKey: subscriptionKeys.list }) })
}
