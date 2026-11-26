import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Grid, Heading, PageHeader, Show, Stack, PagePanel } from '@app/components/layout'
import { Alert, ConfirmDialog, EmptyState, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useSetGroupSubscription, useSetOrganizationSubscription, useSubscriptions } from '../hooks/useSubscriptions'
import type { SubscriptionGroup, SubscriptionTarget } from '../types/Subscription.types'
import { SUBSCRIPTION_PATHS, groupTarget, organizationTarget, splitGroups } from '../utils/subscriptionUtils'
import { isValidSubscriptionTarget } from '../validators/Subscription.validator'
import { SubscriptionCard } from './partials/SubscriptionCard'
import { SubscriptionHistoryModal } from './partials/SubscriptionHistoryModal'

const PAGE_TITLE = 'Subscribe'

/**
 * Subscribe (`/subscription`, Donor; legacy `subscription`): a card per organisation of the donor (home and accepted memberships, with the
 * logo) and per joined group (Family Groups and Friends Groups), each with View History and Subscribe / Unsubscribe (confirmed first; the
 * value sent is the new value). An organisation card shows "Paid" (its counted organisation donations) and, when the organisation can take
 * online donations, Donate, which opens Make Donation with `{ organizationId }`.
 */
export default function SubscriptionPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(SUBSCRIPTION_PATHS.view)
  const { data, isLoading, error } = useSubscriptions()
  const setOrganization = useSetOrganizationSubscription()
  const setGroup = useSetGroupSubscription()
  //#endregion

  //#region States
  const [toToggle, setToToggle] = useState<SubscriptionTarget | null>(null)
  const [historyOf, setHistoryOf] = useState<SubscriptionTarget | null>(null)
  const groups = splitGroups(data?.groups ?? [])
  //#endregion

  //#region Handlers
  const handleDonate = (target: SubscriptionTarget) => { void navigate(SUBSCRIPTION_PATHS.donation, { state: { organizationId: target.id } }) }

  const confirmToggle = () => {
    if (!isValidSubscriptionTarget(toToggle)) return
    const done = {
      onSuccess: (result: { statusCode: number; statusMessage: string }) => { notify.result(PAGE_TITLE, result); setToToggle(null) },
      onError: (e: unknown) => { notify.failure(PAGE_TITLE, e); setToToggle(null) },
    }
    if (toToggle.kind === 'organization') setOrganization.mutate({ organizationId: toToggle.id, isSubscribed: !toToggle.isSubscribed }, done)
    else setGroup.mutate({ groupId: toToggle.id, isSubscribed: !toToggle.isSubscribed }, done)
  }

  const renderGroups = (id: string, title: string, rows: SubscriptionGroup[]) => (
    <Show when={rows.length > 0}>
      <Stack gap={4}>
        <Heading id={id} level={3}>{title}</Heading>
        <Grid cols={3}>
          {rows.map((row) => (
            <SubscriptionCard key={row.groupId} target={groupTarget(row)} description={row.purpose} canWrite={access.canWrite} onToggle={setToToggle} onHistory={setHistoryOf} />
          ))}
        </Grid>
      </Stack>
    </Show>
  )
  //#endregion

  //#region Render
  if (isLoading) return <PageSpinner />

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <Stack gap={4}>
        <Heading id="txtOrganizationsHeading" level={3}>Organizations</Heading>
        <Show when={(data?.organizations.length ?? 0) > 0} fallback={<EmptyState title="No Organizations Found" description="The organizations you belong to appear here." />}>
          <Grid cols={3}>
            {data?.organizations.map((row) => (
              <SubscriptionCard
                key={row.organizationId}
                target={organizationTarget(row)}
                hasLogo={row.hasLogo}
                paidAmount={row.paidAmount}
                canWrite={access.canWrite}
                onToggle={setToToggle}
                onHistory={setHistoryOf}
                onDonate={row.canDonate ? handleDonate : undefined}
              />
            ))}
          </Grid>
        </Show>
      </Stack>
      {renderGroups('txtFamilyGroupsHeading', 'Family Groups', groups.family)}
      {renderGroups('txtFriendsGroupsHeading', 'Friends Groups', groups.friends)}
      <SubscriptionHistoryModal target={historyOf} pageTitle={PAGE_TITLE} onClose={() => { setHistoryOf(null) }} />
      <ConfirmDialog
        id="dlgToggleSubscription"
        open={toToggle !== null}
        title={toToggle?.isSubscribed ? 'Unsubscribe' : 'Subscribe'}
        message={toToggle?.kind === 'group'
          ? `Do You Want To ${toToggle.isSubscribed ? 'Unsubscribe' : 'Subscribe'} This Group?`
          : `Do You Want To ${toToggle?.isSubscribed ? 'Unsubscribe' : 'Subscribe'} This Organization?`}
        confirmLabel={toToggle?.isSubscribed ? 'Unsubscribe' : 'Subscribe'}
        tone={toToggle?.isSubscribed ? 'danger' : 'primary'}
        loading={setOrganization.isPending || setGroup.isPending}
        onConfirm={confirmToggle}
        onCancel={() => { setToToggle(null) }}
      />
      </PagePanel>
    </Stack>
  )
  //#endregion
}
