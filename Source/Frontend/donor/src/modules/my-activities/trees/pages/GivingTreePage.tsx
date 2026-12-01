import { PageHeader, Stack, PagePanel } from '@app/components/layout'
import { EventTreeView } from '../components/EventTreeView'

const PAGE_TITLE = 'Giving Tree'

/**
 * Giving Tree (`/giving-tree`, Admin, menu 221; legacy `new-tree-view`): pick a fund-raising event of the organisation and see its referral
 * forest (the sharers and the donors without a referral as roots, 5 levels below each), kept where someone of the branch gave, each person with
 * his counted donations and the event total.
 */
export default function GivingTreePage() {
  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
      <EventTreeView kind="giving" pageTitle={PAGE_TITLE} />
      </PagePanel>
    </Stack>
  )
  //#endregion
}
