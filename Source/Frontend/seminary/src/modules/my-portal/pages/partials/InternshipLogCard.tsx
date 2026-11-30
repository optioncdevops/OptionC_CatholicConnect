import { useEffect, useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { Briefcase, Plus, Save, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormGrid, FormRequiredNote, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { Stack } from '@app/components/layout'
import { Badge, Button, EmptyState, Icon, Modal, PrimaryCard, ProgressBar } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { intToText } from '@app/utilities/valueConvert'
import { useAddWeeklyLog } from '../../hooks/useMyPortal'
import type { MyPlacement, WeeklyLog, WeeklyLogValues } from '../../types/MyPortal.types'
import { EMPTY_LOG_VALUES, nextWeek } from '../../utils/myPortalUtils'
import { MY_PORTAL_FIELD_LIMITS, weeklyLogSchema } from '../../validators/MyPortal.validator'

const TITLE = 'Internship Log'

/** His running placement: the weekly logs (each waits for the supervisor's confirmation), the hours against the target, and Add Weekly Log. */
export function InternshipLogCard({ placement }: { placement: MyPlacement | null }) {
  //#region Hooks
  const add = useAddWeeklyLog()
  //#endregion

  //#region States
  const [open, setOpen] = useState(false)
  const [error, setError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset } = useForm<WeeklyLogValues>({ resolver: zodResolver(weeklyLogSchema), mode: 'onBlur', defaultValues: EMPTY_LOG_VALUES })
  //#endregion

  //#region Effects
  useEffect(() => {
    if (open) {
      reset({ ...EMPTY_LOG_VALUES, week: nextWeek(placement?.logs ?? []) })
      setError(undefined)
    }
  }, [open, placement, reset])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    add.mutate({ week: values.week ?? 0, dates: values.dates.trim(), hours: values.hours ?? 0, activities: values.activities.trim(), reflection: values.reflection.trim() }, {
      onSuccess: (result) => { notify.result(TITLE, result); setOpen(false) },
      onError: (e) => { setError(errorMessage(e)) },
    })
  }, (errors) => { notify.error('Add Weekly Log', collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<WeeklyLog>[]>(() => [
    { id: 'week', header: 'Week', accessorKey: 'week' },
    { id: 'dates', header: 'Dates', accessorKey: 'dates' },
    { id: 'hours', header: 'Hours', accessorKey: 'hours', meta: { align: 'right' } },
    { id: 'activities', header: 'Activities', accessorKey: 'activities' },
    {
      id: 'confirmed',
      header: 'Supervisor',
      accessorFn: (log) => (log.confirmed ? 'Confirmed' : 'Pending'),
      cell: ({ row }) => <Badge tone={row.original.confirmed ? 'success' : 'warning'} dot>{row.original.confirmed ? 'Confirmed' : 'Pending Confirmation'}</Badge>,
    },
  ], [])
  //#endregion

  //#region Render
  if (!placement) {
    return (
      <PrimaryCard id="cardInternshipLog" title={TITLE} actions={<Icon as={Briefcase} />}>
        <EmptyState compact title="No Running Internship" description="Your next placement appears here once it starts." />
      </PrimaryCard>
    )
  }
  return (
    <PrimaryCard
      id="cardInternshipLog"
      title={TITLE}
      description={`${placement.siteName} · ${placement.term} · Supervisor ${placement.supervisorName}`}
      actions={<Button id="btnAddWeeklyLog" size="sm" startIcon={<Icon as={Plus} />} onClick={() => { setOpen(true) }}>Add Weekly Log</Button>}
    >
      <Stack gap={4}>
        <ProgressBar value={placement.hoursLogged} max={placement.totalTarget} label={`${intToText(placement.hoursLogged)} Of ${intToText(placement.totalTarget)} Hours (${intToText(placement.weeklyTarget)} A Week) · ${formatDate(placement.start)} To ${formatDate(placement.end)}`} showValue />
        <DataTable id="tblMyWeeklyLogs" columns={columns} data={placement.logs} getRowId={(log) => String(log.id)} searchable={false} columnMenu={false} hidePrint level="secondary" emptyTitle="No Weeks Logged Yet" />
      </Stack>
      <Modal
        id="dlgAddWeeklyLog"
        open={open}
        onClose={() => { setOpen(false) }}
        title="Add Weekly Log"
        description="Your supervisor confirms each week."
        footer={(
          <>
            <Button id="btnSaveWeeklyLog" type="submit" form="formWeeklyLog" startIcon={<Icon as={Save} />} loading={add.isPending}>Save</Button>
            <Button id="btnCancelWeeklyLog" variant="outline" startIcon={<Icon as={X} />} onClick={() => { setOpen(false) }}>Cancel</Button>
          </>
        )}
      >
        <Form id="formWeeklyLog" onSubmit={(e) => { void submit(e) }} error={error} errorTitle={TITLE}>
          <FormRequiredNote placement="inline" />
          <FormGrid cols={2}>
            <FormTextField control={control} id="txtLogWeek" name="week" label="Week" type="number" placeholder="Enter week" min={MY_PORTAL_FIELD_LIMITS.weekMin} max={MY_PORTAL_FIELD_LIMITS.weekMax} autoFocus required />
            <FormTextField control={control} id="txtLogHours" name="hours" label="Hours" type="number" placeholder="Enter hours" min={MY_PORTAL_FIELD_LIMITS.hoursMin} max={MY_PORTAL_FIELD_LIMITS.hoursMax} required />
            <FormSpan>
              <FormTextField control={control} id="txtLogDates" name="dates" label="Dates" placeholder="Enter dates (for example Nov 23 to Nov 29)" maxLength={MY_PORTAL_FIELD_LIMITS.dates} required />
            </FormSpan>
            <FormSpan>
              <FormTextarea control={control} id="txtaLogActivities" name="activities" label="Activities" placeholder="Enter activities" rows={3} maxLength={MY_PORTAL_FIELD_LIMITS.activities} showCount required />
            </FormSpan>
            <FormSpan>
              <FormTextarea control={control} id="txtaLogReflection" name="reflection" label="Reflection" placeholder="Enter reflection" rows={3} maxLength={MY_PORTAL_FIELD_LIMITS.reflection} />
            </FormSpan>
          </FormGrid>
        </Form>
      </Modal>
    </PrimaryCard>
  )
  //#endregion
}
