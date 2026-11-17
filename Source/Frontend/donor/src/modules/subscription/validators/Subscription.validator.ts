import type { SubscriptionTarget } from '../types/Subscription.types'

/** True when a subscription change names a real organisation or group (the API refuses id 0 with "Organization Is Required." / "Group Is Required."). */
export const isValidSubscriptionTarget = (target: SubscriptionTarget | null): target is SubscriptionTarget => target !== null && target.id > 0
