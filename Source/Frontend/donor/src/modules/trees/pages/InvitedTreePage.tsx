import { PageHeader, Stack, PagePanel } from '@app/components/layout'
import { EventTreeView } from '../components/EventTreeView'

const PAGE_TITLE = 'Invited Tree View'

/**
 * Invited Tree View (`/invited-tree`, Donor, menu 314; legacy `invited-tree`): pick one of the events of the donor's organisations and see the
 * donor as the root with the people he referred to it, and the people they referred, down to 5 levels, each with his counted donations.
 */
export default function InvitedTreePage() {
  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
      <EventTreeView kind="invited" pageTitle={PAGE_TITLE} />
      </PagePanel>
    </Stack>
  )
  //#endregion
}
