import { PageHeader, Stack } from '@app/components/layout'
import { ParticipantsTable } from './partials/ParticipantsTable'

const PAGE_TITLE = 'Participants'

/**
 * Participants: the self-registered participant accounts that booked an event of the signed-in user's organization (name, email, phone, whether the email is verified, whether
 * the account is active, how many of the organization's events it booked and when it was created), paged, searched and sorted on the server. Read only: the accounts are
 * managed by the participants themselves.
 */
export default function ParticipantListPage() {
  //#region Render
  return (
    <Stack gap={4}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <ParticipantsTable pageTitle={PAGE_TITLE} />
    </Stack>
  )
  //#endregion
}
