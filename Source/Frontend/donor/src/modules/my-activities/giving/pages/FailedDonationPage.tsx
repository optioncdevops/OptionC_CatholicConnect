import { useState, type ReactNode } from 'react'
import { ClipboardCheck, CreditCard } from '@app/components/icons/fontAwesome'
import { PageHeader, Show, Stack, PagePanel } from '@app/components/layout'
import { ButtonNavbar, Icon } from '@app/components/ui'
import { FAILED_LIST_IDS } from '../validators/Giving.validator'
import { FailedDonationsTable } from './partials/FailedDonationsTable'

const PAGE_TITLE = 'Failed Donations'

type FailedTab = 'online' | 'cheques'

const TABS: { key: FailedTab; id: string; label: string; icon: ReactNode }[] = [
  { key: 'online', id: 'tabOnlineDonations', label: 'Online Donations', icon: <Icon as={CreditCard} /> },
  { key: 'cheques', id: 'tabInHandChecks', label: 'In-Hand Checks', icon: <Icon as={ClipboardCheck} /> },
]

/**
 * Failed Donations (`/failed-donation`, Donor; legacy `donor-failed-donation`): tabs Online Donations (the caller's own rejected online
 * donations, with the provider's reference and reason) and In-Hand Checks (his rejected checks, with the reason). Each list is paged, sorted
 * and searched on the server.
 */
export default function FailedDonationPage() {
  //#region States
  const [tab, setTab] = useState<FailedTab>('online')
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
      <ButtonNavbar id="navFailedDonations" ariaLabel="Choose Donation Type" items={TABS} value={tab} onChange={setTab} />
      <Show when={tab === 'online'}>
        <FailedDonationsTable listKind={FAILED_LIST_IDS.online} pageTitle={PAGE_TITLE} />
      </Show>
      <Show when={tab === 'cheques'}>
        <FailedDonationsTable listKind={FAILED_LIST_IDS.cheque} pageTitle={PAGE_TITLE} />
      </Show>
      </PagePanel>
    </Stack>
  )
  //#endregion
}
