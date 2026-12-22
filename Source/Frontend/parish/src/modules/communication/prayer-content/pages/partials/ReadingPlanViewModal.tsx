import { errorMessage } from '@app/api/unwrapEnvelope'
import { BookOpen, CalendarClock, CalendarDays, CircleCheck, Users, X } from '@app/components/icons/fontAwesome'
import { Grid, Row, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, IconBadge, Modal, PageSpinner } from '@app/components/ui'
import { KpiCard, RowList, type RowListItem } from '@app/components/workspace'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useReadingPlan } from '../../hooks/usePrayerContent'
import type { ReadingPlanRow } from '../../types/PrayerContent.types'
import { stageInfo } from '../../utils/prayerContentUtils'

interface ReadingPlanViewModalProps {
  pageTitle: string
  row: ReadingPlanRow
  onClose: () => void
}

/** The details of a reading plan: tiles for its dates, readers and status, then the numbered passages with the number of members who read each. */
export function ReadingPlanViewModal({ pageTitle, row, onClose }: ReadingPlanViewModalProps) {
  //#region Hooks
  const plan = useReadingPlan(row.id)
  //#endregion

  //#region Render
  const stage = stageInfo(row)
  const passages = plan.data ? [...plan.data.items].sort((a, b) => a.position - b.position) : []
  const items: RowListItem[] = passages.map((item) => ({
    id: intToText(item.position),
    primary: item.reference,
    secondary: item.title ?? undefined,
    leading: <IconBadge shape="circle" size="sm" icon={<Text weight="semibold">{intToText(item.position)}</Text>} />,
    action: <Badge tone={item.readCount > 0 ? 'primary' : 'neutral'}>{`${intToText(item.readCount)} ${item.readCount === 1 ? 'member' : 'members'} read`}</Badge>,
  }))

  return (
    <Modal id="dlgReadingPlanView" open onClose={onClose} title={row.title} description="Reading Plan Details" icon={<Icon as={BookOpen} />} badge={<Badge tone={stage.tone}>{stage.label}</Badge>} size="2xl" footer={<Button id="btnCloseReadingPlanView" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Close</Button>}>
      <Stack gap={4}>
        <Grid cols={4} gap={3}>
          <KpiCard id="kpiPlanViewStart" label="Start Date" value={formatDate(row.startDate)} icon={<Icon as={CalendarDays} />} />
          <KpiCard id="kpiPlanViewEnd" label="End Date" value={formatDate(row.endDate)} icon={<Icon as={CalendarClock} />} />
          <KpiCard id="kpiPlanViewReaders" label="Members Reading" value={intToText(row.readerCount)} zero={row.readerCount === 0} icon={<Icon as={Users} />} />
          <KpiCard id="kpiPlanViewStatus" label="Status" value={stage.label} icon={<Icon as={CircleCheck} />} tone={stage.tone === 'success' ? 'success' : stage.tone === 'info' ? 'info' : undefined} />
        </Grid>
        <Row gap={2}>
          <Icon as={BookOpen} />
          <Text id="txtPlanViewPassages" weight="semibold">{`Passages (${intToText(plan.data?.items.length ?? row.itemCount)})`}</Text>
        </Row>
        {plan.isLoading ? <PageSpinner /> : null}
        {plan.error ? <Alert tone="danger" title={pageTitle}>{errorMessage(plan.error)}</Alert> : null}
        {plan.data ? <RowList id="lstPlanPassages" items={items} /> : null}
      </Stack>
    </Modal>
  )
  //#endregion
}





