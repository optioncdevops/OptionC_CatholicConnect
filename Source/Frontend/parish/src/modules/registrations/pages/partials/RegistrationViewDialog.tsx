import { useMemo, useState } from 'react'
import { Check, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSelect, FormTextarea } from '@app/components/formControls'
import { Fact, Grid, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { formatDate, formatDateTime } from '@app/utilities/dateFormat'
import { formatCurrency } from '@app/utilities/format'
import { emptyToUndefined } from '@app/utilities/valueConvert'
import { useApproveRegistration, useRegistration, useRegistrationFamilies, useRejectRegistration } from '../../hooks/useRegistrations'
import type { RegistrationDecisionFormValues, RegistrationDetail, RegistrationPerson } from '../../types/Registration.types'
import {
  emptyRegistrationDecision, registrationAddress, registrationPersonName, registrationSource, registrationStatus, toFamilyOptions, toRegistrationApproveInput,
  toRegistrationRejectInput,
} from '../../utils/registrationUtils'
import { REGISTRATION_DECISION_LIMITS, registrationDecisionSchema } from '../../validators/Registration.validator'

/** The page size of the family picker. */
const FAMILY_PAGE_SIZE = 20

interface DecisionFormProps {
  detail: RegistrationDetail
  reject: boolean
  pageTitle: string
  onDone: () => void
  onCancel: () => void
}

/**
 * The approval (with the family of a member registration, optional: without one a one-person family is created, P61) or the rejection (with its reason) of a
 * waiting registration. A refused decision stays in the form.
 */
function DecisionForm({ detail, reject, pageTitle, onDone, onCancel }: DecisionFormProps) {
  //#region Hooks
  const approve = useApproveRegistration()
  const rejection = useRejectRegistration()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [searchText, setSearchText] = useState('')
  //#endregion

  //#region Form
  const { registration } = detail
  const isMember = registration.kind === 2
  /** A Head of Family's request (script 908) joins the head's family: the server ignores a family chosen here, so no picker is shown. */
  const familyFixed = isMember && registration.isFromApplication
  const schema = useMemo(() => registrationDecisionSchema(reject), [reject])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<RegistrationDecisionFormValues>({ resolver: zodResolver(schema), defaultValues: emptyRegistrationDecision() })
  const search = useDebounce(searchText, appConfig.searchDebounceMs)
  const families = useRegistrationFamilies({ search: emptyToUndefined(search), pageNumber: 1, pageSize: FAMILY_PAGE_SIZE }, !reject && isMember && !familyFixed)
  const familyOptions = useMemo(() => toFamilyOptions(families.data?.items ?? []), [families.data])
  //#endregion

  //#region Handlers
  const onValid = async (values: RegistrationDecisionFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, reject ? await rejection.mutateAsync(toRegistrationRejectInput(registration.id, values)) : await approve.mutateAsync(toRegistrationApproveInput(registration.id, registration.kind, values)))
      onDone()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<RegistrationDecisionFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id={reject ? 'formRejectRegistration' : 'formApproveRegistration'} onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <Show when={reject}>
        <FormRequiredNote id="txtDecisionRequiredNote" placement="inline" />
      </Show>
      <Show when={!reject && familyFixed}>
        <Alert tone="info" title="Approve Registration">The Head of Family of {registration.familyName ?? ''} ({registration.familyCode ?? ''}) sent this request in the application: the member joins that family with a new id. No sign-in account is created.</Alert>
      </Show>
      <Show when={!reject && isMember && !familyFixed}>
        <FormSelect control={control} id="ddlRegistrationFamily" name="familyId" label="Family" placeholder="Select family" options={familyOptions} loading={families.isFetching} onSearch={setSearchText} hint="Type the beginning of the family name or id; the member joins this family. Leave it empty to create a new family named after the member, at the member's address, with the member as head." />
      </Show>
      <Show when={!reject && !isMember}>
        <Alert tone="info" title="Approve Registration">The family and its members are added to the parish with new ids. No sign-in account is created.</Alert>
      </Show>
      <Show when={reject}>
        <FormTextarea control={control} id="txtaRejectionReason" name="reason" label="Reason" required placeholder="Enter reason" rows={3} maxLength={REGISTRATION_DECISION_LIMITS.reason} />
      </Show>
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Check} />} id={reject ? 'btnRejectRegistration' : 'btnApproveRegistration'} type="submit" variant={reject ? 'danger' : 'primary'} loading={isSubmitting}>{reject ? 'Reject' : 'Approve'}</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelRegistrationDecision" variant="outline" onClick={onCancel} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface RegistrationViewDialogProps {
  /** The registration to show. */
  id: number | undefined
  /** True when the signed-in role may approve and reject. */
  canWrite: boolean
  pageTitle: string
  onClose: () => void
}

/**
 * "View Family Details" / "View Member Details" of a registration (legacy dialogs): the registration, its addresses and its people, and for a waiting registration
 * and a Read/Write role the Approve and Reject actions.
 */
