import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormGrid, FormSelect, FormSpan, FormTextarea, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveLeadershipRow, useUpdateLeadershipRow } from '../../hooks/useDioceseLeadership'
import type { DioceseLeadershipRow, LeadershipFormValues } from '../../types/Diocese.types'
import { LEADERSHIP_ROLE_OPTIONS, toLeadershipFormValues, toLeadershipInput } from '../../utils/dioceseUtils'
import { LEADERSHIP_FIELD_LIMITS, LEADERSHIP_MIN_DATE, leadershipSchema, type LeadershipDialogMode } from '../../validators/LeadershipHistory.validator'

export interface LeadershipHistoryDialogProps {
  /** The history row being edited, or undefined to add a previous holder. */
  row: DioceseLeadershipRow | undefined
  /** The office (`RoleKind` as text) when the dialog was opened from that office's Add button: it is chosen and cannot be changed. */
  roleKind?: string
  pageTitle: string
  onClose: () => void
}

/**
 * The dialog of one leadership history row: Add Previous Holder (office, name, both dates, notes) or Edit. A past holder can change everything but the office; the current holder
 * shows the name read only and takes only the Joined On date (blank = not recorded) and the notes. It is mounted only while open, so it always starts from the row being edited.
 */
export function LeadershipHistoryDialog({ row, roleKind, pageTitle, onClose }: LeadershipHistoryDialogProps) {
  //#region Hooks
  const saveRow = useSaveLeadershipRow()
  const updateRow = useUpdateLeadershipRow()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const mode: LeadershipDialogMode = row === undefined ? 'add' : row.isCurrent ? 'current' : 'past'
  const { control, handleSubmit, formState: { isDirty, isSubmitting } } = useForm<LeadershipFormValues>({
    mode: 'onChange',
    resolver: zodResolver(leadershipSchema(mode)),
    defaultValues: toLeadershipFormValues(row, roleKind),
  })
  const startDate = useWatch({ control, name: 'startDate' })
  //#endregion

  //#region Functions
  const today = todayIsoDate()
  const pending = saveRow.isPending || updateRow.isPending
  //#endregion

  //#region Handlers
  const handleValid = async (values: LeadershipFormValues) => {
    setFormError(undefined)
    try {
      const input = toLeadershipInput(values, row)
      notify.result(pageTitle, row === undefined ? await saveRow.mutateAsync(input) : await updateRow.mutateAsync(input))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<LeadershipFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgLeadershipHistory"
      open
      onClose={onClose}
      title={row === undefined ? 'Add Previous Holder' : 'Edit Leadership History'}
      footer={(
        <>
          <Button id="btnSaveLeadership" variant="primary" startIcon={<Icon as={Save} />} loading={isSubmitting || pending} onClick={() => { void submit() }}>Save</Button>
          <Button id="btnCancelLeadership" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Form id="formLeadershipHistory" onSubmit={(e) => { e.stopPropagation(); void submit(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
        <FormGrid cols={2}>
          <FormSelect id="ddlLeadershipRole" control={control} name="roleKind" label="Role" required placeholder="Select role" options={LEADERSHIP_ROLE_OPTIONS} disabled={row !== undefined || roleKind !== undefined} />
          <FormTextField id="txtLeadershipName" control={control} name="personName" label="Name" required={mode !== 'current'} disabled={mode === 'current'} autoFocus={mode !== 'current'} placeholder="Enter name" maxLength={LEADERSHIP_FIELD_LIMITS.name} />
          <FormTextField id="dtpLeadershipJoinedOn" control={control} name="startDate" label="Joined On" type="date" wideYearRange required={mode !== 'current'} autoFocus={mode === 'current'} placeholder="Select joined on" hint="Format: MM/DD/YYYY" min={LEADERSHIP_MIN_DATE} max={today} />
          {mode === 'current' ? null : (
            <FormTextField id="dtpLeadershipEndedOn" control={control} name="endDate" label="Ended On" type="date" wideYearRange required placeholder="Select ended on" hint="Format: MM/DD/YYYY" min={startDate === '' ? LEADERSHIP_MIN_DATE : startDate} max={today} />
          )}
          <FormSpan>
            <FormTextarea id="txtaLeadershipNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" maxLength={LEADERSHIP_FIELD_LIMITS.notes} />
          </FormSpan>
        </FormGrid>
      </Form>
    </Modal>
  )
  //#endregion
}
