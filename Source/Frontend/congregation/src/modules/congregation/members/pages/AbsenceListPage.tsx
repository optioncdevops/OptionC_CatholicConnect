import { Plus } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { PageHeader, Stack } from '@app/components/layout'
import { PORTAL_PATHS } from '@app/components/layout/nav'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { Button, Icon } from '@app/components/ui'
import { AbsencesList } from '../components/AbsencesList'
import { MEMBER_PATHS } from '../utils/memberUtils'

const PAGE_TITLE = 'Away & Abroad'

/**
 * Away & Abroad: every absence of the members of the scope (a Local Superior: the own house's residents), with the Diocese and Status (Away Now, Overdue, Planned,
 * Returned) filters, Add Absence, Edit, Record Return and Delete.
 */
export default function AbsenceListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(PORTAL_PATHS.absences)
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={access.canWrite ? <Button id="btnAddAbsence" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(MEMBER_PATHS.addAbsence, { state: {} }) }}>Add Absence</Button> : undefined}
      />
      <AbsencesList pageTitle={PAGE_TITLE} canWrite={access.canWrite} />
    </Stack>
  )
  //#endregion
}
