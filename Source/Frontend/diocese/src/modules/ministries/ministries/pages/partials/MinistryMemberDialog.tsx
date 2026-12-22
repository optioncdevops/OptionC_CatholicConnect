import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { FormSelect, FormTextField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { useMinistryOptions } from '../../hooks/useMinistries'
import type { MinistryMemberDialogValues, MinistryMemberRow, MinistryRoleOption } from '../../types/Ministry.types'
import { MINISTRY_MEMBER_STATUS_OPTIONS, toPersonOptions, toRoleOptions, type MinistryKindConfig } from '../../utils/ministryUtils'
import { MINISTRY_MEMBER_STATUS, memberRowSchema } from '../../validators/Ministry.validator'

const EMPTY_DIALOG: MinistryMemberDialogValues = { userId: '', managementRoleId: '', dateFrom: '', dateTo: '', status: MINISTRY_MEMBER_STATUS.active }

export interface MinistryMemberDialogProps {
  kind: MinistryKindConfig
  /** The member being edited, or undefined for a new one. */
  row: MinistryMemberRow | undefined
  roles: readonly MinistryRoleOption[]
  /** The establishment date of the body: nobody joins before it. */
  establishedOn: string
  onSave: (values: MinistryMemberDialogValues, personName: string, roleName: string) => void
  onClose: () => void
}

/**
 * The dialog of one member (legacy "Add Member" / "Edit Member" modal). It is mounted only while open, so it always starts from the row being edited. The people list is searched on
 * the server as the user types (at most 50 rows come back); the person already chosen stays in the list even when the search no longer finds them. The exit date appears only with the
 * Exit status.
 */
export function MinistryMemberDialog({ kind, row, roles, establishedOn, onSave, onClose }: MinistryMemberDialogProps) {
  //#region States
  const [search, setSearch] = useState('')
  //#endregion

  //#region Hooks
  const debouncedSearch = useDebounce(search, appConfig.searchDebounceMs)
  const people = useMinistryOptions(kind, debouncedSearch)
  const { control, handleSubmit } = useForm<MinistryMemberDialogValues>({
    resolver: zodResolver(memberRowSchema(establishedOn)),
    defaultValues: row ? { userId: row.userId, managementRoleId: row.managementRoleId, dateFrom: row.dateFrom, dateTo: row.dateTo, status: row.status } : { ...EMPTY_DIALOG, dateFrom: todayIsoDate() },
  })
  const [userId, status] = useWatch({ control, name: ['userId', 'status'] })
  //#endregion

  //#region Functions
  const personOptions = toPersonOptions(people.data?.people ?? [], row && row.userId === userId ? { userId: row.userId, personName: row.personName } : undefined)
  const roleOptions = toRoleOptions(roles)
  const today = todayIsoDate()
  //#endregion

  //#region Handlers
  const onValid = (values: MinistryMemberDialogValues) => {
    const personName = personOptions.find((option) => option.value === values.userId)?.label ?? row?.personName ?? ''
    const roleName = roleOptions.find((option) => option.value === values.managementRoleId)?.label ?? ''
    onSave({ ...values, dateTo: values.status === MINISTRY_MEMBER_STATUS.exit ? values.dateTo : '' }, personName, roleName)
  }

  const onInvalid = (errors: FieldErrors<MinistryMemberDialogValues>) => {
    notify.error(kind.title, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(onValid, onInvalid)
  //#endregion

  //#region Render
  return (
    <Modal
      id={`dlg${kind.label}Member`}
      open
      onClose={onClose}
      title={row ? 'Edit Member' : 'Add Member'}
      footer={(
        <>
          <Button id={`btnSave${kind.label}Member`} variant="primary" startIcon={<Icon as={Save} />} onClick={() => { void submit() }}>Save</Button>
          <Button id={`btnCancel${kind.label}Member`} variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <FormSelect id="ddlMemberPerson" control={control} name="userId" label="Member" required placeholder="Select member" options={personOptions} onSearch={setSearch} loading={people.isFetching} />
        <FormSelect id="ddlMemberRole" control={control} name="managementRoleId" label="Role" required placeholder="Select role" options={roleOptions} />
        <FormTextField id="dtpMemberDateFrom" control={control} name="dateFrom" label="Date Of Joining" type="date" explainYearRange required placeholder="Select date of joining" min={establishedOn || undefined} max={today} />
        <FormSelect id="ddlMemberStatus" control={control} name="status" label="Status" required placeholder="Select status" options={[...MINISTRY_MEMBER_STATUS_OPTIONS]} />
        <Show when={status === MINISTRY_MEMBER_STATUS.exit}>
          <FormTextField id="dtpMemberDateTo" control={control} name="dateTo" label="Date Of Exit" type="date" explainYearRange required placeholder="Select date of exit" max={today} />
        </Show>
      </Stack>
    </Modal>
  )
  //#endregion
}
