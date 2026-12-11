import { errorMessage } from '@app/api/unwrapEnvelope'
import { ListChecks, X } from '@app/components/icons/fontAwesome'
import { Fact, Grid, Stack } from '@app/components/layout'
import { ListRow, ListRows } from '@app/components/prayer'
import { Alert, Badge, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useReadingPlan } from '../../hooks/usePrayerContent'
import type { ReadingPlanRow } from '../../types/PrayerContent.types'

interface ReadingPlanViewModalProps {
  pageTitle: string
  row: ReadingPlanRow
  onClose: () => void
}

/** The details of a reading plan: its dates and status, how many members read it, and each passage with the number of members who read it. */
export function ReadingPlanViewModal({ pageTitle, row, onClose }: ReadingPlanViewModalProps) {
  //#region Hooks
  const plan = useReadingPlan(row.id)
  //#endregion

  //#region Render
  return (
    <Modal id="dlgReadingPlanView" open onClose={onClose} title={row.title} description={row.description ?? undefined} icon={<Icon as={ListChecks} />} size="lg" footer={<Button id="btnCloseReadingPlanView" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Close</Button>}>
      <Stack gap={4}>
        <Grid cols={2} gap={4}>
          <Fact id="txtPlanViewStart" label="Start Date" value={formatDate(row.startDate)} />
          <Fact id="txtPlanViewEnd" label="End Date" value={formatDate(row.endDate)} />
          <Fact id="txtPlanViewStatus" label="Status" value={<Badge tone={row.isActive ? 'success' : 'neutral'}>{row.isActive ? 'Active' : 'Inactive'}</Badge>} />
          <Fact id="txtPlanViewReaders" label="Members Reading" value={intToText(row.readerCount)} />
        </Grid>
        {plan.isLoading ? <PageSpinner /> : null}
        {plan.error ? <Alert tone="danger" title={pageTitle}>{errorMessage(plan.error)}</Alert> : null}
        {plan.data ? (
          <ListRows>
            {[...plan.data.items].sort((a, b) => a.position - b.position).map((item) => (
              <ListRow
                key={item.position}
                id={`rowPlanPassage${intToText(item.position)}`}
                title={`${intToText(item.position)}. ${item.reference}`}
                meta={item.title ?? ''}
                aside={<Badge tone={item.readCount > 0 ? 'primary' : 'neutral'}>{`${intToText(item.readCount)} ${item.readCount === 1 ? 'member' : 'members'} read`}</Badge>}
              />
            ))}
          </ListRows>
        ) : null}
      </Stack>
    </Modal>
  )
  //#endregion
}
