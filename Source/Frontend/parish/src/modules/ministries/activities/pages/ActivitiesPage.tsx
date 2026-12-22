import { PageHeader, Stack, Show } from '@app/components/layout'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { ActivitiesTable } from './partials/ActivitiesTable'
import { Plus } from '@app/components/icons/fontAwesome'
import { Button, Icon } from '@app/components/ui'
import { useNavigate } from 'react-router-dom'

const PAGE_TITLE = 'Activities'

/**
 * Activities (legacy `parish-activities`, feature 98): the church activities (the parish's own activities, headed by its councils, associations and
 * communities). The activities of a council, association, community or program are managed from the list of that page (decision P44); every
 * activity of the parish is shown by month on the Parish Calendar (feature 58), so this page has no calendar of its own (owner request 2026-12-08).
 */
export default function ActivitiesPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/activities')
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={access.canWrite}>
            <Button id="btnAddActivity" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-activity', { state: { kind: 'church' } }) }}>Add Activity</Button>
          </Show>
        }
      />
      <ActivitiesTable kind="church" canWrite={access.canWrite} pageTitle={PAGE_TITLE} />
    </Stack>
  )
  //#endregion
}