export function RegistrationViewDialog({ id, canWrite, pageTitle, onClose }: RegistrationViewDialogProps) {
  //#region Hooks
  const detail = useRegistration(id)
  //#endregion

  //#region States
  const [decision, setDecision] = useState<'approve' | 'reject' | null>(null)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<RegistrationPerson>[]>(() => [
    { id: 'name', header: 'Name', accessorFn: (row) => registrationPersonName(row), enableSorting: false },
    { id: 'relationship', header: 'Relationship', accessorFn: (row) => row.relationshipName ?? '-', enableSorting: false },
    { id: 'dateOfBirth', header: 'Date Of Birth', accessorFn: (row) => formatDate(row.dateOfBirth), enableSorting: false },
    { id: 'email', header: 'Email', accessorFn: (row) => row.email ?? '-', enableSorting: false },
    { id: 'mobile', header: 'Mobile Number', accessorKey: 'mobile', enableSorting: false },
    { id: 'head', header: 'Head', enableSorting: false, cell: ({ row }) => (row.original.isHead ? <Badge tone="gold">Head</Badge> : '-') },
    { id: 'memberCode', header: 'Member Code', accessorFn: (row) => row.memberCode ?? '-', enableSorting: false },
    ...(detail.data?.registration.kind === 2
      ? [
        { id: 'studyLevel', header: 'Study Level', accessorFn: (row: RegistrationPerson) => row.studyLevelName ?? '-', enableSorting: false },
        { id: 'program', header: 'Program', accessorFn: (row: RegistrationPerson) => row.programName ?? '-', enableSorting: false },
        { id: 'occupation', header: 'Occupation', accessorFn: (row: RegistrationPerson) => row.occupationName ?? '-', enableSorting: false },
        { id: 'annualIncome', header: 'Annual Income', accessorFn: (row: RegistrationPerson) => (row.annualIncome === null ? '-' : formatCurrency(row.annualIncome)), enableSorting: false },
      ]
      : []),
  ], [detail.data?.registration.kind])
  //#endregion

  //#region Render
  const record = detail.data?.registration
  const waiting = record?.status === 1

  return (
    <Modal id="dlgRegistration" open={id !== undefined} onClose={onClose} title={record?.kind === 2 ? 'View Member Details' : 'View Family Details'} size="lg">
      <Show when={detail.isLoading}>
        <PageSpinner />
      </Show>
      <Show when={detail.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(detail.error)}</Alert>
      </Show>
      {detail.data && record && (
        <Stack gap={5}>
          <Grid cols={2}>
            <Fact id="txtRegistrationName" label={record.kind === 1 ? 'Family Name' : 'Member Name'} value={record.name} />
            <Fact id="txtRegistrationStatus" label="Status" value={<Badge tone={registrationStatus(record.status).tone}>{registrationStatus(record.status).label}</Badge>} />
            <Fact id="txtRegistrationEmail" label="Email" value={record.email} />
            <Fact id="txtRegistrationPhone" label={record.kind === 1 ? 'Home Phone' : 'Mobile Number'} value={record.homePhone} />
            <Fact id="txtRegistrationDate" label="Registration Date" value={formatDateTime(record.submittedAt)} />
            <Fact id="txtRegistrationSource" label="Source" value={<Badge tone={registrationSource(record.isFromApplication).tone}>{registrationSource(record.isFromApplication).label}</Badge>} />
            <Show when={record.isFromApplication}>
              <Fact id="txtRegistrationSubmittedBy" label="Sent By" value={record.submittedByName} />
              <Fact id="txtRegistrationRequestFamily" label="Family" value={record.familyName ? `${record.familyName} (${record.familyCode ?? ''})` : ''} />
            </Show>
            <Show when={record.kind === 1 || record.addressLine1 !== null}>
              <Fact id="txtRegistrationAddress" label={record.kind === 1 ? 'Physical Address' : 'Address'} value={registrationAddress([record.addressLine1, record.addressLine2, record.city, record.stateName, record.zipCode, record.countryName])} />
            </Show>
            <Show when={record.kind === 1 && !record.isMailingSameAsPhysical}>
              <Fact id="txtRegistrationMailingAddress" label="Mailing Address" value={registrationAddress([record.mailingAddressLine1, record.mailingAddressLine2, record.mailingCity, record.mailingStateName, record.mailingZipCode, record.mailingCountryName])} />
            </Show>
            <Show when={!waiting}>
              <Fact id="txtRegistrationDecidedBy" label="Decided By" value={record.decidedByName} />
              <Fact id="txtRegistrationDecidedAt" label="Decided At" value={record.decidedAt ? formatDateTime(record.decidedAt) : ''} />
            </Show>
            <Show when={record.status === 3}>
              <Fact id="txtRegistrationReason" label="Reason" value={record.reason} />
            </Show>
            <Show when={record.status === 2 && !record.isFromApplication}>
              <Fact id="txtRegistrationFamily" label="Family" value={record.familyName ? `${record.familyName} (${record.familyCode ?? ''})` : ''} />
            </Show>
          </Grid>
          <DataTable id="tblRegistrationPeople" columns={columns} data={detail.data.members} getRowId={(row) => String(row.rowNo)} searchable={false} columnMenu={false} emptyTitle="No Members" />
          <Show when={canWrite && waiting && decision === null}>
            <FormActions variant="inline">
              <Button startIcon={<Icon as={Check} />} id="btnOpenApproveRegistration" variant="primary" onClick={() => { setDecision('approve') }}>Approve</Button>
              <Button startIcon={<Icon as={X} />} id="btnOpenRejectRegistration" variant="danger" onClick={() => { setDecision('reject') }}>Reject</Button>
            </FormActions>
          </Show>
          <Show when={canWrite && waiting && decision !== null}>
            <DecisionForm key={decision ?? 'none'} detail={detail.data} reject={decision === 'reject'} pageTitle={pageTitle} onDone={onClose} onCancel={() => { setDecision(null) }} />
          </Show>
        </Stack>
      )}
    </Modal>
  )
  //#endregion
}
